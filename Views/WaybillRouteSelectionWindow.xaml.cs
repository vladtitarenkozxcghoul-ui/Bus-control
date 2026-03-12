using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Avtobusy.Models;

namespace Avtobusy.Views
{
    public partial class WaybillRouteSelectionWindow : Window
    {
        private const string connectionString = "Data Source=Data/autobusy.db";
        private List<RouteRequest> _allRouteRequests = new List<RouteRequest>();
        public RouteRequest? SelectedRouteRequest { get; private set; }

        public WaybillRouteSelectionWindow()
        {
            InitializeComponent();
            LoadFilters();
            LoadRouteRequests();

            // Подписка на события
            DateFromFilter.SelectedDateChanged += Filter_Changed;
            DateToFilter.SelectedDateChanged += Filter_Changed;
            DriverFilter.SelectionChanged += Filter_Changed;
            StatusFilter.SelectionChanged += Filter_Changed;
            RoutesGrid.SelectionChanged += RoutesGrid_SelectionChanged;
            SelectButton.Click += Select_Click;
        }

        private void LoadFilters()
        {
            DriverFilter.Items.Clear();
            DriverFilter.Items.Add("Все водители");

            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            using var cmd = new SqliteCommand("SELECT Id, Name FROM Drivers ORDER BY Name", conn);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                var id = reader.GetInt32(0);
                var name = reader.IsDBNull(1) ? "" : reader.GetString(1);
                DriverFilter.Items.Add(new ComboBoxItem { Content = name, Tag = id });
            }

            DriverFilter.SelectedIndex = 0;
            StatusFilter.SelectedIndex = 0;
            DateFromFilter.SelectedDate = DateTime.Now.AddDays(-7);
            DateToFilter.SelectedDate = DateTime.Now.AddDays(7);
        }

        private void LoadRouteRequests()
        {
            _allRouteRequests.Clear();
            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            string sql = @"
                SELECT R.Id, R.StartPoint, R.EndPoint, R.RouteId,
                       R.StartDate, R.StartTime, R.EndDate, R.EndTime,
                       R.BusId, R.DriverId, R.Status,
                       B.Number, B.Model, D.Name,
                       RT.Name as RouteName, RT.StartPoint as RouteStart, RT.EndPoint as RouteEnd
                FROM RouteRequests R
                LEFT JOIN Buses B ON R.BusId = B.Id
                LEFT JOIN Drivers D ON R.DriverId = D.Id
                LEFT JOIN Routes RT ON R.RouteId = RT.Id
                WHERE R.BusId IS NOT NULL AND R.DriverId IS NOT NULL
                ORDER BY R.StartDate, R.StartTime
            ";

            using var cmd = new SqliteCommand(sql, conn);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                var routeId = reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3);
                string routeDisplay;

                if (routeId.HasValue)
                {
                    var routeName = reader.IsDBNull(14) ? "" : reader.GetString(14);
                    var routeStart = reader.IsDBNull(15) ? "" : reader.GetString(15);
                    var routeEnd = reader.IsDBNull(16) ? "" : reader.GetString(16);

                    if (!string.IsNullOrWhiteSpace(routeName))
                    {
                        routeDisplay = $"{routeName} ({routeStart} → {routeEnd})";
                    }
                    else
                    {
                        routeDisplay = $"{routeStart} → {routeEnd}";
                    }
                }
                else
                {
                    var sp = reader.IsDBNull(1) ? "" : reader.GetString(1);
                    var ep = reader.IsDBNull(2) ? "" : reader.GetString(2);
                    routeDisplay = $"{sp} → {ep}";
                }

                var req = new RouteRequest
                {
                    Id = reader.IsDBNull(0) ? 0 : reader.GetInt32(0),
                    StartPoint = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    EndPoint = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    RouteId = routeId,
                    StartDate = reader.IsDBNull(4) ? "" : reader.GetString(4),
                    StartTime = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    EndDate = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    EndTime = reader.IsDBNull(7) ? "" : reader.GetString(7),
                    BusId = reader.IsDBNull(8) ? (int?)null : reader.GetInt32(8),
                    DriverId = reader.IsDBNull(9) ? (int?)null : reader.GetInt32(9),
                    Status = reader.IsDBNull(10) ? "" : reader.GetString(10),
                    BusDisplay = reader.IsDBNull(11) ? "-" : reader.GetString(11) + (reader.IsDBNull(12) ? "" : $" / {reader.GetString(12)}"),
                    DriverDisplay = reader.IsDBNull(13) ? "-" : reader.GetString(13),
                    RouteDisplay = routeDisplay
                };

                _allRouteRequests.Add(req);
            }

            ApplyFilters();
        }

        private void ApplyFilters()
        {
            var filtered = _allRouteRequests.AsEnumerable();

            if (DateFromFilter.SelectedDate.HasValue)
            {
                var fromDate = DateFromFilter.SelectedDate.Value.Date;
                filtered = filtered.Where(r =>
                    DateTime.TryParse(r.StartDate, out var date) && date.Date >= fromDate);
            }

            if (DateToFilter.SelectedDate.HasValue)
            {
                var toDate = DateToFilter.SelectedDate.Value.Date;
                filtered = filtered.Where(r =>
                    DateTime.TryParse(r.StartDate, out var date) && date.Date <= toDate);
            }

            if (DriverFilter.SelectedItem is ComboBoxItem driverItem && driverItem.Tag is int driverId)
            {
                filtered = filtered.Where(r => r.DriverId == driverId);
            }

            if (StatusFilter.SelectedItem is ComboBoxItem statusItem && statusItem.Content is string status && status != "Все")
            {
                filtered = filtered.Where(r => r.Status == status);
            }

            RoutesGrid.ItemsSource = filtered.ToList();
        }

        private void Filter_Changed(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void RoutesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            SelectButton.IsEnabled = RoutesGrid.SelectedItem != null;
        }

        private void Select_Click(object sender, RoutedEventArgs e)
        {
            if (RoutesGrid.SelectedItem is RouteRequest selected)
            {
                if (IsWaybillExists(selected.Id))
                {
                    if (MessageBox.Show("Для этого рейса уже существует путевой лист. Создать новый?",
                        "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                    {
                        return;
                    }
                }

                SelectedRouteRequest = selected;
                DialogResult = true;
                Close();
            }
        }

        private bool IsWaybillExists(int routeRequestId)
        {
            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            using var cmd = new SqliteCommand("SELECT COUNT(*) FROM Waybills WHERE RouteRequestId = @id", conn);
            cmd.Parameters.AddWithValue("@id", routeRequestId);

            var count = Convert.ToInt32(cmd.ExecuteScalar());
            return count > 0;
        }
    }
}