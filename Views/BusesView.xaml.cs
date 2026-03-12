
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Avtobusy.Models;
using Avtobusy.Services;

namespace Avtobusy.Views
{
    public partial class BusesView : BasePage  // ИЗМЕНЕНО: наследуем от BasePage
    {
        private const string connectionString = "Data Source=Data/autobusy.db";
        private List<Bus> allBuses = new();

        public BusesView()
        {
            InitializeComponent();
            // LoadData() вызывается автоматически в BasePage_Loaded
        }

        // ИЗМЕНЕНО: Переименовываем метод в LoadData
        protected override void LoadData()
        {
            try
            {
                allBuses.Clear();

                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                // ПРОВЕРЯЕМ СТРУКТУРУ ТАБЛИЦЫ
                var checkCmd = new SqliteCommand("PRAGMA table_info(Buses)", conn);
                using var reader = checkCmd.ExecuteReader();
                var columns = new List<string>();
                while (reader.Read())
                {
                    columns.Add(reader.GetString(1));
                }

                // ФОРМИРУЕМ ЗАПРОС В ЗАВИСИМОСТИ ОТ НАЛИЧИЯ СТОЛБЦОВ
                string query = "SELECT Id, Number, Model, Capacity, Mileage";

                if (columns.Contains("FuelTankCapacity"))
                    query += ", FuelTankCapacity";
                else
                    query += ", 200 as FuelTankCapacity";

                if (columns.Contains("CurrentFuelLevel"))
                    query += ", CurrentFuelLevel";
                else
                    query += ", 0 as CurrentFuelLevel";

                query += " FROM Buses";

                var cmd = new SqliteCommand(query, conn);

                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    allBuses.Add(new Bus
                    {
                        Id = r.GetInt32(0),
                        Number = r.GetString(1),
                        Model = r.GetString(2),
                        Capacity = r.GetInt32(3),
                        Mileage = r.GetDouble(4),
                        FuelTankCapacity = r.IsDBNull(5) ? 200 : r.GetDouble(5),
                        CurrentFuelLevel = r.IsDBNull(6) ? 0 : r.GetDouble(6)
                    });
                }

                ApplyFilters();
                BusGrid.LoadingRow += BusGrid_LoadingRow;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}\n\nПопробуйте удалить файл Data/autobusy.db и перезапустить приложение.");
            }
        }

        private void BusGrid_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            if (e.Row.Item is Bus bus)
            {
                // Сбрасываем стиль по умолчанию
                e.Row.Background = new SolidColorBrush(Colors.White);
                e.Row.Foreground = new SolidColorBrush(Colors.Black);

                // Оставляем только предупреждения:
                if (bus.CurrentFuelLevel == 0)
                {
                    e.Row.Background = new SolidColorBrush(Colors.LightPink);
                    e.Row.Foreground = new SolidColorBrush(Colors.DarkRed);
                }
                else if (bus.CurrentFuelLevel < bus.FuelTankCapacity * 0.2)
                {
                    e.Row.Background = new SolidColorBrush(Colors.LightYellow);
                }
            }
        }

        private void ApplyFilters()
        {
            try
            {
                IEnumerable<Bus> q = allBuses;

                // текстовый поиск
                string text = FilterText.Text?.Trim().ToLower();
                if (!string.IsNullOrEmpty(text))
                {
                    q = q.Where(b =>
                        b.Number.ToLower().Contains(text) ||
                        b.Model.ToLower().Contains(text));
                }

                // вместимость min/max
                if (int.TryParse(FilterCapacityMin.Text, out int cmin))
                    q = q.Where(b => b.Capacity >= cmin);

                if (int.TryParse(FilterCapacityMax.Text, out int cmax))
                    q = q.Where(b => b.Capacity <= cmax);

                // пробег
                if (double.TryParse(FilterMileageMin.Text, out double mmin))
                    q = q.Where(b => b.Mileage >= mmin);

                if (double.TryParse(FilterMileageMax.Text, out double mmax))
                    q = q.Where(b => b.Mileage <= mmax);

                BusGrid.ItemsSource = q.ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка применения фильтров: {ex.Message}");
            }
        }

        private void FilterChanged(object sender, RoutedEventArgs e)
        {
            ApplyFilters();
        }

        private void AddBus(object sender, RoutedEventArgs e)
        {
            try
            {
                var w = new AddBusWindow();
                if (w.ShowDialog() == true) LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка добавления автобуса: {ex.Message}");
            }
        }

        private void EditBus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (BusGrid.SelectedItem is Bus bus)
                {
                    var w = new AddBusWindow(bus);
                    if (w.ShowDialog() == true) LoadData();
                }
                else MessageBox.Show("Выберите автобус.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка редактирования автобуса: {ex.Message}");
            }
        }

        private void DeleteBus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (BusGrid.SelectedItem is Bus bus)
                {
                    var result = MessageBox.Show($"Удалить автобус {bus.Number}?", "Подтверждение",
                        MessageBoxButton.YesNo, MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        using var conn = new SqliteConnection(connectionString);
                        conn.Open();

                        var cmd = new SqliteCommand("DELETE FROM Buses WHERE Id=@id", conn);
                        cmd.Parameters.AddWithValue("@id", bus.Id);
                        cmd.ExecuteNonQuery();

                        LoadData();
                    }
                }
                else MessageBox.Show("Выберите автобус.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления автобуса: {ex.Message}");
            }
        }

        private void OpenBusHistory(object sender, RoutedEventArgs e)
        {
            try
            {
                if (BusGrid.SelectedItem is not Bus b)
                {
                    MessageBox.Show("Выберите автобус.");
                    return;
                }

                var w = new BusHistoryWindow(b.Id, b.Number);
                w.Owner = Application.Current.MainWindow; // ИЗМЕНЕНО
                w.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка открытия истории: {ex.Message}");
            }
        }

        private void BusGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void DataGrid1_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
    }
}
