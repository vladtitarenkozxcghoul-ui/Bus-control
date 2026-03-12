using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Avtobusy.Models;

namespace Avtobusy.Views
{
    public partial class AddFuelRefillWindow : Window
    {
        private const string connectionString = "Data Source=Data/autobusy.db";
        private FuelRefill? editingRefill;

        public AddFuelRefillWindow(FuelRefill? refill = null)
        {
            InitializeComponent();
            editingRefill = refill;
            LoadBuses();
            InitializeFields();
        }

        private void LoadBuses()
        {
            try
            {
                var buses = new List<Bus>();
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                // ПРОВЕРКА СУЩЕСТВОВАНИЯ ФАЙЛА БАЗЫ ДАННЫХ
                if (!System.IO.File.Exists("Data/autobusy.db"))
                {
                    MessageBox.Show("База данных не найдена. Запустите миграции через главное меню.", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                using var cmd = new SqliteCommand(
                    "SELECT Id, Number, Model, FuelTankCapacity, CurrentFuelLevel FROM Buses ORDER BY Number",
                    conn);

                using var reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    var bus = new Bus
                    {
                        Id = reader.GetInt32(0),
                        Number = reader.IsDBNull(1) ? "" : reader.GetString(1),
                        Model = reader.IsDBNull(2) ? "" : reader.GetString(2),
                        FuelTankCapacity = reader.IsDBNull(3) ? 200 : reader.GetDouble(3),
                        CurrentFuelLevel = reader.IsDBNull(4) ? 0 : reader.GetDouble(4)
                    };

                    buses.Add(bus);
                }

                BusCombo.ItemsSource = buses;
                BusCombo.DisplayMemberPath = "DisplayInfo";
                BusCombo.SelectedValuePath = "Id";

                if (buses.Count > 0)
                {
                    BusCombo.SelectedIndex = 0;
                }
                else
                {
                    MessageBox.Show("В базе данных нет автобусов. Добавьте автобусы через меню 'Автобусы'.", "Информация",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 1)
            {
                MessageBox.Show("Таблица 'Buses' не найдена. Запустите миграции через главное меню.", "Ошибка базы данных",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки автобусов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void InitializeFields()
        {
            RefillDatePicker.SelectedDate = DateTime.Now;

            if (editingRefill != null)
            {
                BusCombo.SelectedValue = editingRefill.BusId;
                if (DateTime.TryParse(editingRefill.RefillDate, out var date))
                    RefillDatePicker.SelectedDate = date;

                OdometerBox.Text = editingRefill.OdometerReading.ToString();
                LitersBox.Text = editingRefill.Liters.ToString();
                PriceBox.Text = editingRefill.PricePerLiter.ToString();
                LocationBox.Text = editingRefill.Location;
                RefueledByBox.Text = editingRefill.RefueledBy;
                NotesBox.Text = editingRefill.Notes;
            }
        }

        private void BusCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (BusCombo.SelectedItem is Bus selectedBus)
            {
                try
                {
                    // Показываем информацию о текущем уровне топлива
                    CurrentFuelLevelText.Text = $"Текущий уровень: {selectedBus.CurrentFuelLevel} л / {selectedBus.FuelTankCapacity} л";

                    // Рассчитываем, сколько можно долить
                    double availableCapacity = selectedBus.FuelTankCapacity - selectedBus.CurrentFuelLevel;
                    AvailableCapacityText.Text = $"Можно долить: {availableCapacity} л";

                    // Подсказка для пользователя
                    if (availableCapacity <= 0)
                    {
                        AvailableCapacityText.Foreground = System.Windows.Media.Brushes.Red;
                        AvailableCapacityText.Text += " (бак полный)";
                    }
                    else if (availableCapacity < 10)
                    {
                        AvailableCapacityText.Foreground = System.Windows.Media.Brushes.Orange;
                    }
                    else
                    {
                        AvailableCapacityText.Foreground = System.Windows.Media.Brushes.Green;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка: {ex.Message}");
                }
            }
        }

        // МЕТОД ДЛЯ ОБНОВЛЕНИЯ ПРОБЕГА
        private void RefreshOdometer_Click(object sender, RoutedEventArgs e)
        {
            if (BusCombo.SelectedItem is Bus selectedBus)
            {
                // Получаем текущий пробег автобуса из базы
                double currentMileage = GetCurrentMileageFromDatabase(selectedBus.Id);
                OdometerBox.Text = currentMileage.ToString();

                MessageBox.Show($"Пробег обновлен: {currentMileage} км", "Обновлено",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Сначала выберите автобус", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private double GetCurrentMileageFromDatabase(int busId)
        {
            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            using var cmd = new SqliteCommand(
                "SELECT Mileage FROM Buses WHERE Id = @busId", conn);

            cmd.Parameters.AddWithValue("@busId", busId);
            var result = cmd.ExecuteScalar();

            return result != null && result != DBNull.Value ? Convert.ToDouble(result) : 0;
        }

        private void CalculateTotalCost(object sender, TextChangedEventArgs e)
        {
            if (double.TryParse(LitersBox.Text, out double liters) &&
                double.TryParse(PriceBox.Text, out double price))
            {
                var total = liters * price;
                TotalCostText.Text = $"{total:N2} руб";

                // Проверяем, не превышает ли заправка объем бака
                if (BusCombo.SelectedItem is Bus selectedBus)
                {
                    double newFuelLevel = selectedBus.CurrentFuelLevel + liters;
                    if (newFuelLevel > selectedBus.FuelTankCapacity)
                    {
                        TotalCostText.Foreground = System.Windows.Media.Brushes.Red;
                        TotalCostText.Text += " (ПЕРЕЛИВ!)";
                    }
                    else
                    {
                        TotalCostText.Foreground = System.Windows.Media.Brushes.Green;
                    }
                }
            }
            else
            {
                TotalCostText.Text = "0.00 руб";
                TotalCostText.Foreground = System.Windows.Media.Brushes.Black;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (BusCombo.SelectedValue == null)
            {
                MessageBox.Show("Выберите автобус.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!RefillDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show("Выберите дату заправки.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!double.TryParse(OdometerBox.Text, out double odometer) || odometer <= 0)
            {
                MessageBox.Show("Введите корректные показания одометра.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!double.TryParse(LitersBox.Text, out double liters) || liters <= 0)
            {
                MessageBox.Show("Введите корректное количество литров.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!double.TryParse(PriceBox.Text, out double price) || price <= 0)
            {
                MessageBox.Show("Введите корректную цену за литр.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Проверка на перелив
            if (BusCombo.SelectedItem is Bus selectedBus)
            {
                double newFuelLevel = selectedBus.CurrentFuelLevel + liters;
                if (newFuelLevel > selectedBus.FuelTankCapacity)
                {
                    if (MessageBox.Show($"Заправка {liters} л приведет к переливу! Максимально можно долить {selectedBus.FuelTankCapacity - selectedBus.CurrentFuelLevel:F1} л. Продолжить?",
                        "Предупреждение о переливе", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                    {
                        return;
                    }
                }
            }

            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                int busId = (int)BusCombo.SelectedValue;
                var refillDate = RefillDatePicker.SelectedDate.Value.ToString("yyyy-MM-dd");

                // Получаем текущий уровень топлива автобуса
                double currentFuelLevel = Bus.GetCurrentFuelLevelFromDatabase(busId);
                double newFuelLevel = currentFuelLevel + liters;

                if (editingRefill == null)
                {
                    // Добавление новой заправки
                    using var cmd = new SqliteCommand(
                        @"INSERT INTO FuelRefills (BusId, RefillDate, Liters, PricePerLiter, TotalCost, 
                          RefueledBy, Location, OdometerReading, Notes, CreatedAt)
                          VALUES (@busId, @date, @liters, @price, @total, @refueledBy, @location, @odometer, @notes, @createdAt)", conn);

                    cmd.Parameters.AddWithValue("@busId", busId);
                    cmd.Parameters.AddWithValue("@date", refillDate);
                    cmd.Parameters.AddWithValue("@liters", liters);
                    cmd.Parameters.AddWithValue("@price", price);
                    cmd.Parameters.AddWithValue("@total", liters * price);
                    cmd.Parameters.AddWithValue("@refueledBy", RefueledByBox.Text.Trim());
                    cmd.Parameters.AddWithValue("@location", LocationBox.Text.Trim());
                    cmd.Parameters.AddWithValue("@odometer", odometer);
                    cmd.Parameters.AddWithValue("@notes", NotesBox.Text.Trim());
                    cmd.Parameters.AddWithValue("@createdAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

                    cmd.ExecuteNonQuery();

                    // ОБНОВЛЯЕМ УРОВЕНЬ ТОПЛИВА АВТОБУСА
                    Bus.UpdateBusFuelLevel(busId, newFuelLevel);

                    // ОБНОВЛЯЕМ ПРОБЕГ АВТОБУСА (если новый пробег больше текущего)
                    UpdateBusMileageIfNeeded(busId, odometer);
                }
                else
                {
                    // Редактирование существующей заправки
                    // Сначала получаем старые данные заправки для расчета разницы в топливе
                    double oldLiters = editingRefill.Liters;
                    double fuelLevelDifference = liters - oldLiters;

                    using var cmd = new SqliteCommand(
                        @"UPDATE FuelRefills SET BusId=@busId, RefillDate=@date, Liters=@liters, 
                          PricePerLiter=@price, TotalCost=@total, RefueledBy=@refueledBy, 
                          Location=@location, OdometerReading=@odometer, Notes=@notes 
                          WHERE Id=@id", conn);

                    cmd.Parameters.AddWithValue("@busId", busId);
                    cmd.Parameters.AddWithValue("@date", refillDate);
                    cmd.Parameters.AddWithValue("@liters", liters);
                    cmd.Parameters.AddWithValue("@price", price);
                    cmd.Parameters.AddWithValue("@total", liters * price);
                    cmd.Parameters.AddWithValue("@refueledBy", RefueledByBox.Text.Trim());
                    cmd.Parameters.AddWithValue("@location", LocationBox.Text.Trim());
                    cmd.Parameters.AddWithValue("@odometer", odometer);
                    cmd.Parameters.AddWithValue("@notes", NotesBox.Text.Trim());
                    cmd.Parameters.AddWithValue("@id", editingRefill.Id);

                    cmd.ExecuteNonQuery();

                    // Обновляем уровень топлива автобуса с учетом разницы
                    double updatedFuelLevel = currentFuelLevel + fuelLevelDifference;
                    Bus.UpdateBusFuelLevel(busId, updatedFuelLevel);

                    // Обновляем пробег автобуса
                    UpdateBusMileageIfNeeded(busId, odometer);
                }

                MessageBox.Show("Заправка сохранена! Уровень топлива обновлен.", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateBusMileageIfNeeded(int busId, double newOdometer)
        {
            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            // Обновляем пробег только если новый показатель больше текущего
            using var cmd = new SqliteCommand(
                "UPDATE Buses SET Mileage = @odometer WHERE Id = @busId AND (@odometer > Mileage OR Mileage IS NULL)",
                conn);

            cmd.Parameters.AddWithValue("@odometer", newOdometer);
            cmd.Parameters.AddWithValue("@busId", busId);
            cmd.ExecuteNonQuery();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        // Автоматическая подстановка цены при вводе литров (опционально)
        private void LitersBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            // Можно добавить логику для автоматического расчета примерной стоимости
            // на основе средней цены топлива
        }
    }
}