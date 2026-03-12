using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Avtobusy.Converters
{
    public class BooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return boolValue ? Visibility.Visible : Visibility.Collapsed;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is Visibility visibility)
            {
                return visibility == Visibility.Visible;
            }
            return false;
        }
    }

    // КОНВЕРТЕР ДЛЯ РОЛЕЙ (ДОЛЖЕН БЫТЬ ИМЕННО ТАКОЙ)
    public class RoleDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string role)
            {
                return role switch
                {
                    "Admin" => "Администратор",
                    "Dispatcher" => "Диспетчер",
                    "Driver" => "Водитель",
                    "Mechanic" => "Механик",
                    "Pending" => "Ожидает подтверждения",
                    _ => role
                };
            }
            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    // КОНВЕРТЕР ДЛЯ СТАТУСА (ДОЛЖЕН БЫТЬ ИМЕННО ТАКОЙ)
    public class UserStatusConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isActive)
            {
                return isActive ? "Активен" : "Неактивен";
            }
            return "Неизвестно";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}