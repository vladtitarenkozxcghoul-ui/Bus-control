using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Avtobusy
{
    public partial class MainWindow : Window
    {
        private DispatcherTimer _timer;

        public MainWindow()
        {
            try
            {
                InitializeComponent();
                InitializeTimer();
                UpdateDashboard();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки интерфейса:\n{ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void InitializeTimer()
        {
            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += (s, e) =>
            {
                CurrentDateText.Text = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
            };
            _timer.Start();

            CurrentDateText.Text = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
        }

        private void UpdateDashboard()
        {
            // Можно добавить загрузку статистики здесь
        }

        private void OpenRoutes(object sender, RoutedEventArgs e)
        {
            NavigateToPage(new Views.RoutesView(), "Маршруты", "Управление маршрутами и остановками");
        }

        private void OpenBuses(object sender, RoutedEventArgs e)
        {
            NavigateToPage(new Views.BusesView(), "Автобусы", "Управление автопарком");
        }

        private void OpenDrivers(object sender, RoutedEventArgs e)
        {
            NavigateToPage(new Views.DriversView(), "Водители", "Управление персоналом");
        }

        private void OpenRequests(object sender, RoutedEventArgs e)
        {
            NavigateToPage(new Views.RequestsView(), "Рейсы", "Планирование и учёт рейсов");
        }

        private void OpenMaintenance(object sender, RoutedEventArgs e)
        {
            NavigateToPage(new Views.MaintenanceView(), "Техобслуживание", "Учёт ТО и ремонтов");
        }

        private void OpenFuelManagement_Click(object sender, RoutedEventArgs e)
        {
            NavigateToPage(new Views.FuelView(), "Заправки", "Учёт топлива");
        }

        private void OpenWaybillsManagement_Click(object sender, RoutedEventArgs e)
        {
            NavigateToPage(new Views.WaybillsView(), "Путевые листы", "Документооборот");
        }

        public void NavigateToPage(Page page, string title, string subtitle)
        {
            try
            {
                MainFrame.Navigate(page);
                PageTitle.Text = title;
                PageSubtitle.Text = subtitle;
                DashboardContent.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки модуля:\n{ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GenerateReport(object sender, RoutedEventArgs e)
        {
            try
            {
                // Используем готовый диалог
                var dialog = new Views.ReportSelectionDialog();
                dialog.Owner = this;

                if (dialog.ShowDialog() == true && !string.IsNullOrEmpty(dialog.SelectedReportType))
                {
                    Reports.PdfReportGenerator.GenerateReport(dialog.SelectedReportType);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка генерации отчёта:\n{ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }



        private void OpenUsersManagement_Click(object sender, RoutedEventArgs e)
        {
            // Проверка прав (дополнительная безопасность)
            if (!Services.AuthService.IsAdmin)
            {
                MessageBox.Show("Недостаточно прав для доступа к управлению пользователями.",
                               "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            NavigateToPage(new Views.UsersManagementView(), "Управление пользователями", "Назначение ролей и управление учетными записями");
        }
        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Вы действительно хотите выйти?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                // Просто закрываем главное окно
                // App.xaml.cs будет автоматически показывать окно авторизации
                Close();
            }
        }

        

        protected override void OnClosed(EventArgs e)
        {
            _timer?.Stop();
            base.OnClosed(e);
        }
        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // Обновляем информацию о пользователе
                UpdateUserInfo();

                // Обновляем статистику на дашборде
                UpdateDashboardStatistics();

                // Настраиваем навигацию по роли
                SetupNavigationByRole();

                // Настраиваем видимость кнопки пользователей для администратора
                if (Services.AuthService.IsAdmin)
                {
                    UsersButton.Visibility = Visibility.Visible;
                }
                else
                {
                    UsersButton.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке данных окна: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                // НЕ ЗАКРЫВАЕМ ОКНО ЗДЕСЬ!
            }
        }

        private void UpdateUserInfo()
        {
            try
            {
                if (Services.AuthService.IsLoggedIn && Services.AuthService.CurrentUser != null)
                {
                    var user = Services.AuthService.CurrentUser;

                    // Обновляем информацию в шапке
                    if (UserNameText != null)
                    {
                        UserNameText.Text = user.FullName;
                    }

                    if (UserRoleText != null)
                    {
                        UserRoleText.Text = GetRoleDisplayName(user.Role);
                    }

                    // Обновить иконку в зависимости от роли
                    UpdateUserIconByRole(user.Role);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка при обновлении информации о пользователе: {ex.Message}");
            }
        }


        private string GetRoleDisplayName(string role)
        {
            return role switch
            {
                "Admin" => "Администратор",
                "Dispatcher" => "Диспетчер",
                "Driver" => "Водитель",
                "Mechanic" => "Механик",
                "Guest" => "Гость",
                "Pending" => "Ожидает подтверждения",
                _ => role
            };
        }


        private void UpdateUserIconByRole(string role)
        {
            if (UserIconBorder != null)
            {
                // Меняем цвет иконки в зависимости от роли
                var brush = role switch
                {
                    "Admin" => System.Windows.Media.Brushes.Red,
                    "Dispatcher" => System.Windows.Media.Brushes.Blue,
                    "Driver" => System.Windows.Media.Brushes.Green,
                    "Mechanic" => System.Windows.Media.Brushes.Orange,
                    "Guest" => System.Windows.Media.Brushes.Gray,
                    _ => System.Windows.Media.Brushes.Gray
                };
                UserIconBorder.Background = brush;
            }
        }


        private void UpdateDashboardStatistics()
        {
            try
            {
                // Здесь можно добавить логику для обновления статистики на главной странице
                // Например, загрузить актуальные данные из базы данных

                // Пример:
                // var busCount = GetBusCountFromDatabase();
                // var driverCount = GetDriverCountFromDatabase();
                // var routeCount = GetRouteCountFromDatabase();
                // var todayTripsCount = GetTodayTripsCountFromDatabase();

                // Затем обновить соответствующие TextBlock элементы
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка при обновлении статистики: {ex.Message}");
            }
        }

        private void SetupNavigationByRole()
        {
            var user = Services.AuthService.CurrentUser;
            if (user == null) return;

            // Получаем все кнопки модулей
            var moduleButtons = GetModuleButtons();

            // Настройка доступных модулей в зависимости от роли
            switch (user.Role)
            {
                case "Admin":
                    // Админ видит все модули
                    foreach (var button in moduleButtons.Values)
                    {
                        button.Visibility = Visibility.Visible;
                        button.IsEnabled = true;
                        button.ToolTip = null; // Сбрасываем подсказки
                    }
                    UsersButton.Visibility = Visibility.Visible;
                    UsersButton.IsEnabled = true;
                    break;

                case "Guest":
                    // Гость - только просмотр
                    SetVisibilityForGuest();
                    break;

                case "Driver":
                    // Водитель
                    SetVisibilityForDriver();
                    break;

                case "Mechanic":
                    // Механик
                    SetVisibilityForMechanic();
                    break;

                case "Dispatcher":
                    // Диспетчер
                    SetVisibilityForDispatcher();
                    break;

                case "Pending":
                    // Ожидающий подтверждения - ничего не видит
                    foreach (var button in moduleButtons.Values)
                    {
                        button.Visibility = Visibility.Collapsed;
                    }
                    UsersButton.Visibility = Visibility.Collapsed;
                    break;
            }
        }


        private void SetVisibilityForDispatcher()
        {
            var buttons = GetModuleButtons();

            // Диспетчер видит: Маршруты, Рейсы, Автобусы, Водители
            buttons["Маршруты"].Visibility = Visibility.Visible;
            buttons["Рейсы"].Visibility = Visibility.Visible;
            buttons["Автобусы"].Visibility = Visibility.Visible;
            buttons["Водители"].Visibility = Visibility.Visible;
            buttons["Заправки"].Visibility = Visibility.Visible;
            buttons["Путевые листы"].Visibility = Visibility.Visible;

            // Скрываем остальные
            buttons["Техобслуживание"].Visibility = Visibility.Collapsed;
            UsersButton.Visibility = Visibility.Collapsed;
        }

        private void SetVisibilityForGuest()
        {
            var buttons = GetModuleButtons();

            // Гость может просматривать основные модули
            buttons["Автобусы"].Visibility = Visibility.Visible;
            buttons["Водители"].Visibility = Visibility.Visible;
            buttons["Маршруты"].Visibility = Visibility.Visible;
            buttons["Рейсы"].Visibility = Visibility.Visible;

            // Но не может редактировать
            BusButton.ToolTip = "Просмотр автобусов (режим гостя)";
            DriversButton.ToolTip = "Просмотр водителей (режим гостя)";
            RoutesButton.ToolTip = "Просмотр маршрутов (режим гостя)";
            RequestsButton.ToolTip = "Просмотр рейсов (режим гостя)";

            // Скрываем кнопки управления
            UsersButton.Visibility = Visibility.Collapsed;
            MaintenanceButton.Visibility = Visibility.Collapsed;
            FuelButton.Visibility = Visibility.Collapsed;
            WaybillsButton.Visibility = Visibility.Collapsed;

            // Отключаем функциональность для гостя
            BusButton.IsEnabled = true;
            DriversButton.IsEnabled = true;
            RoutesButton.IsEnabled = true;
            RequestsButton.IsEnabled = true;
        }


        private void SetVisibilityForDriver()
        {
            var buttons = GetModuleButtons();

            // Водитель видит только нужные ему модули
            buttons["Путевые листы"].Visibility = Visibility.Visible;
            buttons["Рейсы"].Visibility = Visibility.Visible;

            // Скрываем все остальные
            foreach (var key in buttons.Keys)
            {
                if (key != "Путевые листы" && key != "Рейсы")
                {
                    buttons[key].Visibility = Visibility.Collapsed;
                }
            }
            UsersButton.Visibility = Visibility.Collapsed;
        }


        private void SetVisibilityForMechanic()
        {
            var buttons = GetModuleButtons();

            // Механик видит модули ТО и автобусы
            buttons["Автобусы"].Visibility = Visibility.Visible;
            buttons["Техобслуживание"].Visibility = Visibility.Visible;

            // Скрываем все остальные
            foreach (var key in buttons.Keys)
            {
                if (key != "Автобусы" && key != "Техобслуживание")
                {
                    buttons[key].Visibility = Visibility.Collapsed;
                }
            }
            UsersButton.Visibility = Visibility.Collapsed;
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            // Если выход через кнопку "Выйти", не спрашиваем подтверждение
            // Если пользователь хочет закрыть окно через крестик, спрашиваем
            var result = MessageBox.Show("Закрыть приложение?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.No)
            {
                e.Cancel = true;
            }
            else
            {
                // При закрытии окна тоже выходим из системы
                Services.AuthService.Logout();
            }

            base.OnClosing(e);
        }
        private Dictionary<string, Button> GetModuleButtons()
        {
            return new Dictionary<string, Button>
    {
        { "Автобусы", BusButton },
        { "Водители", DriversButton },
        { "Маршруты", RoutesButton },
        { "Рейсы", RequestsButton },
        { "Техобслуживание", MaintenanceButton },
        { "Заправки", FuelButton },
        { "Путевые листы", WaybillsButton }
    };
        }


    }
}