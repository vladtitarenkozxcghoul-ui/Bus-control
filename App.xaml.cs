// File: App.xaml.cs
using System;
using System.Windows;
using Avtobusy.Views;

namespace Avtobusy
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                System.Diagnostics.Debug.WriteLine("=== STARTUP BEGIN ===");

                // Инициализация базы данных
                InitializeDatabase();

                // Показываем окно авторизации
                ShowAuthWindow();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при запуске приложения:\n{ex.Message}\n\nСтек вызовов:\n{ex}",
                    "Критическая ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
            }
        }

        private void InitializeDatabase()
        {
            try
            {
                Data.DatabaseService.Initialize();

                // Проверяем наличие пользователя администратора
                EnsureDefaultAdminExists();

                System.Diagnostics.Debug.WriteLine("База данных успешно проинициализирована");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка инициализации базы данных: {ex.Message}",
                              "Инициализация", MessageBoxButton.OK, MessageBoxImage.Warning);
                throw;
            }
        }


        private void ShowAuthWindow()
        {
            var authWindow = new AuthWindow();
            var authResult = authWindow.ShowDialog();

            if (authResult == true && Services.AuthService.IsLoggedIn)
            {
                // Проверяем статус пользователя
                if (CheckUserStatus())
                {
                    ShowMainWindow();
                }
                else
                {
                    // Если статус не прошел проверку, снова показываем окно авторизации
                    ShowAuthWindow();
                }
            }
            else
            {
                // Если авторизация не удалась, завершаем приложение
                Shutdown();
            }
        }

        private void ShowMainWindow()
        {
            var mainWindow = new MainWindow();

            // Подписываемся на событие закрытия
            mainWindow.Closed += (s, args) =>
            {
                // После закрытия главного окна снова показываем авторизацию
                Services.AuthService.Logout();
                ShowAuthWindow();
            };

            mainWindow.Show();
            MainWindow = mainWindow;
        }

        private bool CheckUserStatus()
        {
            var user = Services.AuthService.CurrentUser;

            if (user == null) return false;
            if (!user.IsActive)
            {
                MessageBox.Show("Ваш аккаунт деактивирован. Обратитесь к администратору.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Services.AuthService.Logout();
                return false;
            }

            if (user.IsPending)
            {
                MessageBox.Show("Ваш аккаунт ожидает подтверждения администратором.",
                    "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
                Services.AuthService.Logout();
                return false;
            }

            return true;
        }
        private void EnsureDefaultAdminExists()
        {
            // Проверяем, есть ли хотя бы один администратор
            var users = Services.AuthService.GetAllUsers();
            var hasAdmin = users.Any(u => u.IsAdmin && u.IsActive);

            if (!hasAdmin)
            {
                // Создаем дефолтного администратора
                Services.AuthService.Register(
                    username: "admin",
                    password: "admin123",
                    fullName: "Администратор системы",
                    email: "admin@buspark.ru",
                    phone: ""
                );

                // Назначаем роль Admin
                var admin = users.FirstOrDefault(u => u.Username == "admin");
                if (admin != null)
                {
                    Services.AuthService.ChangeUserRole(admin.Id, "Admin", true);
                }
            }
        }

    }
}