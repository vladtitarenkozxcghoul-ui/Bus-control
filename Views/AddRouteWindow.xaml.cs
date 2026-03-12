using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Windows;
using Avtobusy.Models;

namespace Avtobusy.Views
{
    public partial class AddRouteWindow : Window
    {
        private const string cs = "Data Source=Data/autobusy.db";
        private Route? editing;

        public AddRouteWindow(Route? route = null)
        {
            InitializeComponent();
            editing = route;
            LoadTariffs();

            if (editing != null)
            {
                NameBox.Text = editing.Name;
                StartBox.Text = editing.StartPoint;
                EndBox.Text = editing.EndPoint;
                DistanceBox.Text = editing.DistanceKm.ToString();
                if (editing.TariffId.HasValue) TariffCombo.SelectedValue = editing.TariffId.Value;
            }
        }

        private void LoadTariffs()
        {
            var list = new List<dynamic>();
            try
            {
                using var conn = new SqliteConnection(cs);
                conn.Open();
                using var cmd = new SqliteCommand("SELECT Id, Name, PricePerKm FROM Tariffs ORDER BY Name", conn);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new { Id = r.GetInt32(0), Name = $"{r.GetString(1)} ({r.GetDouble(2)} /км)" });
                }
            }
            catch
            {
                // ignore
            }
            TariffCombo.ItemsSource = list;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text) && string.IsNullOrWhiteSpace(StartBox.Text) && string.IsNullOrWhiteSpace(EndBox.Text))
            {
                MessageBox.Show("Заполните хотя бы название или точки маршрута.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            double dist = 0;
            double.TryParse(DistanceBox.Text, out dist);

            using var conn = new SqliteConnection(cs);
            conn.Open();

            if (editing == null)
            {
                using var cmd = new SqliteCommand("INSERT INTO Routes (Name, StartPoint, EndPoint, DistanceKm, TariffId) VALUES (@n,@sp,@ep,@d,@t)", conn);
                cmd.Parameters.AddWithValue("@n", NameBox.Text.Trim());
                cmd.Parameters.AddWithValue("@sp", StartBox.Text.Trim());
                cmd.Parameters.AddWithValue("@ep", EndBox.Text.Trim());
                cmd.Parameters.AddWithValue("@d", dist);
                cmd.Parameters.AddWithValue("@t", TariffCombo.SelectedValue ?? (object)DBNull.Value);
                cmd.ExecuteNonQuery();
            }
            else
            {
                using var cmd = new SqliteCommand("UPDATE Routes SET Name=@n, StartPoint=@sp, EndPoint=@ep, DistanceKm=@d, TariffId=@t WHERE Id=@id", conn);
                cmd.Parameters.AddWithValue("@n", NameBox.Text.Trim());
                cmd.Parameters.AddWithValue("@sp", StartBox.Text.Trim());
                cmd.Parameters.AddWithValue("@ep", EndBox.Text.Trim());
                cmd.Parameters.AddWithValue("@d", dist);
                cmd.Parameters.AddWithValue("@t", TariffCombo.SelectedValue ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@id", editing.Id);
                cmd.ExecuteNonQuery();
            }

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
