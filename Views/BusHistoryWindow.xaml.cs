using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Windows;

namespace Avtobusy.Views
{
    public partial class BusHistoryWindow : Window
    {
        private readonly int busId;
        private readonly string busNumber;
        private const string cs = "Data Source=Data/autobusy.db";

        public BusHistoryWindow(int busId, string busNumber)
        {
            InitializeComponent();
            this.busId = busId;
            this.busNumber = busNumber;

            TitleText.Text = $"История рейсов автобуса: {busNumber}";
            LoadHistory();
        }

        private void LoadHistory()
        {
            var list = new List<HistoryRow>();

            using var conn = new SqliteConnection(cs);
            conn.Open();

            string sql = @"
                SELECT R.StartDate, R.StartTime, R.EndDate, R.EndTime, R.StartPoint, R.EndPoint, R.Status, D.Name
                FROM RouteRequests R
                LEFT JOIN Drivers D ON D.Id = R.DriverId
                WHERE R.BusId = @id
                ORDER BY R.StartDate, R.StartTime
            ";

            using var cmd = new SqliteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", busId);
            using var r = cmd.ExecuteReader();

            while (r.Read())
            {
                string sd = r.IsDBNull(0) ? "" : r.GetString(0);
                string st = r.IsDBNull(1) ? "" : r.GetString(1);
                string ed = r.IsDBNull(2) ? "" : r.GetString(2);
                string et = r.IsDBNull(3) ? "" : r.GetString(3);

                string sp = r.IsDBNull(4) ? "" : r.GetString(4);
                string ep = r.IsDBNull(5) ? "" : r.GetString(5);
                string status = r.IsDBNull(6) ? "" : r.GetString(6);
                string driver = r.IsDBNull(7) ? "" : r.GetString(7);

                var startStr = (sd + " " + st).Trim();
                var endStr = (ed + " " + et).Trim();

                DateTime sdt, edt;
                TimeSpan? duration = null;

                if (DateTime.TryParse(startStr, out sdt) && DateTime.TryParse(endStr, out edt))
                {
                    duration = edt - sdt;
                }

                list.Add(new HistoryRow
                {
                    Date = sd ?? "",
                    Time = st ?? "",
                    Route = string.IsNullOrWhiteSpace(sp) && string.IsNullOrWhiteSpace(ep) ? "-" : $"{sp} → {ep}",
                    Driver = driver ?? "",
                    Status = status ?? "",
                    Duration = duration.HasValue ? $"{(int)duration.Value.TotalHours} ч {duration.Value.Minutes} мин" : ""
                });
            }

            HistoryGrid.ItemsSource = list;
        }

        private class HistoryRow
        {
            public string Date { get; set; }
            public string Time { get; set; }
            public string Route { get; set; }
            public string Driver { get; set; }
            public string Status { get; set; }
            public string Duration { get; set; }
        }
    }
}
