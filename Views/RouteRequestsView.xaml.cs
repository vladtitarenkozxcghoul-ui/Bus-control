using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace Avtobusy.Views
{
    public partial class RouteRequestsView : Page
    {
        private const string connectionString = "Data Source=Data/avtobusy.db";

        public RouteRequestsView()
        {
            InitializeComponent();
            LoadRequests();
        }

        private class RequestDisplay
        {
            public int Id { get; set; }
            public string StartFull { get; set; } = "";
            public string EndFull { get; set; } = "";
            public string RouteDisplay { get; set; } = "";
            public string BusDisplay { get; set; } = "";
            public string DriverName { get; set; } = "";
            public string Status { get; set; } = "";
        }

        private static string CombineDateTime(string datePart, string timePart)
        {
            if (string.IsNullOrWhiteSpace(datePart) && string.IsNullOrWhiteSpace(timePart)) return "";
            if (string.IsNullOrWhiteSpace(timePart)) return datePart.Trim();
            if (string.IsNullOrWhiteSpace(datePart)) return timePart.Trim();
            if (DateTime.TryParse($"{datePart} {timePart}", out var dt)) return dt.ToString("yyyy-MM-dd HH:mm");
            return $"{datePart} {timePart}";
        }

        public void LoadRequests()
        {
            var list = new List<RequestDisplay>();
            using var conn = new SqliteConnection(connectionString);
            conn.Open();
            var sql = @"
                SELECT rr.Id, rr.StartPoint, rr.EndPoint, rr.StartDate, rr.StartTime, rr.EndDate, rr.EndTime,
                       b.Number, b.Model, d.Name, rr.Status
                FROM RouteRequests rr
                LEFT JOIN Buses b ON rr.BusId = b.Id
                LEFT JOIN Drivers d ON rr.DriverId = d.Id
                ORDER BY rr.StartDate, rr.StartTime;
            ";
            using var cmd = new SqliteCommand(sql, conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var id = reader.GetInt32(0);
                var sp = reader.IsDBNull(1) ? "" : reader.GetString(1);
                var ep = reader.IsDBNull(2) ? "" : reader.GetString(2);
                var sDate = reader.IsDBNull(3) ? "" : reader.GetString(3);
                var sTime = reader.IsDBNull(4) ? "" : reader.GetString(4);
                var eDate = reader.IsDBNull(5) ? "" : reader.GetString(5);
                var eTime = reader.IsDBNull(6) ? "" : reader.GetString(6);
                var bnum = reader.IsDBNull(7) ? "-" : reader.GetString(7);
                var bmodel = reader.IsDBNull(8) ? "" : reader.GetString(8);
                var dname = reader.IsDBNull(9) ? "-" : reader.GetString(9);
                var status = reader.IsDBNull(10) ? "" : reader.GetString(10);

                var startFull = CombineDateTime(sDate, sTime);
                var endFull = CombineDateTime(eDate, eTime);
                var route = string.IsNullOrWhiteSpace(sp) ? (ep ?? "") : (sp + " → " + ep);

                list.Add(new RequestDisplay
                {
                    Id = id,
                    StartFull = startFull,
                    EndFull = endFull,
                    RouteDisplay = route,
                    BusDisplay = $"{bnum}{(string.IsNullOrWhiteSpace(bmodel) ? "" : " / " + bmodel)}",
                    DriverName = dname,
                    Status = status
                });
            }
            RequestsGrid.ItemsSource = list;
        }

        private void AddRequest(object sender, RoutedEventArgs e)
        {
            var w = new AddRequestWindow();
            w.Owner = Window.GetWindow(this);
            if (w.ShowDialog() == true) LoadRequests();
        }

        private void EditRequest(object sender, RoutedEventArgs e)
        {
            if (RequestsGrid.SelectedItem is RequestDisplay rd)
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();
                var cmd = new SqliteCommand("SELECT Id, StartPoint, EndPoint, StartDate, StartTime, EndDate, EndTime, BusId, DriverId, Status FROM RouteRequests WHERE Id=@id", conn);
                cmd.Parameters.AddWithValue("@id", rd.Id);
                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    var model = new Models.RouteRequest
                    {
                        Id = reader.GetInt32(0),
                        StartPoint = reader.IsDBNull(1) ? "" : reader.GetString(1),
                        EndPoint = reader.IsDBNull(2) ? "" : reader.GetString(2),
                        StartDate = reader.IsDBNull(3) ? "" : reader.GetString(3),
                        StartTime = reader.IsDBNull(4) ? "" : reader.GetString(4),
                        EndDate = reader.IsDBNull(5) ? "" : reader.GetString(5),
                        EndTime = reader.IsDBNull(6) ? "" : reader.GetString(6),
                        BusId = reader.IsDBNull(7) ? (int?)null : reader.GetInt32(7),
                        DriverId = reader.IsDBNull(8) ? (int?)null : reader.GetInt32(8),
                        Status = reader.IsDBNull(9) ? "" : reader.GetString(9)
                    };
                    var w = new AddRequestWindow(model);
                    w.Owner = Window.GetWindow(this);
                    if (w.ShowDialog() == true) LoadRequests();
                }
            }
            else MessageBox.Show("Выберите рейс для редактирования.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void DeleteRequest(object sender, RoutedEventArgs e)
        {
            if (RequestsGrid.SelectedItem is RequestDisplay rd)
            {
                if (MessageBox.Show("Удалить выбранный рейс?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    using var conn = new SqliteConnection(connectionString);
                    conn.Open();
                    var cmd = new SqliteCommand("DELETE FROM RouteRequests WHERE Id=@id", conn);
                    cmd.Parameters.AddWithValue("@id", rd.Id);
                    cmd.ExecuteNonQuery();
                    LoadRequests();
                }
            }
            else MessageBox.Show("Выберите рейс для удаления.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void SearchSelected(object sender, RoutedEventArgs e)
        {
            if (RequestsGrid.SelectedItem is RequestDisplay rd)
            {
                // открыть окно с подробностями (реиспользуем SearchDriver/Bus шаблон? пока простое MessageBox)
                MessageBox.Show($"Маршрут: {rd.RouteDisplay}\nНачало: {rd.StartFull}\nКонец: {rd.EndFull}\nАвтобус: {rd.BusDisplay}\nВодитель: {rd.DriverName}\nСтатус: {rd.Status}", "Детали рейса", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else MessageBox.Show("Выберите рейс.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
