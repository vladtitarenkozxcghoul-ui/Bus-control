using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Avtobusy.Models;

namespace Avtobusy.Views
{
    public partial class AddRequestWindow : Window
    {
        private const string connectionString = "Data Source=Data/autobusy.db";
        private Models.RouteRequest? editing = null;

        public AddRequestWindow(Models.RouteRequest? request = null)
        {
            InitializeComponent();
            editing = request;

            LoadRoutes();
            LoadBuses();
            LoadDrivers();

            StartDatePicker.SelectedDate = DateTime.Now.Date;
            EndDatePicker.SelectedDate = DateTime.Now.Date;

            if (editing != null)
            {
                if (editing.RouteId.HasValue)
                {
                    RouteCombo.SelectedValue = editing.RouteId.Value;
                }

                if (DateTime.TryParse(editing.StartDate, out var sd)) StartDatePicker.SelectedDate = sd;
                if (DateTime.TryParse(editing.EndDate, out var ed)) EndDatePicker.SelectedDate = ed;

                StartTimeBox.Text = editing.StartTime ?? "";
                EndTimeBox.Text = editing.EndTime ?? "";

                if (editing.BusId.HasValue) BusCombo.SelectedValue = editing.BusId.Value;
                if (editing.DriverId.HasValue) DriverCombo.SelectedValue = editing.DriverId.Value;

                if (!string.IsNullOrWhiteSpace(editing.Status))
                {
                    foreach (ComboBoxItem it in StatusCombo.Items)
                    {
                        if ((string)it.Content == editing.Status) { StatusCombo.SelectedItem = it; break; }
                    }
                }
            }
            else
            {
                StatusCombo.SelectedIndex = 0;
            }
        }

        private void LoadRoutes()
        {
            var list = new List<Route>();
            using var conn = new SqliteConnection(connectionString);
            conn.Open();
            using var cmd = new SqliteCommand("SELECT Id, Name, StartPoint, EndPoint, DistanceKm FROM Routes ORDER BY Name", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new Route
                {
                    Id = reader.GetInt32(0),
                    Name = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    StartPoint = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    EndPoint = reader.IsDBNull(3) ? "" : reader.GetString(3),
                    DistanceKm = reader.IsDBNull(4) ? 0.0 : reader.GetDouble(4)
                });
            }
            RouteCombo.ItemsSource = list;
        }

