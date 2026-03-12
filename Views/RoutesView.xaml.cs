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
    public partial class RoutesView : BasePage  // ИЗМЕНЕНО: наследуем от BasePage
    {
        private const string cs = "Data Source=Data/autobusy.db";
        private List<RouteListRow> all = new();

        public RoutesView()
        {
            InitializeComponent();
            // LoadData() вызывается автоматически в BasePage_Loaded
        }

        // ИЗМЕНЕНО: Переименовываем метод в LoadData
        protected override void LoadData()
        {
            try
            {
                all.Clear();
                using var conn = new SqliteConnection(cs);
                conn.Open();

                using var cmd = new SqliteCommand("SELECT Id, Name, StartPoint, EndPoint, DistanceKm FROM Routes ORDER BY Name", conn);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    int id = r.IsDBNull(0) ? 0 : r.GetInt32(0);
                    string name = r.IsDBNull(1) ? "" : r.GetString(1);
                    string sp = r.IsDBNull(2) ? "" : r.GetString(2);
                    string ep = r.IsDBNull(3) ? "" : r.GetString(3);
                    double dist = r.IsDBNull(4) ? 0.0 : r.GetDouble(4);

                    int stopsCount = 0;
                    using (var c2 = new SqliteCommand("SELECT COUNT(*) FROM RouteStops WHERE RouteId=@rid", conn))
                    {
                        c2.Parameters.AddWithValue("@rid", id);
                        stopsCount = Convert.ToInt32(c2.ExecuteScalar() ?? 0);
                    }

                    all.Add(new RouteListRow
                    {
                        Id = id,
                        Name = name,
                        StartPoint = sp,
                        EndPoint = ep,
                        DistanceKm = dist,
                        StopsCount = stopsCount
                    });
                }
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки маршрутов: {ex.Message}");
            }
        }

        private void ApplyFilters()
        {
            try
            {
                var q = all.AsEnumerable();

                var txt = FilterText.Text?.Trim();
                if (!string.IsNullOrEmpty(txt))
                {
                    q = q.Where(x =>
                        (x.Name ?? "").IndexOf(txt, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        (x.StartPoint ?? "").IndexOf(txt, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        (x.EndPoint ?? "").IndexOf(txt, StringComparison.OrdinalIgnoreCase) >= 0);
                }

                if (double.TryParse(FilterMinDistance.Text, out double dmin))
                    q = q.Where(x => x.DistanceKm >= dmin);

                if (double.TryParse(FilterMaxDistance.Text, out double dmax))
                    q = q.Where(x => x.DistanceKm <= dmax);

                RoutesGrid.ItemsSource = q.ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка применения фильтров: {ex.Message}");
            }
        }

        private void FilterChanged(object sender, RoutedEventArgs e)
            => ApplyFilters();

        private void AddRoute(object sender, RoutedEventArgs e)
        {
            var w = new AddRouteWindow();
            w.Owner = Application.Current.MainWindow; // ИЗМЕНЕНО
            if (w.ShowDialog() == true) LoadData();
        }

        private void EditRoute(object sender, RoutedEventArgs e)
        {
            if (RoutesGrid.SelectedItem is RouteListRow row)
            {
                var model = LoadRoute(row.Id);
                if (model == null) { MessageBox.Show("Не удалось загрузить маршрут."); return; }

                var w = new AddRouteWindow(model);
                w.Owner = Application.Current.MainWindow; // ИЗМЕНЕНО
                if (w.ShowDialog() == true) LoadData();
            }
            else MessageBox.Show("Выберите маршрут.");
        }

        private void DeleteRoute(object sender, RoutedEventArgs e)
        {
            if (RoutesGrid.SelectedItem is not RouteListRow row)
            {
                MessageBox.Show("Выберите маршрут.");
                return;
            }

            if (MessageBox.Show("Удалить маршрут и все его остановки?", "Подтвердите", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            using var conn = new SqliteConnection(cs);
            conn.Open();
            using var tx = conn.BeginTransaction();
            using (var cmd = new SqliteCommand("DELETE FROM RouteStops WHERE RouteId=@rid", conn, tx))
            {
                cmd.Parameters.AddWithValue("@rid", row.Id);
                cmd.ExecuteNonQuery();
            }
            using (var cmd = new SqliteCommand("DELETE FROM Routes WHERE Id=@rid", conn, tx))
            {
                cmd.Parameters.AddWithValue("@rid", row.Id);
                cmd.ExecuteNonQuery();
            }
            tx.Commit();

            LoadData();
        }

        private void OpenStops(object sender, RoutedEventArgs e)
        {
            if (RoutesGrid.SelectedItem is not RouteListRow row)
            {
                MessageBox.Show("Выберите маршрут.");
                return;
            }

            var w = new RouteStopsWindow(row.Id, row.Name ?? $"{row.StartPoint} → {row.EndPoint}");
            w.Owner = Application.Current.MainWindow; // ИЗМЕНЕНО
            w.ShowDialog();
            LoadData();
        }

        private Models.Route? LoadRoute(int id)
        {
            using var conn = new SqliteConnection(cs);
            conn.Open();
            using var cmd = new SqliteCommand("SELECT Id, Name, StartPoint, EndPoint, DistanceKm, TariffId FROM Routes WHERE Id=@id", conn);
            cmd.Parameters.AddWithValue("@id", id);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;

            var route = new Models.Route
            {
                Id = r.GetInt32(0),
                Name = r.IsDBNull(1) ? "" : r.GetString(1),
                StartPoint = r.IsDBNull(2) ? "" : r.GetString(2),
                EndPoint = r.IsDBNull(3) ? "" : r.GetString(3),
                DistanceKm = r.IsDBNull(4) ? 0.0 : r.GetDouble(4),
                TariffId = r.IsDBNull(5) ? (int?)null : r.GetInt32(5)
            };

            using var sCmd = new SqliteCommand("SELECT Id, RouteId, Ordinal, Name, DistanceFromStartKm FROM RouteStops WHERE RouteId=@rid ORDER BY Ordinal", conn);
            sCmd.Parameters.AddWithValue("@rid", id);
            using var sr = sCmd.ExecuteReader();
            var stops = new List<Models.RouteStop>();
            while (sr.Read())
            {
                stops.Add(new Models.RouteStop
                {
                    Id = sr.GetInt32(0),
                    RouteId = sr.GetInt32(1),
                    Ordinal = sr.GetInt32(2),
                    Name = sr.IsDBNull(3) ? "" : sr.GetString(3),
                    DistanceFromStartKm = sr.IsDBNull(4) ? (double?)null : sr.GetDouble(4)
                });
            }
            route.Stops = stops;
            return route;
        }

        private class RouteListRow
        {
            public int Id { get; set; }
            public string Name { get; set; } = "";
            public string StartPoint { get; set; } = "";
            public string EndPoint { get; set; } = "";
            public double DistanceKm { get; set; }
            public int StopsCount { get; set; }
        }
    }
}
