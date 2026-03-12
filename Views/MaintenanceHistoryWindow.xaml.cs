using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Reflection.PortableExecutable;
using System.Windows;

namespace Avtobusy.Views
{
    public partial class MaintenanceHistoryWindow : Window
    {
        private const string cs = "Data Source=Data/autobusy.db";
        private readonly int busId;

        public MaintenanceHistoryWindow(int busId)
        {
            InitializeComponent();
            this.busId = busId;
            LoadHistory();
        }

        private void LoadHistory()
        {
            var list = new List<(string Start, string End, string Desc, string Status)>();
            string busNum = "";

            using var conn = new SqliteConnection(cs);
            conn.Open();

            // try to read bus number
            using (var bcmd = new SqliteCommand("SELECT Number FROM Buses WHERE Id=@id", conn))
            {
                bcmd.Parameters.AddWithValue("@id", busId);
                var v = bcmd.ExecuteScalar();
                if (v != null) busNum = v.ToString();
            }

            using var cmd = new SqliteCommand(
                @"SELECT StartDate, StartTime, EndDate, EndTime, Description, Status
                  FROM MaintenanceRequests WHERE BusId=@b ORDER BY StartDate DESC, StartTime DESC", conn);
            cmd.Parameters.AddWithValue("@b", busId);

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var sd = r.IsDBNull(0) ? "" : r.GetString(0);
                var st = r.IsDBNull(1) ? "" : r.GetString(1);
                var ed = r.IsDBNull(2) ? "" : r.GetString(2);
                var et = r.IsDBNull(3) ? "" : r.GetString(3);
                var desc = r.IsDBNull(4) ? "" : r.GetString(4);
                var status = r.IsDBNull(5) ? "" : r.GetString(5);

                string startFull = string.IsNullOrWhiteSpace(sd) ? "" : (string.IsNullOrWhiteSpace(st) ? sd : $"{sd} {st}");
                string endFull = string.IsNullOrWhiteSpace(ed) ? "" : (string.IsNullOrWhiteSpace(et) ? ed : $"{ed} {et}");

                list.Add((startFull, endFull, desc, status));
            }

            Header.Text = string.IsNullOrWhiteSpace(busNum) ? "История ТО" : $"История ТО — автобус {busNum}";
            HistoryGrid.ItemsSource = list.ConvertAll(x => new { StartDate = x.Start, EndDate = x.End, Description = x.Desc, Status = x.Status });
        }
    }
}