        private void LoadBuses()
        {
            var list = new List<Models.Bus>();
            using var conn = new SqliteConnection(connectionString);
            conn.Open();
            using var cmd = new SqliteCommand("SELECT Id, Number, Model, Capacity, Mileage FROM Buses ORDER BY Number", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new Models.Bus
                {
                    Id = reader.GetInt32(0),
                    Number = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    Model = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    Capacity = reader.IsDBNull(3) ? 0 : reader.GetInt32(3),
                    Mileage = reader.IsDBNull(4) ? 0.0 : reader.GetDouble(4)
                });
            }
            BusCombo.ItemsSource = list;
        }

        private void LoadDrivers()
        {
            var list = new List<Models.Driver>();
            using var conn = new SqliteConnection(connectionString);
            conn.Open();
            using var cmd = new SqliteCommand("SELECT Id, Name, LicenseNumber, Experience FROM Drivers ORDER BY Name", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new Models.Driver
                {
                    Id = reader.GetInt32(0),
                    Name = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    LicenseNumber = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    Experience = reader.IsDBNull(3) ? 0 : reader.GetInt32(3)
                });
            }
            DriverCombo.ItemsSource = list;
        }

        private static bool TryCombineDateTime(DateTime? date, string timeText, out DateTime result)
        {
            result = default;
            if (!date.HasValue) return false;

            var datePart = date.Value.Date;
            timeText = (timeText ?? "").Trim();

            if (string.IsNullOrEmpty(timeText))
            {
                result = datePart;
                return true;
            }

            if (TimeSpan.TryParse(timeText, CultureInfo.InvariantCulture, out var ts))
            {
                result = datePart + ts;
                return true;
            }

            if (DateTime.TryParse($"{datePart:yyyy-MM-dd} {timeText}", out var dt))
            {
                result = dt;
                return true;
            }

            return false;
        }

        private static bool IntervalsOverlap(DateTime aStart, DateTime aEnd, DateTime bStart, DateTime bEnd)
        {
            return aStart < bEnd && bStart < aEnd;
        }

        private bool TryFindDriverConflict(SqliteConnection conn, int driverId, DateTime newStart, DateTime newEnd, int? excludeId, out (int Id, string StartPoint, string EndPoint, DateTime Start, DateTime End) conflict)
        {
            conflict = default;

            using var cmd = new SqliteCommand(
                @"SELECT Id, StartPoint, EndPoint, StartDate, StartTime, EndDate, EndTime 
          FROM RouteRequests 
          WHERE DriverId=@d",
                conn);

            cmd.Parameters.AddWithValue("@d", driverId);
            using var r = cmd.ExecuteReader();

            while (r.Read())
            {
                int id = r.GetInt32(0);
                if (excludeId.HasValue && id == excludeId.Value) continue;

                var sp = r.IsDBNull(1) ? "" : r.GetString(1);
                var ep = r.IsDBNull(2) ? "" : r.GetString(2);
                var sd = r.IsDBNull(3) ? "" : r.GetString(3);
                var st = r.IsDBNull(4) ? "" : r.GetString(4);
                var ed = r.IsDBNull(5) ? "" : r.GetString(5);
                var et = r.IsDBNull(6) ? "" : r.GetString(6);
                // Убрали чтение 7-й колонки (Date)

                DateTime sdt = DateTime.MinValue, edt = DateTime.MaxValue;
                bool ok = false;

                if (!string.IsNullOrWhiteSpace(sd))
                {
                    if (DateTime.TryParse(sd, out var parsedS))
                    {
                        if (!TryCombineDateTime(parsedS, st, out sdt)) sdt = parsedS.Date;
                        if (DateTime.TryParse(ed, out var parsedE))
                        {
                            if (!TryCombineDateTime(parsedE, et, out edt)) edt = parsedE.Date.AddDays(1);
                        }
                        else edt = parsedS.Date.AddDays(1);
                        ok = true;
                    }
                }

                if (!ok)
                {
                    conflict = (id, sp, ep, DateTime.MinValue, DateTime.MaxValue);
                    return true;
                }

                if (IntervalsOverlap(newStart, newEnd, sdt, edt))
                {
                    conflict = (id, sp, ep, sdt, edt);
                    return true;
                }
            }

            return false;
        }

        private bool IsBusUnavailable(SqliteConnection conn, int busId, DateTime newStart, DateTime newEnd, int? excludeId, out (int Id, string Desc, DateTime Start, DateTime End) info)
        {
            info = default;

            // 1. Проверяем ТО
            using (var cmd = new SqliteCommand(
                @"SELECT Id, StartDate, StartTime, EndDate, EndTime, Description 
          FROM MaintenanceRequests 
          WHERE BusId=@b AND Status != 'Завершено'", conn))
            {
                cmd.Parameters.AddWithValue("@b", busId);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    var id = r.GetInt32(0);
                    var sd = r.IsDBNull(1) ? "" : r.GetString(1);
                    var st = r.IsDBNull(2) ? "" : r.GetString(2);
                    var ed = r.IsDBNull(3) ? "" : r.GetString(3);
                    var et = r.IsDBNull(4) ? "" : r.GetString(4);
                    var desc = r.IsDBNull(5) ? "" : r.GetString(5);

                    DateTime sdt = DateTime.MinValue, edt = DateTime.MaxValue;

                    if (!string.IsNullOrWhiteSpace(sd) && DateTime.TryParse(sd, out var pS))
                    {
                        if (!TryCombineDateTime(pS, st, out sdt)) sdt = pS.Date;
                        if (DateTime.TryParse(ed, out var pE))
                        {
                            if (!TryCombineDateTime(pE, et, out edt)) edt = pE.Date.AddDays(1);
                        }
                        else edt = pS.Date.AddDays(1);

                        if (IntervalsOverlap(newStart, newEnd, sdt, edt))
                        {
                            info = (id, "ТО: " + desc, sdt, edt);
                            return true;
                        }
                    }
                }
            }

            // 2. Проверяем другие рейсы
            using (var cmd = new SqliteCommand(
                @"SELECT Id, StartDate, StartTime, EndDate, EndTime 
          FROM RouteRequests 
          WHERE BusId=@b AND Status != 'Отменен'", conn))
            {
                cmd.Parameters.AddWithValue("@b", busId);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    var id = r.GetInt32(0);
                    if (excludeId.HasValue && excludeId.Value == id) continue;

                    var sd = r.IsDBNull(1) ? "" : r.GetString(1);
                    var st = r.IsDBNull(2) ? "" : r.GetString(2);
                    var ed = r.IsDBNull(3) ? "" : r.GetString(3);
                    var et = r.IsDBNull(4) ? "" : r.GetString(4);

                    DateTime sdt = DateTime.MinValue, edt = DateTime.MaxValue;

                    if (!string.IsNullOrWhiteSpace(sd) && DateTime.TryParse(sd, out var pS))
                    {
                        if (!TryCombineDateTime(pS, st, out sdt)) sdt = pS.Date;
                        if (DateTime.TryParse(ed, out var pE))
                        {
                            if (!TryCombineDateTime(pE, et, out edt)) edt = pE.Date.AddDays(1);
                        }
                        else edt = pS.Date.AddDays(1);

                        if (IntervalsOverlap(newStart, newEnd, sdt, edt))
                        {
                            info = (id, "Другой рейс", sdt, edt);
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private void Save(object sender, RoutedEventArgs e)
        {
            try
            {
                if (RouteCombo.SelectedValue == null)
                {
                    MessageBox.Show("Выберите маршрут.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!TryCombineDateTime(StartDatePicker.SelectedDate, StartTimeBox.Text?.Trim() ?? "", out var startDT))
                {
                    MessageBox.Show("Неверная дата/время начала.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (!TryCombineDateTime(EndDatePicker.SelectedDate, EndTimeBox.Text?.Trim() ?? "", out var endDT))
                {
                    MessageBox.Show("Неверная дата/время конца.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (endDT <= startDT)
                {
                    MessageBox.Show("Конец должен быть позже начала.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                int routeId = RouteCombo.SelectedValue is int r ? r : Convert.ToInt32(RouteCombo.SelectedValue);
                int? busId = BusCombo.SelectedValue is int b ? b : (BusCombo.SelectedValue != null ? Convert.ToInt32(BusCombo.SelectedValue) : (int?)null);
                int? driverId = DriverCombo.SelectedValue is int d ? d : (DriverCombo.SelectedValue != null ? Convert.ToInt32(DriverCombo.SelectedValue) : (int?)null);

                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                // проверка занятости автобуса
                if (busId.HasValue)
                {
                    if (IsBusUnavailable(conn, busId.Value, startDT, endDT, editing?.Id, out var busInfo))
                    {
                        MessageBox.Show($"Автобус занят: {busInfo.Start:yyyy-MM-dd HH:mm} — {busInfo.End:yyyy-MM-dd HH:mm}\nОписание: {busInfo.Desc}", "Ошибка: автобус занят", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }

                // проверка занятости водителя
                if (driverId.HasValue)
                {
                    if (TryFindDriverConflict(conn, driverId.Value, startDT, endDT, editing?.Id, out var conflict))
                    {
                        MessageBox.Show($"Водитель занят: {conflict.Start:yyyy-MM-dd HH:mm} — {conflict.End:yyyy-MM-dd HH:mm}\nМаршрут: {conflict.StartPoint} → {conflict.EndPoint}", "Ошибка: водитель занят", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }

                var status = (StatusCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Запланирован";

                // Запись с RouteId
                if (editing == null)
                {
                    using var cmd = new SqliteCommand(
                        @"INSERT INTO RouteRequests (RouteId, StartPoint, EndPoint, StartDate, StartTime, EndDate, EndTime, BusId, DriverId, Status)
                  VALUES (@rid, @sp, @ep, @sd, @st, @ed, @et, @b, @d, @stt)", conn);
                    cmd.Parameters.AddWithValue("@rid", routeId);

                    var selectedRoute = RouteCombo.SelectedItem as Route;
                    cmd.Parameters.AddWithValue("@sp", selectedRoute?.StartPoint ?? "");
                    cmd.Parameters.AddWithValue("@ep", selectedRoute?.EndPoint ?? "");

                    cmd.Parameters.AddWithValue("@sd", startDT.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@st", startDT.ToString("HH:mm"));
                    cmd.Parameters.AddWithValue("@ed", endDT.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@et", endDT.ToString("HH:mm"));
                    cmd.Parameters.AddWithValue("@b", busId.HasValue ? busId.Value : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@d", driverId.HasValue ? driverId.Value : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@stt", status);
                    cmd.ExecuteNonQuery();
                }
                else
                {
                    using var cmd = new SqliteCommand(
                        @"UPDATE RouteRequests SET RouteId=@rid, StartPoint=@sp, EndPoint=@ep, StartDate=@sd, StartTime=@st, EndDate=@ed, EndTime=@et, BusId=@b, DriverId=@d, Status=@stt WHERE Id=@id", conn);
                    cmd.Parameters.AddWithValue("@rid", routeId);

                    var selectedRoute = RouteCombo.SelectedItem as Route;
                    cmd.Parameters.AddWithValue("@sp", selectedRoute?.StartPoint ?? "");
                    cmd.Parameters.AddWithValue("@ep", selectedRoute?.EndPoint ?? "");

                    cmd.Parameters.AddWithValue("@sd", startDT.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@st", startDT.ToString("HH:mm"));
                    cmd.Parameters.AddWithValue("@ed", endDT.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@et", endDT.ToString("HH:mm"));
                    cmd.Parameters.AddWithValue("@b", busId.HasValue ? busId.Value : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@d", driverId.HasValue ? driverId.Value : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@stt", status);
                    cmd.Parameters.AddWithValue("@id", editing.Id);
                    cmd.ExecuteNonQuery();
                }

                DialogResult = true;
                Close();
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 5) // database is locked
            {
                MessageBox.Show("База данных временно заблокирована. Попробуйте еще раз через несколько секунд.", "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Произошла ошибка при сохранении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
