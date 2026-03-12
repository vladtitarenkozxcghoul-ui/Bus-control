using Microsoft.Data.Sqlite;
using System;
using System.Windows;
using System.Windows.Controls;
using Avtobusy.Models;

namespace Avtobusy.Views
{
    public partial class EditWaybillWindow : Window
    {
        private const string connectionString = "Data Source=Data/autobusy.db";
        private readonly Waybill _waybill;
        private Bus _bus;

        public EditWaybillWindow(Waybill waybill)
        {
            InitializeComponent();
            _waybill = waybill;
            LoadBusData();
            InitializeFields();
            UpdatePreview();
        }

        private void LoadBusData()
        {
            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                // Проверяем, существует ли столбец CurrentOdometer
                bool columnExists = false;
                using (var checkCmd = new SqliteCommand(
                    "SELECT COUNT(*) FROM pragma_table_info('Buses') WHERE name='CurrentOdometer'", conn))
                {
                    columnExists = Convert.ToInt64(checkCmd.ExecuteScalar()) > 0;
                }

                string sql = columnExists
                    ? "SELECT Id, Number, Model, CurrentOdometer FROM Buses WHERE Id = @id"
                    : "SELECT Id, Number, Model, 0 FROM Buses WHERE Id = @id";

                using var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", _waybill.BusId);

                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    _bus = new Bus
                    {
                        Id = reader.GetInt32(0),
                        Number = reader.IsDBNull(1) ? "" : reader.GetString(1),
                        Model = reader.IsDBNull(2) ? "" : reader.GetString(2),
                        CurrentOdometer = reader.IsDBNull(3) ? 0 : reader.GetDouble(3)
                    };
                }
                else
                {
                    _bus = new Bus();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных автобуса: {ex.Message}",
                               "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                _bus = new Bus();
            }
        }

