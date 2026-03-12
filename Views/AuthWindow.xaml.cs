// File: Views/AuthWindow.xaml.cs
using Avtobusy.Services;
using System.Windows;
using System.Windows.Controls;

namespace Avtobusy.Views
{
    public partial class AuthWindow : Window
    {
        public AuthWindow()
        {
            InitializeComponent();
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            LoginError.Visibility = Visibility.Collapsed;

            string username = LoginUsername.Text.Trim();
            string password = LoginPassword.Password;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ShowLoginError("Введите логин и пароль");
                return;
            }

            try
            {
                System.Diagnostics.Debug.WriteLine($"Попытка входа для пользователя: {username}");

                if (AuthService.Login(username, password))
                {
                    System.Diagnostics.Debug.WriteLine($"AuthService.Login вернул TRUE");

                    // Проверяем, активирован ли пользователь
                    if (AuthService.CurrentUser != null && !AuthService.CurrentUser.IsActive)
                    {
                        ShowLoginError("Учетная запись отключена. Обратитесь к администратору.");
                        AuthService.Logout();
                        return;
                    }

                    // Проверяем, подтверждена ли учетная запись
                    if (AuthService.CurrentUser != null && AuthService.CurrentUser.IsPending)
                    {
                        ShowLoginError("Учетная запись ожидает подтверждения администратором.");
                        AuthService.Logout();
                        return;
                    }

                    System.Diagnostics.Debug.WriteLine($"Успешная авторизация пользователя {username}");

                    // Закрываем окно авторизации
                    DialogResult = true;
                    Close();
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"AuthService.Login вернул FALSE");
                    ShowLoginError("Неверный логин или пароль");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка авторизации: {ex}");
                ShowLoginError($"Ошибка авторизации: {ex.Message}");
            }
        }

        private void GuestLogin_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Создаем временного гостевого пользователя
                var guestUser = new Models.User
                {
                    Id = -1, // Специальный ID для гостя
                    Username = "guest",
                    Role = "Guest",
                    FullName = "Гостевой пользователь",
                    Email = "",
                    Phone = "",
                    IsActive = true,
                    CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    LastLogin = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };

                // Устанавливаем гостя как текущего пользователя
                AuthService.SetGuestUser(guestUser);

                System.Diagnostics.Debug.WriteLine($"Гостевой вход выполнен успешно");

                // Закрываем окно авторизации
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка гостевого входа: {ex}");
                ShowLoginError($"Ошибка гостевого входа: {ex.Message}");
            }
        }

        private void ShowLoginError(string message)
        {
            LoginError.Text = message;
            LoginError.Visibility = Visibility.Visible;
        }

        private void ClearLogin_Click(object sender, RoutedEventArgs e)
        {
            LoginUsername.Text = "";
            LoginPassword.Password = "";
            LoginError.Visibility = Visibility.Collapsed;
        }

        private void Register_Click(object sender, RoutedEventArgs e)
        {
            RegError.Visibility = Visibility.Collapsed;
            RegSuccess.Visibility = Visibility.Collapsed;

            // Валидация
            if (string.IsNullOrWhiteSpace(RegFullName.Text))
            {
                ShowRegError("Введите ФИО");
                return;
            }

            if (string.IsNullOrWhiteSpace(RegUsername.Text) || RegUsername.Text.Length < 3)
            {
                ShowRegError("Логин должен быть не менее 3 символов");
                return;
            }

            if (string.IsNullOrWhiteSpace(RegPassword.Password) || RegPassword.Password.Length < 6)
            {
                ShowRegError("Пароль должен быть не менее 6 символов");
                return;
            }

            if (RegPassword.Password != RegConfirmPassword.Password)
            {
                ShowRegError("Пароли не совпадают");
                return;
            }

            // Регистрация
            bool success = AuthService.Register(
                RegUsername.Text.Trim(),
                RegPassword.Password,
                RegFullName.Text.Trim(),
                RegEmail.Text.Trim(),
                RegPhone.Text.Trim());

            if (success)
            {
                RegSuccess.Text = "Регистрация успешна! Ожидайте подтверждения администратора.";
                RegSuccess.Visibility = Visibility.Visible;
                ClearRegisterForm();
            }
            else
            {
                ShowRegError("Пользователь с таким логином уже существует");
            }
        }

        private void ShowRegError(string message)
        {
            RegError.Text = message;
            RegError.Visibility = Visibility.Visible;
        }

        private void ClearRegisterForm()
        {
            RegFullName.Text = "";
            RegUsername.Text = "";
            RegPassword.Password = "";
            RegConfirmPassword.Password = "";
            RegEmail.Text = "";
            RegPhone.Text = "";
        }

        private void ClearRegister_Click(object sender, RoutedEventArgs e)
        {
            ClearRegisterForm();
            RegError.Visibility = Visibility.Collapsed;
            RegSuccess.Visibility = Visibility.Collapsed;
        }
    }
}