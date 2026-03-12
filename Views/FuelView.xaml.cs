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
    public partial class FuelView : BasePage  // ИЗМЕНЕНО: наследуем от BasePage
    {
        private const string connectionString = "Data Source=Data/autobusy.db";
        private List<FuelRefill> _allRefills = new List<FuelRefill>();

        public FuelView()
        {
            InitializeComponent();
            // LoadData() вызывается автоматически в BasePage_Loaded
        }

        // ИЗМЕНЕНО: Переименовываем метод в LoadData
        protected override void LoadData()
        {
            try
            {
                LoadBusesFilter();
                LoadFuelRefills();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заправок: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadBusesFilter()
        {
            BusFilter.Items.Clear();
            BusFilter.Items.Add("Все автобусы");

            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            using var cmd = new SqliteCommand("SELECT Id, Number FROM Buses ORDER BY Number", conn);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                var id = reader.GetInt32(0);
                var number = reader.IsDBNull(1) ? "" : reader.GetString(1);
                BusFilter.Items.Add(new ComboBoxItem { Content = number, Tag = id });
            }

            BusFilter.SelectedIndex = 0;
            DateFromFilter.SelectedDate = DateTime.Now.AddMonths(-1);
            DateToFilter.SelectedDate = DateTime.Now;
        }

        private void LoadFuelRefills()
        {
            _allRefills.Clear();
            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            string sql = @"
        SELECT 
            FR.Id,
            FR.BusId,
            FR.RefillDate,
            FR.Liters,
            FR.PricePerLiter,
            FR.RefueledBy,
            FR.Location,
            FR.OdometerReading,
            FR.Notes,
            FR.CreatedAt,
            B.Number as BusNumber
        FROM FuelRefills FR
        LEFT JOIN Buses B ON FR.BusId = B.Id
        ORDER BY FR.RefillDate DESC, FR.CreatedAt DESC
    ";

            using var cmd = new SqliteCommand(sql, conn);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                var refill = new FuelRefill
                {
                    Id = reader.GetInt32(0),
                    BusId = reader.GetInt32(1),
                    RefillDate = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    Liters = reader.IsDBNull(3) ? 0 : reader.GetDouble(3),
                    PricePerLiter = reader.IsDBNull(4) ? 0 : reader.GetDouble(4),
                    // TotalCost НЕ устанавливаем - оно вычисляется автоматически!
                    RefueledBy = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    Location = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    OdometerReading = reader.IsDBNull(7) ? 0 : reader.GetDouble(7),
                    Notes = reader.IsDBNull(8) ? "" : reader.GetString(8),
                    CreatedAt = reader.IsDBNull(9) ? "" : reader.GetString(9),
                    Bus = new Bus
                    {
                        Id = reader.GetInt32(1),
                        Number = reader.IsDBNull(10) ? "" : reader.GetString(10)
                    }
                };

                _allRefills.Add(refill);
            }

            ApplyFilters();
            UpdateStatistics();
        }

        private void ApplyFilters()
        {
            try
            {
                var filtered = _allRefills.AsEnumerable();

                // Фильтр по автобусу
                if (BusFilter.SelectedItem is ComboBoxItem busItem && busItem.Tag is int busId)
                {
                    filtered = filtered.Where(r => r.BusId == busId);
                }

                // Фильтр по дате "с"
                if (DateFromFilter.SelectedDate.HasValue)
                {
                    var fromDate = DateFromFilter.SelectedDate.Value.Date;
                    filtered = filtered.Where(r =>
                        DateTime.TryParse(r.RefillDate, out var date) && date.Date >= fromDate);
                }

                // Фильтр по дате "по"
                if (DateToFilter.SelectedDate.HasValue)
                {
                    var toDate = DateToFilter.SelectedDate.Value.Date;
                    filtered = filtered.Where(r =>
                        DateTime.TryParse(r.RefillDate, out var date) && date.Date <= toDate);
                }

                FuelGrid.ItemsSource = filtered.ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка применения фильтров: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateStatistics()
        {
            var filtered = FuelGrid.ItemsSource as IEnumerable<FuelRefill> ?? _allRefills;

            var totalLiters = filtered.Sum(r => r.Liters);
            var totalCost = filtered.Sum(r => r.TotalCost);
            var avgPrice = filtered.Any() ? totalCost / totalLiters : 0;
            var refillCount = filtered.Count();

            StatsText.Text = $"Заправок: {refillCount} | Всего литров: {totalLiters:N1} | " +
                           $"Общая стоимость: {totalCost:N2} руб | Средняя цена: {avgPrice:N2} руб/л";
        }

        private void Filter_Changed(object sender, EventArgs e)
        {
            ApplyFilters();
            UpdateStatistics();
        }

        private void AddRefill_Click(object sender, RoutedEventArgs e)
        {
            var window = new AddFuelRefillWindow();
            window.Owner = Application.Current.MainWindow;
            if (window.ShowDialog() == true)
            {
                LoadData();
            }
        }

        private void EditRefill_Click(object sender, RoutedEventArgs e)
        {
            if (FuelGrid.SelectedItem is FuelRefill selected)
            {
                var window = new AddFuelRefillWindow(selected);
                window.Owner = Application.Current.MainWindow;
                if (window.ShowDialog() == true)
                {
                    LoadData();
                }
            }
            else
            {
                MessageBox.Show("Выберите заправку для редактирования.", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void DeleteRefill_Click(object sender, RoutedEventArgs e)
        {
            if (FuelGrid.SelectedItem is FuelRefill selected)
            {
                if (MessageBox.Show("Удалить выбранную заправку?", "Подтверждение",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    using var conn = new SqliteConnection(connectionString);
                    conn.Open();

                    using var cmd = new SqliteCommand("DELETE FROM FuelRefills WHERE Id = @id", conn);
                    cmd.Parameters.AddWithValue("@id", selected.Id);
                    cmd.ExecuteNonQuery();

                    LoadData();
                }
            }
            else
            {
                MessageBox.Show("Выберите заправку для удаления.", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void FuelReport_Click(object sender, RoutedEventArgs e)
        {
            // Здесь будет открытие окна с отчётом по расходу топлива
            MessageBox.Show("Функция отчёта в разработке", "Информация",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }
    }
}
