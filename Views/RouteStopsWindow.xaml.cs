using Microsoft.Data.Sqlite;
using System.Collections.Generic;
using System.Windows;

namespace Avtobusy.Views
{
    public partial class RouteStopsWindow : Window
    {
        private readonly int _routeId;
        private readonly string _routeTitle;
        private const string cs = "Data Source=Data/autobusy.db";

        public RouteStopsWindow(int routeId, string routeTitle = "")
        {
            _routeId = routeId;
            _routeTitle = routeTitle;
            InitializeComponent();
            Title = string.IsNullOrWhiteSpace(routeTitle) ? "Остановки маршрута" : $"Остановки — {routeTitle}";
            LoadStops();
        }

        private void LoadStops()
        {
            var list = new List<dynamic>();
            using var conn = new SqliteConnection(cs);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText =
                "SELECT Id, Name, Ordinal, DistanceFromStartKm FROM RouteStops WHERE RouteId=@r ORDER BY Ordinal";
            cmd.Parameters.AddWithValue("@r", _routeId);

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new
                {
                    Id = r.GetInt32(0),
                    Name = r.IsDBNull(1) ? "" : r.GetString(1),
                    Ordinal = r.IsDBNull(2) ? 0 : r.GetInt32(2),
                    DistanceFromStartKm = r.IsDBNull(3) ? 0.0 : r.GetDouble(3)
                });
            }

            StopsGrid.ItemsSource = list;
        }

        private void AddStop(object sender, RoutedEventArgs e)
        {
            var w = new AddStopWindow(_routeId);
            w.Owner = this;

            if (w.ShowDialog() == true)
                LoadStops();
        }

        private void EditStop(object sender, RoutedEventArgs e)
        {
            if (StopsGrid.SelectedItem == null) { MessageBox.Show("Выберите остановку."); return; }
            dynamic row = StopsGrid.SelectedItem;
            int id = row.Id;

            var w = new AddStopWindow(_routeId, id);
            w.Owner = this;
            if (w.ShowDialog() == true)
                LoadStops();
        }

        private void DeleteStop(object sender, RoutedEventArgs e)
        {
            if (StopsGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите остановку.");
                return;
            }

            dynamic row = StopsGrid.SelectedItem;
            int id = row.Id;

            using var conn = new SqliteConnection(cs);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM RouteStops WHERE Id=@i";
            cmd.Parameters.AddWithValue("@i", id);
            cmd.ExecuteNonQuery();

            // Re-order ordinals for route
            ReorderOrdinals(conn);

            LoadStops();
        }

        private void ReorderOrdinals(SqliteConnection conn)
        {
            // reassign increasing ordinals starting from 1
            var list = new List<int>();
            using var cmd = new SqliteCommand("SELECT Id FROM RouteStops WHERE RouteId=@r ORDER BY Ordinal, Id", conn);
            cmd.Parameters.AddWithValue("@r", _routeId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(r.GetInt32(0));

            int ordinal = 1;
            foreach (var id in list)
            {
                using var u = new SqliteCommand("UPDATE RouteStops SET Ordinal=@o WHERE Id=@id", conn);
                u.Parameters.AddWithValue("@o", ordinal++);
                u.Parameters.AddWithValue("@id", id);
                u.ExecuteNonQuery();
            }
        }
    }
}
