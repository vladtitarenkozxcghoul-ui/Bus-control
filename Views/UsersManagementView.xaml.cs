using Avtobusy.Models;
using Avtobusy.Services;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Avtobusy.Views
{
	public partial class UsersManagementView : Page
	{
		private List<User> _allUsers = new();
		private User _selectedUser;

		public UsersManagementView()
		{
			InitializeComponent();

			Loaded += (s, e) => ApplyPermissions();

			LoadUsers();
			UpdateUI();
		}

		private void ApplyPermissions()
		{
			var user = AuthService.CurrentUser;
			var moduleName = "Users";

			if (!PermissionService.CheckAccess(this.GetType().Name, user))
			{
				MessageBox.Show($"Доступ к модулю 'Управление пользователями' запрещен.", "Ошибка",
					MessageBoxButton.OK, MessageBoxImage.Warning);
				ReturnToDashboard();
				return;
			}

			// Дополнительная проверка прав для управления пользователями
			// Диспетчер может только просматривать, администратор - полный доступ
			if (user.Role == "Dispatcher")
			{
				// Диспетчеру отключаем все кнопки управления
				ActivateUserButton.IsEnabled = false;
				DeactivateUserButton.IsEnabled = false;
				DeleteUserButton.IsEnabled = false;
				ChangeRoleButton.IsEnabled = false;
				RoleCombo.IsEnabled = false;

				// Показываем подсказку
				ActivateUserButton.ToolTip = "Только для администраторов";
				DeactivateUserButton.ToolTip = "Только для администраторов";
				DeleteUserButton.ToolTip = "Только для администраторов";
				ChangeRoleButton.ToolTip = "Только для администраторов";
			}

			this.ApplyPermissions(moduleName, user);
		}

		private void ReturnToDashboard()
		{
			// Просто закрываем страницу или возвращаемся назад
			var window = Application.Current.MainWindow;
			if (window != null)
			{
				// Если есть Frame, можно вернуться назад
				var frame = window.FindName("MainFrame") as Frame;
				if (frame != null && frame.CanGoBack)
				{
					frame.GoBack();
				}
			}
		}

		private void LoadUsers()
		{
			try
			{
				_allUsers = AuthService.GetAllUsers();

				// Сортируем: сначала активные, потом неактивные, по роли
				_allUsers = _allUsers
					.OrderByDescending(u => u.IsActive)
					.ThenBy(u => u.Role == "Pending" ? 0 : 1)
					.ThenBy(u => u.Role)
					.ThenBy(u => u.Username)
					.ToList();

				UsersGrid.ItemsSource = _allUsers;
			}
			catch (Exception ex)
			{
				MessageBox.Show($"Ошибка загрузки пользователей: {ex.Message}",
							  "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
			}
		}

		private void Refresh_Click(object sender, RoutedEventArgs e)
		{
			LoadUsers();
		}

		private void ChangeRole_Click(object sender, RoutedEventArgs e)
		{
			if (UsersGrid.SelectedItem is not User selectedUser)
			{
				MessageBox.Show("Выберите пользователя из списка",
							  "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
				return;
			}

			if (RoleCombo.SelectedItem is not ComboBoxItem roleItem)
			{
				MessageBox.Show("Выберите новую роль из списка",
							  "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
				return;
			}

			string newRole = roleItem.Content.ToString();
			string roleName = GetRoleDisplayName(newRole);

			// Проверяем, не пытаемся ли изменить главного администратора (ID=1)
			if (selectedUser.Id == 1 && newRole != "Admin")
			{
				MessageBox.Show("Нельзя изменить роль главного администратора системы",
							  "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
				return;
			}

			// Подтверждение действия
			if (MessageBox.Show($"Изменить роль пользователя {selectedUser.Username} на '{roleName}'?",
				"Подтверждение изменения роли",
				MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
			{
				try
				{
					// Пользователи с ролью Pending при изменении роли становятся активными
					bool isActive = selectedUser.Role == "Pending" ? true : selectedUser.IsActive;

					if (AuthService.ChangeUserRole(selectedUser.Id, newRole, isActive))
					{
						MessageBox.Show($"Роль пользователя {selectedUser.Username} успешно изменена на '{roleName}'",
									  "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
						LoadUsers();
					}
					else
					{
						MessageBox.Show("Ошибка при изменении роли",
									  "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
					}
				}
				catch (Exception ex)
				{
					MessageBox.Show($"Ошибка при изменении роли: {ex.Message}",
								  "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
				}
			}
		}

		private void ActivateUser_Click(object sender, RoutedEventArgs e)
		{
			if (UsersGrid.SelectedItem is User selectedUser)
			{
				// Проверяем, не пытаемся ли активировать уже активного пользователя
				if (selectedUser.IsActive)
				{
					MessageBox.Show("Пользователь уже активен",
								  "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
					return;
				}

				if (MessageBox.Show($"Активировать пользователя {selectedUser.Username}?",
					"Подтверждение активации",
					MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
				{
					try
					{
						if (AuthService.ChangeUserRole(selectedUser.Id, selectedUser.Role, true))
						{
							MessageBox.Show($"Пользователь {selectedUser.Username} успешно активирован",
										  "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
							LoadUsers();
						}
						else
						{
							MessageBox.Show("Ошибка активации пользователя",
										  "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
						}
					}
					catch (Exception ex)
					{
						MessageBox.Show($"Ошибка при активации пользователя: {ex.Message}",
									  "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
					}
				}
			}
			else
			{
				MessageBox.Show("Выберите пользователя для активации",
							  "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
			}
		}

		private void DeactivateUser_Click(object sender, RoutedEventArgs e)
		{
			if (UsersGrid.SelectedItem is User selectedUser)
			{
				// Проверяем, не пытаемся ли деактивировать уже неактивного пользователя
				if (!selectedUser.IsActive)
				{
					MessageBox.Show("Пользователь уже деактивирован",
								  "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
					return;
				}

				// Нельзя деактивировать главного администратора (ID=1)
				if (selectedUser.Id == 1)
				{
					MessageBox.Show("Нельзя деактивировать главного администратора системы",
								  "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
					return;
				}

				// Нельзя деактивировать самого себя
				if (AuthService.CurrentUser != null && selectedUser.Id == AuthService.CurrentUser.Id)
				{
					MessageBox.Show("Вы не можете деактивировать свою собственную учетную запись",
								  "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
					return;
				}

				if (MessageBox.Show($"Деактивировать пользователя {selectedUser.Username}?\n\n" +
								   "Пользователь не сможет войти в систему до повторной активации.",
					"Подтверждение деактивации",
					MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
				{
					try
					{
						if (AuthService.ChangeUserRole(selectedUser.Id, selectedUser.Role, false))
						{
							MessageBox.Show($"Пользователь {selectedUser.Username} успешно деактивирован",
										  "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
							LoadUsers();
						}
						else
						{
							MessageBox.Show("Ошибка деактивации пользователя",
										  "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
						}
					}
					catch (Exception ex)
					{
						MessageBox.Show($"Ошибка при деактивации пользователя: {ex.Message}",
									  "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
					}
				}
			}
			else
			{
				MessageBox.Show("Выберите пользователя для деактивации",
							  "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
			}
		}

		private void DeleteUser_Click(object sender, RoutedEventArgs e)
		{
			if (UsersGrid.SelectedItem is User selectedUser)
			{
				// Нельзя удалить главного администратора (ID=1)
				if (selectedUser.Id == 1)
				{
					MessageBox.Show("Нельзя удалить главного администратора системы",
								  "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
					return;
				}

				// Нельзя удалить самого себя
				if (AuthService.CurrentUser != null && selectedUser.Id == AuthService.CurrentUser.Id)
				{
					MessageBox.Show("Вы не можете удалить свою собственную учетную запись",
								  "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
					return;
				}

				if (MessageBox.Show($"ВНИМАНИЕ! Вы уверены, что хотите удалить пользователя {selectedUser.Username}?\n\n" +
								   "ФИО: " + (string.IsNullOrEmpty(selectedUser.FullName) ? "не указано" : selectedUser.FullName) + "\n" +
								   "Роль: " + GetRoleDisplayName(selectedUser.Role) + "\n" +
								   "Email: " + (string.IsNullOrEmpty(selectedUser.Email) ? "не указан" : selectedUser.Email) + "\n\n" +
								   "Это действие невозможно отменить! Все данные пользователя будут удалены из системы.",
					"ПОДТВЕРЖДЕНИЕ УДАЛЕНИЯ",
					MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
				{
					try
					{
						if (AuthService.DeleteUser(selectedUser.Id))
						{
							MessageBox.Show($"Пользователь {selectedUser.Username} успешно удален",
										  "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
							LoadUsers();
						}
						else
						{
							MessageBox.Show("Ошибка удаления пользователя",
										  "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
						}
					}
					catch (Exception ex)
					{
						MessageBox.Show($"Ошибка при удалении пользователя: {ex.Message}\n\n" +
									   "Возможно, пользователь связан с другими данными в системе.",
									  "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
					}
				}
			}
			else
			{
				MessageBox.Show("Выберите пользователя для удаления",
							  "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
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
				"Pending" => "Ожидает подтверждения",
				_ => role
			};
		}

		private void UsersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			_selectedUser = UsersGrid.SelectedItem as User;
			UpdateUI();

			// Если пользователь выбран, устанавливаем соответствующую роль в ComboBox
			if (_selectedUser != null)
			{
				foreach (ComboBoxItem item in RoleCombo.Items)
				{
					if (item.Content.ToString() == _selectedUser.Role)
					{
						RoleCombo.SelectedItem = item;
						break;
					}
				}
			}
		}

		private void UpdateUI()
		{
			bool isUserSelected = _selectedUser != null;

			// Активируем/деактивируем кнопки в зависимости от выбора
			ActivateUserButton.IsEnabled = isUserSelected && _selectedUser != null && !_selectedUser.IsActive;
			DeactivateUserButton.IsEnabled = isUserSelected && _selectedUser != null && _selectedUser.IsActive;
			DeleteUserButton.IsEnabled = isUserSelected;
			ChangeRoleButton.IsEnabled = isUserSelected;

			// Обновляем подсказки для кнопок
			if (_selectedUser != null)
			{
				ChangeRoleButton.ToolTip = $"Изменить роль для пользователя {_selectedUser.Username}";
				ActivateUserButton.ToolTip = _selectedUser.IsActive ? "Пользователь уже активен" : $"Активировать {_selectedUser.Username}";
				DeactivateUserButton.ToolTip = !_selectedUser.IsActive ? "Пользователь уже деактивирован" : $"Деактивировать {_selectedUser.Username}";
				DeleteUserButton.ToolTip = $"Удалить пользователя {_selectedUser.Username}";

				// Блокируем удаление главного администратора
				if (_selectedUser.Id == 1)
				{
					DeleteUserButton.IsEnabled = false;
					DeleteUserButton.ToolTip = "Нельзя удалить главного администратора системы";
				}

				// Блокируем деактивацию главного администратора
				if (_selectedUser.Id == 1 && _selectedUser.IsActive)
				{
					DeactivateUserButton.IsEnabled = false;
					DeactivateUserButton.ToolTip = "Нельзя деактивировать главного администратора системы";
				}
			}
		}

		private void RoleCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			// Обновляем доступность кнопки изменения роли
			ChangeRoleButton.IsEnabled = _selectedUser != null && RoleCombo.SelectedItem != null;
		}

		private void PermissionsHelp_Click(object sender, RoutedEventArgs e)
		{
			try
			{
				var helpWindow = new RolePermissionsHelpWindow();
				helpWindow.Owner = Application.Current.MainWindow;
				helpWindow.ShowDialog();
			}
			catch (Exception ex)
			{
				MessageBox.Show($"Ошибка открытия справки: {ex.Message}",
					"Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
			}
		}
	}
}
