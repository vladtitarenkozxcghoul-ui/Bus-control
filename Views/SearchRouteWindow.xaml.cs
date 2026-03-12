using Microsoft.Data.Sqlite;
using System;
using System.Text;
using System.Windows;

namespace Avtobusy.Views
{
    public partial class SearchRouteWindow : Window
    {
        private const string cs = "Data Source=Data/autobusy.db";

        public SearchRouteWindow()
        {
            InitializeComponent();
            LoadRoutes();
        }

        private void LoadRoutes()
        {
            RouteCombo.Items.Clear();
            using var conn = new SqliteConnection(cs);
            conn.Open();

            // ОБНОВЛЕННЫЙ запрос с информацией о маршрутах
            var sql = @"
                SELECT R.Id, 
                       COALESCE(RT.Name, R.StartPoint) as DisplayStart, 
                       COALESCE(RT.EndPoint, R.EndPoint) as DisplayEnd,
                       R.StartDate, R.StartTime, R.EndDate, R.EndTime,
                       RT.Name as RouteName
                FROM RouteRequests R
                LEFT JOIN Routes RT ON R.RouteId = RT.Id
                ORDER BY R.StartDate, R.StartTime;
            ";
            using var cmd = new SqliteCommand(sql, conn);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var id = r.IsDBNull(0) ? 0 : r.GetInt32(0);
                var displayStart = r.IsDBNull(1) ? "" : r.GetString(1);
                var displayEnd = r.IsDBNull(2) ? "" : r.GetString(2);
                var sd = r.IsDBNull(3) ? "" : r.GetString(3);
                var st = r.IsDBNull(4) ? "" : r.GetString(4);
                var ed = r.IsDBNull(5) ? "" : r.GetString(5);
                var et = r.IsDBNull(6) ? "" : r.GetString(6);
                var routeName = r.IsDBNull(7) ? "" : r.GetString(7);

                string start = Combine(sd, st);
                string end = Combine(ed, et);

                string title = string.IsNullOrEmpty(routeName) ?
                    $"{displayStart} → {displayEnd}   [{start} → {end}]" :
                    $"{routeName} ({displayStart} → {displayEnd})   [{start} → {end}]";

                var item = new System.Windows.Controls.ComboBoxItem { Content = title, Tag = id };
                RouteCombo.Items.Add(item);
            }
        }

        private static string Combine(string datePart, string timePart)
        {
            if (string.IsNullOrWhiteSpace(datePart) && string.IsNullOrWhiteSpace(timePart)) return "-";
            if (string.IsNullOrWhiteSpace(timePart)) return datePart.Trim();
            if (string.IsNullOrWhiteSpace(datePart)) return timePart.Trim();
            if (DateTime.TryParse($"{datePart} {timePart}", out var dt)) return dt.ToString("yyyy-MM-dd HH:mm");
            return $"{datePart} {timePart}";
        }

        private void RouteCombo_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            InfoBlock.Text = "";
            if (RouteCombo.SelectedItem == null) return;
            var sel = (System.Windows.Controls.ComboBoxItem)RouteCombo.SelectedItem;
            int id = sel.Tag is int i ? i : Convert.ToInt32(sel.Tag);

            using var conn = new SqliteConnection(cs);
            conn.Open();

            // ОБНОВЛЕННЫЙ запрос с информацией о маршруте
            var sql = @"
                SELECT R.StartPoint, R.EndPoint, R.RouteId,
                       R.StartDate, R.StartTime, R.EndDate, R.EndTime,
                       B.Number, B.Model,
                       D.Name, D.LicenseNumber, D.Experience,
                       R.Status,
                       RT.Name as RouteName, RT.StartPoint as RouteStart, RT.EndPoint as RouteEnd
                FROM RouteRequests R
                LEFT JOIN Buses B ON B.Id = R.BusId
                LEFT JOIN Drivers D ON D.Id = R.DriverId
                LEFT JOIN Routes RT ON R.RouteId = RT.Id
                WHERE R.Id = @id
                LIMIT 1;
            ";
            using var cmd = new SqliteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", id);
            using var r = cmd.ExecuteReader();
            if (!r.Read())
            {
                InfoBlock.Text = "Не удалось загрузить данные выбранного маршрута.";
                return;
            }

            var sp = r.IsDBNull(0) ? "" : r.GetString(0);
            var ep = r.IsDBNull(1) ? "" : r.GetString(1);
            var routeId = r.IsDBNull(2) ? (int?)null : r.GetInt32(2);
            var sd = r.IsDBNull(3) ? "" : r.GetString(3);
            var st = r.IsDBNull(4) ? "" : r.GetString(4);
            var ed = r.IsDBNull(5) ? "" : r.GetString(5);
            var et = r.IsDBNull(6) ? "" : r.GetString(6);

            var busNum = r.IsDBNull(7) ? "" : r.GetString(7);
            var busModel = r.IsDBNull(8) ? "" : r.GetString(8);

            var drvName = r.IsDBNull(9) ? "" : r.GetString(9);
            var drvLicense = r.IsDBNull(10) ? "" : r.GetString(10);
            var drvExp = r.IsDBNull(11) ? "" : r.GetValue(11).ToString();

            var status = r.IsDBNull(12) ? "" : r.GetString(12);

            var routeName = r.IsDBNull(13) ? "" : r.GetString(13);
            var routeStart = r.IsDBNull(14) ? "" : r.GetString(14);
            var routeEnd = r.IsDBNull(15) ? "" : r.GetString(15);

            var sb = new StringBuilder();

            // Отображаем информацию о маршруте
            if (routeId.HasValue && !string.IsNullOrEmpty(routeName))
            {
                sb.AppendLine($"Маршрут: {routeName}");
                sb.AppendLine($"Путь: {routeStart} → {routeEnd}");
            }
            else
            {
                sb.AppendLine($"Маршрут: {sp} → {ep}");
            }

            sb.AppendLine($"Время начала: {Combine(sd, st)}");
            sb.AppendLine($"Время конца:   {Combine(ed, et)}");
            sb.AppendLine();

            sb.AppendLine("Автобус:");
            sb.AppendLine(string.IsNullOrWhiteSpace(busNum) ? "  - нет данных" : $"  {busNum} {(string.IsNullOrWhiteSpace(busModel) ? "" : $" / {busModel}")}");
            sb.AppendLine();

            sb.AppendLine("Водитель:");
            if (string.IsNullOrWhiteSpace(drvName)) sb.AppendLine("  - нет данных");
            else
            {
                sb.AppendLine($"  {drvName}");
                if (!string.IsNullOrWhiteSpace(drvLicense)) sb.AppendLine($"  В/У: {drvLicense}");
                if (!string.IsNullOrWhiteSpace(drvExp)) sb.AppendLine($"  Стаж: {drvExp} лет");
            }
            sb.AppendLine();

            if (!string.IsNullOrWhiteSpace(status))
                sb.AppendLine($"Статус: {status}");

            InfoBlock.Text = sb.ToString();
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}
