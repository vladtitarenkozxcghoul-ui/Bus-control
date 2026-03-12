using Avtobusy.Models;
using Avtobusy.Services;
using System.Windows;

namespace Avtobusy.Views
{
    public abstract class BaseWindow : Window
    {
        protected User CurrentUser => AuthService.CurrentUser;
        protected bool IsGuest => AuthService.IsGuest;
        protected virtual string ModuleName => this.GetType().Name.Replace("Window", "");

        public BaseWindow()
        {
            Loaded += BaseWindow_Loaded;
        }

        private void BaseWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // Проверяем доступ
            if (!PermissionService.CanCreate(ModuleName, CurrentUser))
            {
                MessageBox.Show("Недостаточно прав для создания записи.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                Close();
                return;
            }

            // Применяем права
            this.ApplyPermissions(ModuleName, CurrentUser);
            LoadData();
        }

        protected abstract void LoadData();
    }
}