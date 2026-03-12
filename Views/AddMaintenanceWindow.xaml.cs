using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace Avtobusy.Views
{
    public partial class AddMaintenanceWindow : Window
    {
        private const string cs = "Data Source=Data/autobusy.db";
        private int? editingId = null;

        public AddMaintenanceWindow()
        {
            InitializeComponent();
            LoadBuses();
            StartDatePicker.SelectedDate = DateTime.Now.Date;
            EndDatePicker.SelectedDate = DateTime.Now.Date;
        }

        // Конструктор для редактирования — принимает MaintenanceItem из MaintenanceView
        public AddMaintenanceWindow(MaintenanceView.MaintenanceItem item) : this()
        {
            editingId = item.Id;

            // Если в item есть BusId, установим селект
            if (item.BusId.HasValue)
            {
                BusCombo.SelectedValue = item.BusId.Value;
            }

            // Попробуем разобрать start/end
            if (!string.IsNullOrWhiteSpace(item.StartDate))
            {
                if (DateTime.TryParse(item.StartDate, out var sd))
                {
                    StartDatePicker.SelectedDate = sd.Date;
                    StartTimeBox.Text = sd.ToString("HH:mm");
                }
                else
                {
                    var parts = item.StartDate.Split(' ');
                    if (DateTime.TryParse(parts[0], out var d0)) StartDatePicker.SelectedDate = d0.Date;
                    if (parts.Length > 1) StartTimeBox.Text = parts[1];
                }
            }

            if (!string.IsNullOrWhiteSpace(item.EndDate))
            {
                if (DateTime.TryParse(item.EndDate, out var ed))
                {
                    EndDatePicker.SelectedDate = ed.Date;
                    EndTimeBox.Text = ed.ToString("HH:mm");
                }
                else
                {
                    var parts = item.EndDate.Split(' ');
                    if (DateTime.TryParse(parts[0], out var d0)) EndDatePicker.SelectedDate = d0.Date;
                    if (parts.Length > 1) EndTimeBox.Text = parts[1];
                }
            }

            DescriptionBox.Text = item.Description;
            if (!string.IsNullOrWhiteSpace(item.Status))
            {
                foreach (ComboBoxItem it in StatusCombo.Items)
                {
                    if ((string)it.Content == item.Status)
                    {
                        StatusCombo.SelectedItem = it;
                        break;
                    }
                }
            }
        }

        private void LoadBuses()
        {
            var list = new List<Avtobusy.Models.Bus>();
            try
            {
                using var conn = new SqliteConnection(cs);
                conn.Open();
                using var cmd = new SqliteCommand("SELECT Id, Number, Model FROM Buses ORDER BY Number", conn);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new Avtobusy.Models.Bus
                    {
                        Id = r.IsDBNull(0) ? 0 : r.GetInt32(0),
                        Number = r.IsDBNull(1) ? "" : r.GetString(1),
                        Model = r.IsDBNull(2) ? "" : r.GetString(2)
                    });
                }
            }
            catch
            {
                // ignore
            }

            BusCombo.ItemsSource = list;
            BusCombo.DisplayMemberPath = "Number";
            BusCombo.SelectedValuePath = "Id";
        }

        private static bool TryCombineDateTime(DateTime? date, string timeText, out DateTime result)
        {
            result = default;
            if (!date.HasValue) return false;
            var d = date.Value.Date;
            timeText = timeText?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(timeText)) { result = d; return true; }
            if (TimeSpan.TryParse(timeText, out var ts)) { result = d + ts; return true; }
            return DateTime.TryParse($"{d:yyyy-MM-dd} {timeText}", out result);
        }

        // проверка пересечения интервалов
        private static bool IntervalsOverlap(DateTime aStart, DateTime aEnd, DateTime bStart, DateTime bEnd)
            => aStart < bEnd && bStart < aEnd;

        // проверяем, занят ли автобус рейсом в период
        private bool IsBusUsedByRoute(SqliteConnection conn, int busId, DateTime newStart, DateTime newEnd)
        {
            using var cmd = new SqliteCommand(
                @"SELECT StartDate, StartTime, EndDate, EndTime FROM RouteRequests WHERE BusId=@b", conn);
            cmd.Parameters.AddWithValue("@b", busId);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                string sd = r.IsDBNull(0) ? "" : r.GetString(0);
                string st = r.IsDBNull(1) ? "" : r.GetString(1);
                string ed = r.IsDBNull(2) ? "" : r.GetString(2);
                string et = r.IsDBNull(3) ? "" : r.GetString(3);

                if (TryCombineDateTime(DateTime.TryParse(sd, out var tmpS) ? tmpS : (DateTime?)null, st, out var sdt) &&
                    TryCombineDateTime(DateTime.TryParse(ed, out var tmpE) ? tmpE : (DateTime?)null, et, out var edt))
                {
                    if (IntervalsOverlap(newStart, newEnd, sdt, edt)) return true;
                }
                else
                {
                    // не удалось распарсить — консервативно считать автобус занятым
                    return true;
                }
            }
            return false;
        }

        private void Save(object sender, RoutedEventArgs e)
        {
            if (BusCombo.SelectedValue == null)
            {
                MessageBox.Show("Выберите автобус.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (StartDatePicker.SelectedDate == null || EndDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Укажите даты начала и конца.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!TryCombineDateTime(StartDatePicker.SelectedDate, StartTimeBox.Text?.Trim() ?? "", out var sdt))
            {
                MessageBox.Show("Неверный формат времени начала.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!TryCombineDateTime(EndDatePicker.SelectedDate, EndTimeBox.Text?.Trim() ?? "", out var edt))
            {
                MessageBox.Show("Неверный формат времени конца.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (edt <= sdt)
            {
                MessageBox.Show("Конец должен быть позже начала.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int busId = Convert.ToInt32(BusCombo.SelectedValue);

            try
            {
                using var conn = new SqliteConnection(cs);
                conn.Open();

                // проверка пересечений с рейсами
                if (IsBusUsedByRoute(conn, busId, sdt, edt))
                {
                    MessageBox.Show("Автобус занят в рейсе в выбранный период. Операция отменена.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string status = "";
                if (StatusCombo.SelectedItem is ComboBoxItem sci) status = sci.Content.ToString() ?? "";

                if (editingId == null)
                {
                    using var cmd = new SqliteCommand(
                        @"INSERT INTO MaintenanceRequests (BusId, StartDate, StartTime, EndDate, EndTime, Description, Status)
                          VALUES (@b,@sd,@st,@ed,@et,@desc,@stt)", conn);
                    cmd.Parameters.AddWithValue("@b", busId);
                    cmd.Parameters.AddWithValue("@sd", sdt.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@st", sdt.ToString("HH:mm"));
                    cmd.Parameters.AddWithValue("@ed", edt.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@et", edt.ToString("HH:mm"));
                    cmd.Parameters.AddWithValue("@desc", DescriptionBox.Text ?? "");
                    cmd.Parameters.AddWithValue("@stt", status);
                    cmd.ExecuteNonQuery();
                }
                else
                {
                    using var cmd = new SqliteCommand(
                        @"UPDATE MaintenanceRequests 
                          SET BusId=@b, StartDate=@sd, StartTime=@st, EndDate=@ed, EndTime=@et, Description=@desc, Status=@stt
                          WHERE Id=@id", conn);
                    cmd.Parameters.AddWithValue("@b", busId);
                    cmd.Parameters.AddWithValue("@sd", sdt.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@st", sdt.ToString("HH:mm"));
                    cmd.Parameters.AddWithValue("@ed", edt.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@et", edt.ToString("HH:mm"));
                    cmd.Parameters.AddWithValue("@desc", DescriptionBox.Text ?? "");
                    cmd.Parameters.AddWithValue("@stt", status);
                    cmd.Parameters.AddWithValue("@id", editingId.Value);
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении ТО:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            DialogResult = true;
            Close();
        }

        private void Cancel(object sender, RoutedEventArgs e) => Close();
    }
}
