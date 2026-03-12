using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Windows;

namespace Avtobusy.Views
{
    public partial class BusMaintenanceHistoryWindow : Window
    {
        private readonly int _busId;
        private readonly string _busNumber;
        private readonly string cs = "Data Source=Data/autobusy.db";
        private int? busId;

        public BusMaintenanceHistoryWindow(int busId, string busNumber)
        {
            InitializeComponent();

            _busId = busId;
            _busNumber = busNumber;

            Title = $"История ТО — {busNumber}";

            LoadHistory();
        }

        public BusMaintenanceHistoryWindow(int? busId, string busNumber)
        {
            this.busId = busId;
            _busNumber = busNumber;
        }

        private void LoadHistory()
        {
            var list = new List<HistoryItem>();

            using var conn = new SqliteConnection(cs);
            conn.Open();

            using var p = new SqliteCommand("PRAGMA table_info('MaintenanceRequests')", conn);
            using var pr = p.ExecuteReader();

            bool hasDate = false;
            bool hasStart = false;
            bool hasEnd = false;

            while (pr.Read())
            {
                string col = pr.IsDBNull(1) ? "" : pr.GetString(1);

                if (col == "Date") hasDate = true;
                if (col == "StartDate") hasStart = true;
                if (col == "EndDate") hasEnd = true;
            }

            string sql;

            if (hasStart && hasEnd)
            {
                sql = @"SELECT Description, StartDate, StartTime, EndDate, EndTime, Status
                        FROM MaintenanceRequests
                        WHERE BusId=@id
                        ORDER BY StartDate";
            }
            else if (hasDate)
            {
                sql = @"SELECT Description, Date AS StartDate, '' AS StartTime,
                                Date AS EndDate, '' AS EndTime, Status
                        FROM MaintenanceRequests
                        WHERE BusId=@id
                        ORDER BY Date";
            }
            else
            {
                sql = @"SELECT Description, '' AS StartDate, '' AS StartTime,
                                '' AS EndDate, '' AS EndTime, Status
                        FROM MaintenanceRequests
                        WHERE BusId=@id";
            }

            using var cmd = new SqliteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", _busId);   // ✔ правильное поле

            using var r = cmd.ExecuteReader();

            while (r.Read())
            {
                string sd = r.IsDBNull(1) ? "" : r.GetString(1);
                string st = r.IsDBNull(2) ? "" : r.GetString(2);
                string ed = r.IsDBNull(3) ? "" : r.GetString(3);
                string et = r.IsDBNull(4) ? "" : r.GetString(4);

                list.Add(new HistoryItem
                {
                    Description = r.IsDBNull(0) ? "" : r.GetString(0),
                    Start = Combine(sd, st),
                    End = Combine(ed, et),
                    Status = r.IsDBNull(5) ? "" : r.GetString(5)
                });
            }

            HistoryGrid.ItemsSource = list;
        }

        private static string Combine(string d, string t)
        {
            if (string.IsNullOrWhiteSpace(d)) return "";
            if (DateTime.TryParse($"{d} {t}", out var dt))
                return dt.ToString("yyyy-MM-dd HH:mm");
            return d;
        }

        private class HistoryItem
        {
            public string Description { get; set; }
            public string Start { get; set; }
            public string End { get; set; }
            public string Status { get; set; }
        }
    }
}
