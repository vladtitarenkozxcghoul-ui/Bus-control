// File: Services/AuthService.cs
using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using System.Text;
using Avtobusy.Models;

namespace Avtobusy.Services
{
    public static class AuthService
    {
        private const string connectionString = "Data Source=Data/autobusy.db";

        // Текущий пользователь
        public static User? CurrentUser { get; private set; }

        // Проверка авторизации
        public static bool IsGuest => CurrentUser?.Role == "Guest";

        public static bool IsLoggedIn => CurrentUser != null;
        public static bool IsAdmin => CurrentUser?.IsAdmin == true;
        public static bool IsDispatcher => CurrentUser?.IsDispatcher == true;
        public static bool IsDriver => CurrentUser?.IsDriver == true;
        public static bool IsMechanic => CurrentUser?.IsMechanic == true;

        // Хэширование пароля
        public static string HashPassword(string password)
        {
            using var md5 = MD5.Create();
            var bytes = Encoding.UTF8.GetBytes(password);
            var hash = md5.ComputeHash(bytes);
            return BitConverter.ToString(hash).Replace("-", "").ToLower();
        }

        // Авторизация
        // Авторизация
        public static bool Login(string username, string password)
        {
            var hash = HashPassword(password);

            System.Diagnostics.Debug.WriteLine($"=== LOGIN ATTEMPT ===");
            System.Diagnostics.Debug.WriteLine($"Username: {username}");
            System.Diagnostics.Debug.WriteLine($"Password hash: {hash}");

            User? user = null;

            // Сначала получаем пользователя
            using (var conn = new SqliteConnection(connectionString))
            {
                conn.Open();

                var cmd = new SqliteCommand(
                    "SELECT * FROM Users WHERE Username = @username AND PasswordHash = @hash AND IsActive = 1",
                    conn);
                cmd.Parameters.AddWithValue("@username", username);
                cmd.Parameters.AddWithValue("@hash", hash);

                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    user = new User
                    {
                        Id = reader.GetInt32(0),
                        Username = reader.GetString(1),
                        PasswordHash = reader.GetString(2),
                        Role = reader.GetString(3),
                        FullName = reader.IsDBNull(4) ? "" : reader.GetString(4),
                        Email = reader.IsDBNull(5) ? "" : reader.GetString(5),
                        Phone = reader.IsDBNull(6) ? "" : reader.GetString(6),
                        IsActive = reader.IsDBNull(7) ? true : reader.GetBoolean(7),
                        CreatedAt = reader.IsDBNull(8) ? "" : reader.GetString(8),
                        LastLogin = reader.IsDBNull(9) ? "" : reader.GetString(9)
                    };

                    System.Diagnostics.Debug.WriteLine($"Пользователь найден в БД: {user.Username}, роль: {user.Role}, активен: {user.IsActive}");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"Пользователь не найден или неактивен: {username}");
                }
            }

            if (user != null)
            {
                CurrentUser = user;
                System.Diagnostics.Debug.WriteLine($"CurrentUser установлен: {CurrentUser?.Username}");

                // Обновляем время последнего входа
                UpdateLastLogin(user.Id);

                System.Diagnostics.Debug.WriteLine($"=== LOGIN SUCCESS ===");
                System.Diagnostics.Debug.WriteLine($"User: {user.Username}");
                System.Diagnostics.Debug.WriteLine($"Role: {user.Role}");
                System.Diagnostics.Debug.WriteLine($"IsLoggedIn: {IsLoggedIn}");
                System.Diagnostics.Debug.WriteLine($"IsAdmin: {IsAdmin}");

                return true;
            }

            System.Diagnostics.Debug.WriteLine($"=== LOGIN FAILED ===");
            return false;
        }

        private static void UpdateLastLogin(int userId)
        {
            try
            {
                // Используем отдельное соединение с таймаутом
                using var conn = new SqliteConnection(connectionString);

                // Устанавливаем таймаут на случай блокировки
                conn.DefaultTimeout = 5000; // 5 секунд

                conn.Open();

                using var cmd = new SqliteCommand(
                    "UPDATE Users SET LastLogin = @time WHERE Id = @id",
                    conn);
                cmd.Parameters.AddWithValue("@time", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("@id", userId);

                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка обновления LastLogin: {ex.Message}");
                // Не прерываем авторизацию, даже если не удалось обновить LastLogin
            }
        }

        // Выход
        public static void Logout()
        {
            CurrentUser = null;
        }

        // Регистрация нового пользователя
        public static bool Register(string username, string password, string fullName, string email = "", string phone = "")
        {
            var hash = HashPassword(password);

            try
            {
                using var conn = new SqliteConnection(connectionString);
                conn.Open();

                var cmd = new SqliteCommand(
                    @"INSERT INTO Users (Username, PasswordHash, Role, FullName, Email, Phone, IsActive) 
                      VALUES (@username, @hash, 'Pending', @fullName, @email, @phone, 1)",
                    conn);
                cmd.Parameters.AddWithValue("@username", username);
                cmd.Parameters.AddWithValue("@hash", hash);
                cmd.Parameters.AddWithValue("@fullName", fullName);
                cmd.Parameters.AddWithValue("@email", email);
                cmd.Parameters.AddWithValue("@phone", phone);

                return cmd.ExecuteNonQuery() > 0;
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19) // UNIQUE constraint failed
            {
                return false; // Пользователь уже существует
            }
        }

        // Получить всех пользователей (для администратора)
        public static List<User> GetAllUsers()
        {
            var users = new List<User>();

            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            var cmd = new SqliteCommand("SELECT * FROM Users ORDER BY Role, Username", conn);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                users.Add(new User
                {
                    Id = reader.GetInt32(0),
                    Username = reader.GetString(1),
                    PasswordHash = reader.GetString(2),
                    Role = reader.GetString(3),
                    FullName = reader.IsDBNull(4) ? "" : reader.GetString(4),
                    Email = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    Phone = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    IsActive = reader.IsDBNull(7) ? true : reader.GetBoolean(7),
                    CreatedAt = reader.IsDBNull(8) ? "" : reader.GetString(8),
                    LastLogin = reader.IsDBNull(9) ? "" : reader.GetString(9)
                });
            }

            return users;
        }

        // Изменить роль пользователя (админ)
        public static bool ChangeUserRole(int userId, string newRole, bool isActive)
        {
            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            var cmd = new SqliteCommand(
                "UPDATE Users SET Role = @role, IsActive = @active WHERE Id = @id",
                conn);
            cmd.Parameters.AddWithValue("@role", newRole);
            cmd.Parameters.AddWithValue("@active", isActive);
            cmd.Parameters.AddWithValue("@id", userId);

            return cmd.ExecuteNonQuery() > 0;
        }

        // Удалить пользователя (админ)
        public static bool DeleteUser(int userId)
        {
            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            var cmd = new SqliteCommand("DELETE FROM Users WHERE Id = @id", conn);
            cmd.Parameters.AddWithValue("@id", userId);

            return cmd.ExecuteNonQuery() > 0;
        }
        public static void SetGuestUser(User guestUser)
        {
            CurrentUser = guestUser;
            System.Diagnostics.Debug.WriteLine($"Гостевой пользователь установлен: {CurrentUser?.Username}");
        }

    }
}