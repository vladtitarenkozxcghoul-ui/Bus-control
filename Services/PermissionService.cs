using Avtobusy.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Avtobusy.Services
{
    public static class PermissionService
    {
        // ==== ИСПРАВЛЕННАЯ МАТРИЦА ПРАВ В СООТВЕТСТВИИ СО СКРИНОМ ====
        private static readonly Dictionary<string, Dictionary<string, PermissionSet>> _permissions = new()
        {
            ["Guest"] = new()
            {
                ["Buses"] = new() { CanView = true, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Drivers"] = new() { CanView = true, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Routes"] = new() { CanView = true, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Requests"] = new() { CanView = true, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Maintenance"] = new() { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Fuel"] = new() { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Waybills"] = new() { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Users"] = new() { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Reports"] = new() { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false }
            },

            ["Driver"] = new()
            {
                ["Buses"] = new() { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Drivers"] = new() { CanView = true, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Routes"] = new() { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Requests"] = new() { CanView = true, CanCreate = false, CanEdit = true, CanDelete = false },
                ["Maintenance"] = new() { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Fuel"] = new() { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Waybills"] = new() { CanView = true, CanCreate = false, CanEdit = true, CanDelete = false },
                ["Users"] = new() { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Reports"] = new() { CanView = true, CanCreate = false, CanEdit = false, CanDelete = false }
            },

            ["Mechanic"] = new()
            {
                ["Buses"] = new() { CanView = true, CanCreate = false, CanEdit = true, CanDelete = false },
                ["Drivers"] = new() { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Routes"] = new() { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Requests"] = new() { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Maintenance"] = new() { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true },
                ["Fuel"] = new() { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Waybills"] = new() { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Users"] = new() { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Reports"] = new() { CanView = true, CanCreate = false, CanEdit = false, CanDelete = false }
            },

            ["Dispatcher"] = new()
            {
                ["Buses"] = new() { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true },
                ["Drivers"] = new() { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true },
                ["Routes"] = new() { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true },
                ["Requests"] = new() { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true },
                ["Maintenance"] = new() { CanView = true, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Fuel"] = new() { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true },
                ["Waybills"] = new() { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true },
                ["Users"] = new() { CanView = true, CanCreate = false, CanEdit = false, CanDelete = false },
                ["Reports"] = new() { CanView = true, CanCreate = true, CanEdit = true, CanDelete = false }
            },

            ["Admin"] = new()
            {
                ["Buses"] = new() { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true },
                ["Drivers"] = new() { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true },
                ["Routes"] = new() { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true },
                ["Requests"] = new() { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true },
                ["Maintenance"] = new() { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true },
                ["Fuel"] = new() { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true },
                ["Waybills"] = new() { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true },
                ["Users"] = new() { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true },
                ["Reports"] = new() { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true }
            }
        };

        // ==== ОСНОВНЫЕ МЕТОДЫ ====
        public static bool CanView(string module, User user) => CheckPermission(module, user, "view");
        public static bool CanCreate(string module, User user) => CheckPermission(module, user, "create");
        public static bool CanEdit(string module, User user) => CheckPermission(module, user, "edit");
        public static bool CanDelete(string module, User user) => CheckPermission(module, user, "delete");

        private static bool CheckPermission(string module, User user, string action)
        {
            if (user == null) return false;

            // Для Driver особые проверки
            if (user.Role == "Driver")
            {
                // Водитель может просматривать только себя в модуле Drivers
                if (module == "Drivers" && action == "view")
                {
                    // Эта проверка должна выполняться в вызывающем коде с передачей ID
                    return false; // Базовая проверка, подробнее в CanViewOnlyOwn
                }
            }

            if (!_permissions.ContainsKey(user.Role)) return false;
            if (!_permissions[user.Role].ContainsKey(module)) return false;

            var permissions = _permissions[user.Role][module];

            return action.ToLower() switch
            {
                "view" => permissions.CanView,
                "create" => permissions.CanCreate,
                "edit" => permissions.CanEdit,
                "delete" => permissions.CanDelete,
                _ => false
            };
        }

        // ==== СПЕЦИАЛЬНЫЕ ПРАВА ====
        // Водитель может видеть только свои данные в модуле Drivers
        public static bool CanViewOnlyOwn(string module, User user, int targetId)
        {
            if (user == null) return false;

            if (user.Role == "Driver")
            {
                if (module == "Drivers")
                {
                    // Водитель может видеть только свои данные
                    return user.Id == targetId;
                }

                if (module == "Requests")
                {
                    // Здесь нужна логика проверки, принадлежит ли рейс этому водителю
                    // Временно возвращаем true, если это его рейсы
                    return true;
                }

                if (module == "Waybills")
                {
                    // Здесь нужна логика проверки, принадлежит ли путевой лист этому водителю
                    return true;
                }

                if (module == "Reports")
                {
                    // Водитель может видеть только свои отчеты
                    return true;
                }
            }

            // Для всех остальных ролей используем стандартную проверку
            return CanView(module, user);
        }

        // Водитель может редактировать только свои путевые листы и рейсы
        public static bool CanEditOnlyOwn(string module, User user, int targetId)
        {
            if (user == null) return false;

            if (user.Role == "Driver")
            {
                if (module == "Requests" || module == "Waybills")
                {
                    // Проверка, принадлежит ли запись этому водителю
                    // Здесь нужна логика проверки из базы данных
                    return true; // Временно возвращаем true
                }
            }

            return CanEdit(module, user);
        }

        // Механик имеет полный доступ к ТО, но только просмотр автобусов
        public static bool CanManageMaintenance(User user)
        {
            return user?.Role == "Mechanic" || user?.Role == "Admin";
        }

        // Диспетчер не имеет прав на управление пользователями (только просмотр)
        public static bool CanManageUsers(User user)
        {
            return user?.Role == "Admin";
        }

        // Диспетчер не имеет полного доступа к отчетам (все кроме пользователей)
        public static bool CanViewAllReports(User user)
        {
            return user?.Role == "Admin";
        }

        // ==== АВТОМАТИЧЕСКОЕ ПРИМЕНЕНИЕ ПРАВ К ЭЛЕМЕНТАМ ====
        public static void ApplyPermissions(this UIElement element, string module, User user)
        {
            if (element == null || user == null) return;

            // Для всех кнопок с определенными тегами
            var buttons = FindVisualChildren<Button>(element);
            foreach (var button in buttons)
            {
                if (button.Tag != null)
                {
                    var tag = button.Tag.ToString().ToLower();
                    bool isEnabled = tag switch
                    {
                        "create" => CanCreate(module, user),
                        "edit" => CanEdit(module, user),
                        "delete" => CanDelete(module, user),
                        "view" => CanView(module, user),
                        _ => true
                    };

                    button.IsEnabled = isEnabled;
                    if (!isEnabled)
                        button.ToolTip = "Недостаточно прав";
                }
            }

            // Скрываем кнопки управления пользователями у диспетчера
            if (module == "Users" && user.Role == "Dispatcher")
            {
                var createButtons = buttons.Where(b => b.Tag?.ToString().ToLower() == "create");
                var editButtons = buttons.Where(b => b.Tag?.ToString().ToLower() == "edit");
                var deleteButtons = buttons.Where(b => b.Tag?.ToString().ToLower() == "delete");

                foreach (var btn in createButtons.Concat(editButtons).Concat(deleteButtons))
                {
                    btn.IsEnabled = false;
                    btn.ToolTip = "Только для администраторов";
                }
            }
        }

        private static IEnumerable<T> FindVisualChildren<T>(DependencyObject depObj) where T : DependencyObject
        {
            if (depObj != null)
            {
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(depObj); i++)
                {
                    DependencyObject child = VisualTreeHelper.GetChild(depObj, i);
                    if (child != null && child is T)
                    {
                        yield return (T)child;
                    }

                    foreach (T childOfChild in FindVisualChildren<T>(child))
                    {
                        yield return childOfChild;
                    }
                }
            }
        }

        // ==== УНИВЕРСАЛЬНАЯ ПРОВЕРКА ДЛЯ ВСЕХ VIEW ====
        public static bool CheckAccess(string viewName, User user)
        {
            var module = viewName.Replace("View", "").Replace("Management", "");
            return CanView(module, user);
        }

        // ==== ПОЛУЧИТЬ ДОСТУПНЫЕ МОДУЛИ ДЛЯ РОЛИ ====
        public static List<string> GetAllowedModules(User user)
        {
            var modules = new List<string>();
            if (user == null || !_permissions.ContainsKey(user.Role)) return modules;

            foreach (var module in _permissions[user.Role])
            {
                if (module.Value.CanView)
                    modules.Add(module.Key);
            }

            return modules;
        }

        // ==== ПОЛУЧИТЬ МАТРИЦУ ПРАВ ДЛЯ ОТОБРАЖЕНИЯ В СПРАВКЕ ====
        public static Dictionary<string, Dictionary<string, string>> GetPermissionsMatrix()
        {
            var matrix = new Dictionary<string, Dictionary<string, string>>();

            var roles = new[] { "Guest", "Driver", "Mechanic", "Dispatcher", "Admin" };
            var modules = new[] { "Buses", "Drivers", "Routes", "Requests", "Maintenance", "Fuel", "Waybills", "Users", "Reports" };

            foreach (var role in roles)
            {
                matrix[role] = new Dictionary<string, string>();

                foreach (var module in modules)
                {
                    if (_permissions.ContainsKey(role) && _permissions[role].ContainsKey(module))
                    {
                        var perm = _permissions[role][module];

                        if (role == "Driver" && module == "Drivers")
                        {
                            matrix[role][module] = "Просмотр (только себя)";
                        }
                        else if (role == "Mechanic" && module == "Buses")
                        {
                            matrix[role][module] = "Просмотр+ТО";
                        }
                        else if (perm.CanCreate && perm.CanEdit && perm.CanDelete)
                        {
                            matrix[role][module] = "Полный доступ";
                        }
                        else if (perm.CanView && !perm.CanCreate && !perm.CanEdit && !perm.CanDelete)
                        {
                            matrix[role][module] = "Просмотр";
                        }
                        else if (!perm.CanView && !perm.CanCreate && !perm.CanEdit && !perm.CanDelete)
                        {
                            matrix[role][module] = "-";
                        }
                        else
                        {
                            var rights = new List<string>();
                            if (perm.CanView) rights.Add("Просмотр");
                            if (perm.CanCreate) rights.Add("Создание");
                            if (perm.CanEdit) rights.Add("Редактирование");
                            if (perm.CanDelete) rights.Add("Удаление");
                            matrix[role][module] = string.Join("+", rights);
                        }
                    }
                    else
                    {
                        matrix[role][module] = "-";
                    }
                }
            }

            return matrix;
        }
    }

    public class PermissionSet
    {
        public bool CanView { get; set; }
        public bool CanCreate { get; set; }
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
    }
}