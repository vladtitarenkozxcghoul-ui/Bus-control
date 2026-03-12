using Avtobusy.Models;
using Avtobusy.Services;
using System.Windows;
using System.Windows.Controls;

namespace Avtobusy.Views
{
    public abstract class BasePage : Page
    {
        protected User CurrentUser => AuthService.CurrentUser;
        protected bool IsGuest => AuthService.IsGuest;
        protected bool IsAdmin => AuthService.IsAdmin;
        protected virtual string ModuleName => this.GetType().Name.Replace("View", "");

        public BasePage()
        {
            Loaded += BasePage_Loaded;
            Unloaded += BasePage_Unloaded;
        }

        private void BasePage_Loaded(object sender, RoutedEventArgs e)
        {
            // 1. Проверяем доступ
            if (!PermissionService.CheckAccess(this.GetType().Name, CurrentUser))
            {
                MessageBox.Show($"Доступ к модулю '{ModuleName}' запрещен.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                ReturnToDashboard();
                return;
            }

            // 2. Автоматически применяем права к элементам
            this.ApplyPermissions(ModuleName, CurrentUser);

            // 3. Загружаем данные
            LoadData();
        }

        private void BasePage_Unloaded(object sender, RoutedEventArgs e)
        {
            // Очистка
        }

        // Абстрактный метод для загрузки данных
        protected abstract void LoadData();

        // Методы для возврата на главную
        protected virtual void ReturnToDashboard()
        {
            if (NavigationService != null)
            {
                if (NavigationService.CanGoBack)
                    NavigationService.GoBack();
                else
                    NavigationService.Navigate(new System.Windows.Controls.Page()); // Пустая страница
            }
        }

        // Расширение для удобства
        protected bool Can(string action) => action.ToLower() switch
        {
            "create" => PermissionService.CanCreate(ModuleName, CurrentUser),
            "edit" => PermissionService.CanEdit(ModuleName, CurrentUser),
            "delete" => PermissionService.CanDelete(ModuleName, CurrentUser),
            _ => false
        };
    }
}