        private void InitializeFields()
        {
            try
            {
                // Загружаем полные данные путевого листа
                var fullWaybill = LoadFullWaybill(_waybill.Id);
                if (fullWaybill != null)
                {
                    _waybill.Bus = fullWaybill.Bus;
                    _waybill.Driver = fullWaybill.Driver;
                    _waybill.DisplayRouteInfo = fullWaybill.DisplayRouteInfo;
                    _waybill.RouteStopsInfo = fullWaybill.RouteStopsInfo;
                    _waybill.TariffInfo = fullWaybill.TariffInfo;
                }

                // Заполняем информацию о путевом листе
                WaybillInfoText.Text = $"Путевой лист № {_waybill.WaybillNumber}";
                RouteInfoText.Text = $"Маршрут: {_waybill.DisplayRouteInfo}";

                // Формируем информацию об автобусе и водителе
                string busDriverInfo = "";
                if (_waybill.Bus != null && !string.IsNullOrEmpty(_waybill.Bus.Number))
                {
                    busDriverInfo = $"Автобус: {_waybill.Bus.Number}";
                    if (!string.IsNullOrEmpty(_waybill.Bus.Model))
                    {
                        busDriverInfo += $" ({_waybill.Bus.Model})";
                    }
                }
                else
                {
                    busDriverInfo = "Автобус: не указан";
                }

                busDriverInfo += " | ";

                if (_waybill.Driver != null && !string.IsNullOrEmpty(_waybill.Driver.Name))
                {
                    busDriverInfo += $"Водитель: {_waybill.Driver.Name}";
                    if (!string.IsNullOrEmpty(_waybill.Driver.LicenseNumber))
                    {
                        busDriverInfo += $" (В/У: {_waybill.Driver.LicenseNumber})";
                    }
                }
                else
                {
                    busDriverInfo += "Водитель: не указан";
                }

                BusDriverInfoText.Text = busDriverInfo;

                // Заполняем поля данными
                WaybillNumberBox.Text = _waybill.WaybillNumber;

                if (DateTime.TryParse(_waybill.IssueDate, out var issueDate))
                    IssueDatePicker.SelectedDate = issueDate;
                else
                    IssueDatePicker.SelectedDate = DateTime.Now;

                // Устанавливаем статус
                bool statusFound = false;
                foreach (ComboBoxItem item in StatusComboBox.Items)
                {
                    if (item.Content.ToString() == _waybill.Status)
                    {
                        StatusComboBox.SelectedItem = item;
                        statusFound = true;
                        break;
                    }
                }
                if (!statusFound)
                    StatusComboBox.SelectedIndex = 0;

                StartOdometerBox.Text = _waybill.StartOdometer.ToString("N0");
                EndOdometerBox.Text = _waybill.EndOdometer.ToString("N0");
                FuelConsumedBox.Text = _waybill.FuelConsumed.ToString();
                PassengersCountBox.Text = _waybill.PassengersCount.ToString();
                DispatcherSignatureBox.Text = _waybill.DispatcherSignature;
                DriverSignatureBox.Text = _waybill.DriverSignature;

                CalculateDistance(null, null);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при инициализации формы: {ex.Message}",
                               "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private Waybill LoadFullWaybill(int waybillId)
        {
            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                string sql = @"
                    SELECT 
                        W.Id, W.WaybillNumber, W.RouteRequestId, W.IssueDate, 
                        W.DriverId, W.BusId, W.StartOdometer, W.EndOdometer, 
                        W.FuelConsumed, W.PassengersCount, W.Status, 
                        W.DispatcherSignature, W.DriverSignature, W.CreatedAt,
                        
                        -- Водитель
                        D.Name as DriverName, D.LicenseNumber,
                        
                        -- Автобус
                        B.Number as BusNumber, B.Model as BusModel,
                        
                        -- Рейс и маршрут
                        RR.StartPoint, RR.EndPoint, RR.RouteId,
                        
                        -- Маршрут
                        RT.Name as RouteName, RT.StartPoint as RouteStart, RT.EndPoint as RouteEnd,
                        RT.TariffId,
                        
                        -- Тариф
                        T.Name as TariffName, T.PricePerKm as TariffPrice
                        
                    FROM Waybills W
                    LEFT JOIN Drivers D ON W.DriverId = D.Id
                    LEFT JOIN Buses B ON W.BusId = B.Id
                    LEFT JOIN RouteRequests RR ON W.RouteRequestId = RR.Id
                    LEFT JOIN Routes RT ON RR.RouteId = RT.Id
                    LEFT JOIN Tariffs T ON RT.TariffId = T.Id
                    WHERE W.Id = @id";

                using var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", waybillId);

                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    var waybill = new Waybill
                    {
                        Id = reader.GetInt32(0),
                        WaybillNumber = reader.IsDBNull(1) ? "" : reader.GetString(1),
                        RouteRequestId = reader.GetInt32(2),
                        IssueDate = reader.IsDBNull(3) ? "" : reader.GetString(3),
                        DriverId = reader.GetInt32(4),
                        BusId = reader.GetInt32(5),
                        StartOdometer = reader.IsDBNull(6) ? 0 : reader.GetDouble(6),
                        EndOdometer = reader.IsDBNull(7) ? 0 : reader.GetDouble(7),
                        FuelConsumed = reader.IsDBNull(8) ? 0 : reader.GetDouble(8),
                        PassengersCount = reader.GetInt32(9),
                        Status = reader.IsDBNull(10) ? "" : reader.GetString(10),
                        DispatcherSignature = reader.IsDBNull(11) ? "" : reader.GetString(11),
                        DriverSignature = reader.IsDBNull(12) ? "" : reader.GetString(12),
                        CreatedAt = reader.IsDBNull(13) ? "" : reader.GetString(13)
                    };

                    // Водитель
                    waybill.Driver = new Driver
                    {
                        Id = waybill.DriverId,
                        Name = reader.IsDBNull(14) ? "" : reader.GetString(14),
                        LicenseNumber = reader.IsDBNull(15) ? "" : reader.GetString(15)
                    };

                    // Автобус
                    waybill.Bus = new Bus
                    {
                        Id = waybill.BusId,
                        Number = reader.IsDBNull(16) ? "" : reader.GetString(16),
                        Model = reader.IsDBNull(17) ? "" : reader.GetString(17)
                    };

                    // Информация о рейсе
                    string routeDisplay;
                    int? routeId = reader.IsDBNull(18) ? (int?)null : reader.GetInt32(18);

                    if (routeId.HasValue)
                    {
                        string routeName = reader.IsDBNull(19) ? "" : reader.GetString(19);
                        string routeStart = reader.IsDBNull(20) ? "" : reader.GetString(20);
                        string routeEnd = reader.IsDBNull(21) ? "" : reader.GetString(21);

                        if (!string.IsNullOrWhiteSpace(routeName))
                        {
                            routeDisplay = $"{routeName} ({routeStart} → {routeEnd})";
                        }
                        else
                        {
                            routeDisplay = $"{routeStart} → {routeEnd}";
                        }

                        // Загружаем остановки маршрута
                        waybill.RouteStopsInfo = LoadRouteStopsInfo(routeId.Value);

                        // Загружаем тариф
                        if (!reader.IsDBNull(22)) // TariffId
                        {
                            string tariffName = reader.IsDBNull(23) ? "" : reader.GetString(23);
                            double tariffPrice = reader.IsDBNull(24) ? 0 : reader.GetDouble(24);
                            waybill.TariffInfo = $"{tariffName} - {tariffPrice:N0} руб/км";
                        }
                        else
                        {
                            waybill.TariffInfo = "Тариф не указан";
                        }
                    }
                    else
                    {
                        // Если нет маршрута, используем данные из RouteRequest
                        string startPoint = reader.IsDBNull(18) ? "" : reader.GetString(18);
                        string endPoint = reader.IsDBNull(19) ? "" : reader.GetString(19);
                        routeDisplay = $"{startPoint} → {endPoint}";
                        waybill.RouteStopsInfo = $"{startPoint} → {endPoint}";
                        waybill.TariffInfo = "Тариф не указан";
                    }

                    waybill.DisplayRouteInfo = routeDisplay;

                    return waybill;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных путевого листа: {ex.Message}",
                               "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return null;
        }

        private string LoadRouteStopsInfo(int routeId)
        {
            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                string sql = @"
                    SELECT Name 
                    FROM RouteStops 
                    WHERE RouteId = @routeId 
                    ORDER BY Ordinal";

                using var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@routeId", routeId);

                using var reader = cmd.ExecuteReader();

                var stops = new System.Collections.Generic.List<string>();
                while (reader.Read())
                {
                    var name = reader.IsDBNull(0) ? "" : reader.GetString(0);
                    if (!string.IsNullOrEmpty(name))
                        stops.Add(name);
                }

                return stops.Count > 0 ? string.Join(" → ", stops) : "Остановки не указаны";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки остановок: {ex.Message}");
                return "Остановки не указаны";
            }
        }

        private void CalculateDistance(object sender, TextChangedEventArgs e)
        {
            try
            {
                if (double.TryParse(StartOdometerBox.Text.Replace(" ", ""), out double start) &&
                    double.TryParse(EndOdometerBox.Text.Replace(" ", ""), out double end) &&
                    end >= start)
                {
                    var distance = end - start;
                    TotalDistanceText.Text = $"{distance:N1} км";
                }
                else
                {
                    TotalDistanceText.Text = "0 км";
                }
            }
            catch
            {
                TotalDistanceText.Text = "0 км";
            }
            UpdatePreview();
        }

        private void UpdatePreview()
        {
            try
            {
                var status = (StatusComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Создан";
                var issueDate = IssueDatePicker.SelectedDate?.ToString("dd.MM.yyyy") ?? DateTime.Now.ToString("dd.MM.yyyy");

                // Формируем информацию об автобусе
                string busInfo = _waybill.Bus != null ? $"{_waybill.Bus.Number}" : "";
                if (_waybill.Bus != null && !string.IsNullOrEmpty(_waybill.Bus.Model))
                {
                    busInfo += $" ({_waybill.Bus.Model})";
                }

                // Формируем информацию о водителе
                string driverInfo = _waybill.Driver != null ? _waybill.Driver.Name : "";
                if (_waybill.Driver != null && !string.IsNullOrEmpty(_waybill.Driver.LicenseNumber))
                {
                    driverInfo += $" (В/У: {_waybill.Driver.LicenseNumber})";
                }

                var preview = $@"ПУТЕВОЙ ЛИСТ № {WaybillNumberBox.Text}

Дата выдачи: {issueDate}
Статус: {status}
Маршрут: {_waybill.DisplayRouteInfo}
Автобус: {busInfo}
Водитель: {driverInfo}

Показания одометра:
- При выезде: {StartOdometerBox.Text} км
- При возврате: {EndOdometerBox.Text} км
- Пройдено: {TotalDistanceText.Text}

Топливо израсходовано: {FuelConsumedBox.Text} л
Пассажиров перевезено: {PassengersCountBox.Text}

Подпись диспетчера: _________________ ({DispatcherSignatureBox.Text})
Подпись водителя: _________________ ({DriverSignatureBox.Text})

Дополнительные отметки:
{AdditionalNotesBox.Text}";

                PreviewText.Text = preview;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка обновления предпросмотра: {ex.Message}");
            }
        }

        private bool IsWaybillNumberUnique(string waybillNumber)
        {
            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                using var cmd = new SqliteCommand(
                    "SELECT COUNT(*) FROM Waybills WHERE WaybillNumber = @number AND Id != @id", conn);
                cmd.Parameters.AddWithValue("@number", waybillNumber);
                cmd.Parameters.AddWithValue("@id", _waybill.Id);

                int count = Convert.ToInt32(cmd.ExecuteScalar());
                return count == 0;
            }
            catch
            {
                return false;
            }
        }

        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(WaybillNumberBox.Text))
            {
                MessageBox.Show("Введите номер путевого листа.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                WaybillNumberBox.Focus();
                return false;
            }

            // Проверка на уникальность номера (исключая текущий)
            if (WaybillNumberBox.Text.Trim() != _waybill.WaybillNumber)
            {
                if (!IsWaybillNumberUnique(WaybillNumberBox.Text.Trim()))
                {
                    MessageBox.Show("Путевой лист с таким номером уже существует. Пожалуйста, измените номер.",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    WaybillNumberBox.Focus();
                    WaybillNumberBox.SelectAll();
                    return false;
                }
            }

            if (!double.TryParse(StartOdometerBox.Text.Replace(" ", ""), out double start) || start < 0)
            {
                MessageBox.Show("Введите корректные показания одометра при выезде.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                StartOdometerBox.Focus();
                StartOdometerBox.SelectAll();
                return false;
            }

            if (!double.TryParse(EndOdometerBox.Text.Replace(" ", ""), out double end) || end < start)
            {
                MessageBox.Show("Показания одометра при возврате должны быть больше или равны показаниям при выезде.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                EndOdometerBox.Focus();
                EndOdometerBox.SelectAll();
                return false;
            }

            if (!string.IsNullOrEmpty(FuelConsumedBox.Text))
            {
                if (!double.TryParse(FuelConsumedBox.Text.Replace(" ", ""), out double fuel) || fuel < 0)
                {
                    MessageBox.Show("Введите корректное количество израсходованного топлива.", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    FuelConsumedBox.Focus();
                    FuelConsumedBox.SelectAll();
                    return false;
                }
            }
            else
            {
                FuelConsumedBox.Text = "0";
            }

            if (!int.TryParse(PassengersCountBox.Text.Replace(" ", ""), out int passengers) || passengers < 0)
            {
                MessageBox.Show("Введите корректное количество пассажиров.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                PassengersCountBox.Focus();
                PassengersCountBox.SelectAll();
                return false;
            }

            if (!IssueDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show("Выберите дату выдачи путевого листа.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                IssueDatePicker.Focus();
                return false;
            }

            return true;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInput()) return;

            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                using var cmd = new SqliteCommand(
                    @"UPDATE Waybills SET 
                        WaybillNumber = @number,
                        IssueDate = @issueDate,
                        StartOdometer = @startOdo,
                        EndOdometer = @endOdo,
                        FuelConsumed = @fuel,
                        PassengersCount = @passengers,
                        Status = @status,
                        DispatcherSignature = @dispSig,
                        DriverSignature = @driverSig
                      WHERE Id = @id", conn);

                double startOdo = double.Parse(StartOdometerBox.Text.Replace(" ", ""));
                double endOdo = double.Parse(EndOdometerBox.Text.Replace(" ", ""));
                double fuel = string.IsNullOrEmpty(FuelConsumedBox.Text) ? 0 : double.Parse(FuelConsumedBox.Text.Replace(" ", ""));
                int passengers = int.Parse(PassengersCountBox.Text.Replace(" ", ""));

                cmd.Parameters.AddWithValue("@number", WaybillNumberBox.Text.Trim());
                cmd.Parameters.AddWithValue("@issueDate", IssueDatePicker.SelectedDate.Value.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("@startOdo", startOdo);
                cmd.Parameters.AddWithValue("@endOdo", endOdo);
                cmd.Parameters.AddWithValue("@fuel", fuel);
                cmd.Parameters.AddWithValue("@passengers", passengers);
                cmd.Parameters.AddWithValue("@status", (StatusComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Создан");
                cmd.Parameters.AddWithValue("@dispSig", DispatcherSignatureBox.Text.Trim());
                cmd.Parameters.AddWithValue("@driverSig", DriverSignatureBox.Text.Trim());
                cmd.Parameters.AddWithValue("@id", _waybill.Id);

                cmd.ExecuteNonQuery();

                MessageBox.Show("Путевой лист успешно обновлен!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateBusOdometer_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInput()) return;

            if (!double.TryParse(EndOdometerBox.Text.Replace(" ", ""), out double endOdometer))
            {
                MessageBox.Show("Введите корректные показания одометра при возврате.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                EndOdometerBox.Focus();
                EndOdometerBox.SelectAll();
                return;
            }

            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                // Проверяем, существует ли столбец
                bool columnExists = false;
                using (var checkCmd = new SqliteCommand(
                    "SELECT COUNT(*) FROM pragma_table_info('Buses') WHERE name='CurrentOdometer'", conn))
                {
                    columnExists = Convert.ToInt64(checkCmd.ExecuteScalar()) > 0;
                }

                if (!columnExists)
                {
                    // Добавляем столбец
                    using var addCmd = new SqliteCommand(
                        "ALTER TABLE Buses ADD COLUMN CurrentOdometer REAL DEFAULT 0", conn);
                    addCmd.ExecuteNonQuery();
                }

                using var cmd = new SqliteCommand(
                    "UPDATE Buses SET CurrentOdometer = @odometer WHERE Id = @busId", conn);
                cmd.Parameters.AddWithValue("@odometer", endOdometer);
                cmd.Parameters.AddWithValue("@busId", _waybill.BusId);

                int rowsAffected = cmd.ExecuteNonQuery();

                if (rowsAffected > 0)
                {
                    _bus.CurrentOdometer = endOdometer;
                    MessageBox.Show($"Пробег автобуса {_bus.Number} обновлен до {endOdometer:N0} км", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("Не удалось обновить пробег автобуса", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при обновлении пробега: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e) => UpdatePreview();
        private void DatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e) => UpdatePreview();
        private void StatusComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdatePreview();
    }
}