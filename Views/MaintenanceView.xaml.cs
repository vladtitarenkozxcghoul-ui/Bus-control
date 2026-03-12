using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Avtobusy.Models;
using Avtobusy.Services;

namespace Avtobusy.Views
{
    public partial class MaintenanceView : BasePage  // ИЗМЕНЕНО: наследуем от BasePage
    {
        private const string cs = "Data Source=Data/autobusy.db";
        private List<MaintenanceItem> allItems = new();

        public MaintenanceView()
        {
            InitializeComponent();
            // LoadData() вызывается автоматически в BasePage_Loaded
        }

        // ИЗМЕНЕНО: Добавляем метод LoadData
        protected override void LoadData()
        {
            try
            {
                PopulateFilterBus();
                LoadMaintenanceData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных ТО: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void PopulateFilterBus()
        {
            // Заполняем выпадающий список автобусов для фильтра.
            try
            {
                FilterBus.Items.Clear();
                FilterBus.Items.Add(new ComboBoxItem { Content = "(все)", Tag = null, IsSelected = true });

                using var conn = new SqliteConnection(cs);
                conn.Open();
                using var cmd = new SqliteCommand("SELECT Id, Number FROM Buses ORDER BY Number", conn);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    var id = r.IsDBNull(0) ? 0 : r.GetInt32(0);
                    var num = r.IsDBNull(1) ? "" : r.GetString(1);
                    FilterBus.Items.Add(new ComboBoxItem { Content = num, Tag = id });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки фильтра автобусов: {ex.Message}");
            }
        }

        public class MaintenanceItem
        {
            public int Id { get; set; }
            public int? BusId { get; set; }
            public string BusNumber { get; set; } = "";
            public string Description { get; set; } = "";
            public string StartDate { get; set; } = "";
            public string EndDate { get; set; } = "";
            public string Status { get; set; } = "";
        }

        private static string CombineDateTime(string datePart, string timePart)
        {
            if (string.IsNullOrWhiteSpace(datePart))
                return "";

            // если есть время — показать с временем, иначе только дата
            if (string.IsNullOrWhiteSpace(timePart))
            {
                if (DateTime.TryParse(datePart, out var dt)) return dt.ToString("yyyy-MM-dd");
                return datePart;
            }

            if (DateTime.TryParse($"{datePart} {timePart}", out var dtt))
                return dtt.ToString("yyyy-MM-dd HH:mm");

            // fallback
            return $"{datePart} {timePart}";
        }

        private void LoadMaintenanceData()
        {
            allItems.Clear();

            try
            {
                using var conn = new SqliteConnection(cs);
                conn.Open();

                string sql = @"
                    SELECT M.Id, M.BusId, B.Number,
                           M.Description,
                           M.StartDate, M.StartTime,
                           M.EndDate, M.EndTime,
                           M.Status
                    FROM MaintenanceRequests M
                    LEFT JOIN Buses B ON B.Id = M.BusId
                    ORDER BY M.StartDate, M.StartTime
                ";

                using var cmd = new SqliteCommand(sql, conn);
                using var reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    string sd = reader.IsDBNull(4) ? "" : reader.GetString(4);
                    string st = reader.IsDBNull(5) ? "" : reader.GetString(5);
                    string ed = reader.IsDBNull(6) ? "" : reader.GetString(6);
                    string et = reader.IsDBNull(7) ? "" : reader.GetString(7);

                    var item = new MaintenanceItem
                    {
                        Id = reader.IsDBNull(0) ? 0 : reader.GetInt32(0),
                        BusId = reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1),
                        BusNumber = reader.IsDBNull(2) ? "" : reader.GetString(2),
                        Description = reader.IsDBNull(3) ? "" : reader.GetString(3),
                        StartDate = CombineDateTime(sd, st),
                        EndDate = CombineDateTime(ed, et),
                        Status = reader.IsDBNull(8) ? "" : reader.GetString(8)
                    };

                    allItems.Add(item);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке данных ТО:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            ApplyFiltersToGrid();
        }

        private void ApplyFiltersToGrid()
        {
            if (MaintenanceGrid == null) return;

            IEnumerable<MaintenanceItem> q = allItems;

            // фильтр по статусу
            if (FilterStatus != null && FilterStatus.SelectedItem is ComboBoxItem selectedStatus && (string)selectedStatus.Content != "(все)")
            {
                var st = (string)selectedStatus.Content;
                q = q.Where(x => string.Equals(x.Status ?? "", st, StringComparison.OrdinalIgnoreCase));
            }

            // фильтр по автобусу
            if (FilterBus != null && FilterBus.SelectedItem is ComboBoxItem cbItem && cbItem.Tag is int busId)
            {
                q = q.Where(x => x.BusId.HasValue && x.BusId.Value == busId);
            }

            // фильтр по дате от (по StartDate)
            if (FilterStartDate != null && FilterStartDate.SelectedDate.HasValue)
            {
                var d0 = FilterStartDate.SelectedDate.Value.Date;
                q = q.Where(x =>
                {
                    if (DateTime.TryParse(x.StartDate, out var sx)) return sx.Date >= d0;
                    return false;
                });
            }

            // фильтр по дате до (по EndDate)
            if (FilterEndDate != null && FilterEndDate.SelectedDate.HasValue)
            {
                var d1 = FilterEndDate.SelectedDate.Value.Date;
                q = q.Where(x =>
                {
                    if (DateTime.TryParse(x.EndDate, out var ex)) return ex.Date <= d1;
                    return false;
                });
            }

            // Только активные: now между start и end
            if (FilterOnlyActive != null && FilterOnlyActive.IsChecked == true)
            {
                var now = DateTime.Now;
                q = q.Where(x =>
                {
                    if (DateTime.TryParse(x.StartDate, out var s) && DateTime.TryParse(x.EndDate, out var e))
                        return s <= now && now <= e;
                    return false;
                });
            }

            MaintenanceGrid.ItemsSource = q.ToList();
        }

        private void FilterChanged(object sender, RoutedEventArgs e) => ApplyFiltersToGrid();

        private void AddMaintenance(object sender, RoutedEventArgs e)
        {
            var w = new AddMaintenanceWindow();
            w.Owner = Application.Current.MainWindow;
            if (w.ShowDialog() == true) LoadData();
        }

        private void EditMaintenance(object sender, RoutedEventArgs e)
        {
            if (MaintenanceGrid.SelectedItem is not MaintenanceItem item)
            {
                MessageBox.Show("Выберите запись.");
                return;
            }

            var w = new AddMaintenanceWindow(item);
            w.Owner = Application.Current.MainWindow;
            if (w.ShowDialog() == true) LoadData();
        }

        private void DeleteMaintenance(object sender, RoutedEventArgs e)
        {
            if (MaintenanceGrid.SelectedItem is not MaintenanceItem item)
            {
                MessageBox.Show("Выберите запись.");
                return;
            }

            if (MessageBox.Show("Удалить выбранную запись ТО?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            try
            {
                using var conn = new SqliteConnection(cs);
                conn.Open();
                using var cmd = new SqliteCommand("DELETE FROM MaintenanceRequests WHERE Id=@id", conn);
                cmd.Parameters.AddWithValue("@id", item.Id);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при удалении:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            LoadData();
        }

        private void OpenHistory(object sender, RoutedEventArgs e)
        {
            if (MaintenanceGrid.SelectedItem is not MaintenanceItem item)
            {
                MessageBox.Show("Выберите запись.");
                return;
            }

            if (!item.BusId.HasValue)
            {
                MessageBox.Show("У этой записи нет привязанного автобуса.");
                return;
            }

            var w = new BusMaintenanceHistoryWindow(item.BusId.Value, item.BusNumber);
            w.Owner = Application.Current.MainWindow;
            w.ShowDialog();
        }
    }
}
