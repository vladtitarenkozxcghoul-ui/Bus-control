// File: Models/User.cs
namespace Avtobusy.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string Role { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public bool IsActive { get; set; }
        public string CreatedAt { get; set; }
        public string LastLogin { get; set; }

        // Свойства для удобства проверки ролей
        public bool IsAdmin => Role == "Admin";
        public bool IsDispatcher => Role == "Dispatcher";
        public bool IsDriver => Role == "Driver";
        public bool IsMechanic => Role == "Mechanic";
        public bool IsGuest => Role == "Guest";
        public bool IsPending => Role == "Pending";
    }
}