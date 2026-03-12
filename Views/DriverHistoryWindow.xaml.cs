using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Avtobusy.Models;

namespace Avtobusy.Views
{
    public partial class DriverHistoryWindow : Window
    {
        private const string connectionString = "Data Source=Data/autobusy.db";
        private readonly int driverId;

        public DriverHistoryWindow(int driverId)
        {
            InitializeComponent();
            this.driverId = driverId;

            LoadHistory();
        }

        private class HistoryRow
        {
            public string StartDate { get; set; }
            public string StartTime { get; set; }
            public string EndDate { get; set; }
            public string EndTime { get; set; }
            public string RouteDisplay { get; set; }
            public string BusDisplay { get; set; }
            public string Status { get; set; }
            public string Duration { get; set; }
        }

        private void LoadHistory()
        {
            var list = new List<HistoryRow>();
            string driverName = "";

            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            // Получим имя водителя
            using (var cmd = new SqliteCommand("SELECT Name FROM Drivers WHERE Id=@id", conn))
            {
                cmd.Parameters.AddWithValue("@id", driverId);
                driverName = cmd.ExecuteScalar()?.ToString() ?? "";
            }

            DriverNameLabel.Text = $"Водитель: {driverName}";

            // Основной запрос истории рейсов
            string sql = @"
                SELECT 
                    R.StartDate, R.StartTime,
                    R.EndDate, R.EndTime,
                    R.StartPoint, R.EndPoint,
                    B.Number, D2.Name,
                    R.Status
                FROM RouteRequests R
                LEFT JOIN Buses B ON R.BusId = B.Id
                LEFT JOIN Drivers D2 ON R.DriverId = D2.Id
                WHERE R.DriverId = @id
                ORDER BY R.StartDate, R.StartTime
            ";

            using var cmd2 = new SqliteCommand(sql, conn);
            cmd2.Parameters.AddWithValue("@id", driverId);

            using var r = cmd2.ExecuteReader();
            while (r.Read())
            {
                var row = new HistoryRow
                {
                    StartDate = r.IsDBNull(0) ? "" : r.GetString(0),
                    StartTime = r.IsDBNull(1) ? "" : r.GetString(1),
                    EndDate = r.IsDBNull(2) ? "" : r.GetString(2),
                    EndTime = r.IsDBNull(3) ? "" : r.GetString(3),

                    RouteDisplay = $"{(r.IsDBNull(4) ? "-" : r.GetString(4))} → {(r.IsDBNull(5) ? "-" : r.GetString(5))}",

                    BusDisplay = r.IsDBNull(6) ? "-" : r.GetString(6),

                    Status = r.IsDBNull(8) ? "" : r.GetString(8)
                };

                // вычислим длительность
                if (DateTime.TryParse($"{row.StartDate} {row.StartTime}", out var s) &&
                    DateTime.TryParse($"{row.EndDate} {row.EndTime}", out var e))
                {
                    var diff = e - s;
                    row.Duration = $"{diff.Hours} ч {diff.Minutes} мин";
                }
                else
                {
                    row.Duration = "-";
                }

                list.Add(row);
            }

            GridHistory.ItemsSource = list;

            // Итоги
            int count = list.Count;

            double totalHours = list.Sum(x =>
            {
                if (DateTime.TryParse($"{x.StartDate} {x.StartTime}", out var s) &&
                    DateTime.TryParse($"{x.EndDate} {x.EndTime}", out var e))
                {
                    return (e - s).TotalHours;
                }
                return 0;
            });

            SummaryText.Text = $"Всего рейсов: {count}, отработано: {totalHours:F1} часов";
        }
    }
}
