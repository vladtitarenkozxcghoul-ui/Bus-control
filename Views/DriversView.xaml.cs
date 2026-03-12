using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Avtobusy.Models;
using Avtobusy.Services;

namespace Avtobusy.Views
{
    public partial class DriversView : BasePage  // ИЗМЕНЕНО: наследуем от BasePage
    {
        private const string connectionString = "Data Source=Data/autobusy.db";
        private List<Driver> allDrivers = new();

        public DriversView()
        {
            InitializeComponent();
            // LoadData() вызывается автоматически в BasePage_Loaded
        }

        // ИЗМЕНЕНО: Переименовываем метод в LoadData
        protected override void LoadData()
        {
            try
            {
                allDrivers.Clear();

                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                using var cmd = new SqliteCommand(
                    "SELECT Id, Name, LicenseNumber, Experience, Category, Phone, MedicalDate FROM Drivers",
                    conn);

                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    allDrivers.Add(new Driver
                    {
                        Id = r.IsDBNull(0) ? 0 : r.GetInt32(0),
                        Name = r.IsDBNull(1) ? "" : r.GetString(1),
                        LicenseNumber = r.IsDBNull(2) ? "" : r.GetString(2),
                        Experience = r.IsDBNull(3) ? 0 : r.GetInt32(3),
                        Category = r.IsDBNull(4) ? "" : r.GetString(4),
                        Phone = r.IsDBNull(5) ? "" : r.GetString(5),
                        MedicalDate = r.IsDBNull(6) ? "" : r.GetString(6)
                    });
                }

                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки водителей: {ex.Message}");
            }
        }

        private void ApplyFilters()
        {
            try
            {
                IEnumerable<Driver> q = allDrivers;

                string name = FilterName.Text.Trim().ToLower();
                if (!string.IsNullOrEmpty(name))
                    q = q.Where(d => d.Name.ToLower().Contains(name));

                if (FilterCategory.SelectedItem is ComboBoxItem ci &&
                    ci.Content.ToString() != "(все)")
                {
                    string cat = ci.Content.ToString();
                    q = q.Where(d => d.Category == cat);
                }

                if (int.TryParse(FilterExpMin.Text, out int emin))
                    q = q.Where(d => d.Experience >= emin);

                if (int.TryParse(FilterExpMax.Text, out int emax))
                    q = q.Where(d => d.Experience <= emax);

                if (FilterMedFrom.SelectedDate.HasValue)
                    q = q.Where(d =>
                        DateTime.TryParse(d.MedicalDate, out var dt) &&
                        dt >= FilterMedFrom.SelectedDate.Value);

                if (FilterMedTo.SelectedDate.HasValue)
                    q = q.Where(d =>
                        DateTime.TryParse(d.MedicalDate, out var dt) &&
                        dt <= FilterMedTo.SelectedDate.Value);

                if (FilterOnlyRecentMed.IsChecked == true)
                {
                    DateTime limit = DateTime.Now.AddDays(-30);
                    q = q.Where(d =>
                        DateTime.TryParse(d.MedicalDate, out var dt) &&
                        dt >= limit);
                }

                DriverGrid.ItemsSource = q.ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка применения фильтров: {ex.Message}");
            }
        }

        private void FilterChanged(object sender, RoutedEventArgs e)
        {
            ApplyFilters();
        }

        private void AddDriver(object sender, RoutedEventArgs e)
        {
            var w = new AddDriverWindow();
            if (w.ShowDialog() == true) LoadData();
        }

        private void EditDriver(object sender, RoutedEventArgs e)
        {
            if (DriverGrid.SelectedItem is not Driver d)
            {
                MessageBox.Show("Выберите водителя.");
                return;
            }

            var w = new AddDriverWindow(d);
            if (w.ShowDialog() == true) LoadData();
        }

        private void DeleteDriver(object sender, RoutedEventArgs e)
        {
            if (DriverGrid.SelectedItem is not Driver d)
            {
                MessageBox.Show("Выберите водителя.");
                return;
            }

            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            var cmd = new SqliteCommand("DELETE FROM Drivers WHERE Id=@id", conn);
            cmd.Parameters.AddWithValue("@id", d.Id);
            cmd.ExecuteNonQuery();

            LoadData();
        }

        private void OpenHistory(object sender, RoutedEventArgs e)
        {
            if (DriverGrid.SelectedItem is not Driver d)
            {
                MessageBox.Show("Выберите водителя.");
                return;
            }

            var w = new DriverHistoryWindow(d.Id);
            w.Owner = Application.Current.MainWindow;
            w.ShowDialog();
        }
    }
}