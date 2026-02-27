using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using InventorySystem.Data;
using InventorySystem.Models;

namespace InventorySystem.Services
{
    public static class AuthService
    {
        private static User _currentUser;
        public static User CurrentUser => _currentUser;
        public static bool IsLoggedIn => _currentUser != null;

        public static string HashPassword(string password)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
            return BitConverter.ToString(bytes).Replace("-", "").ToUpper();
        }

        public static LoginResult Login(string username, string password)
        {
            try
            {
                string hash = HashPassword(password);
                using var db = new AppDbContext();
                var user = db.Users
                    .Include(u => u.Role)
                    .FirstOrDefault(u => u.Username == username && u.PasswordHash == hash);

                if (user == null)
                    return new LoginResult { Success = false, Message = "Usuario o contraseña incorrectos." };
                if (!user.IsActive)
                    return new LoginResult { Success = false, Message = "Usuario inactivo. Contacte al administrador." };

                user.LastLogin = DateTime.Now;
                db.SaveChanges();

                _currentUser = user;
                AuditService.Log("LOGIN", null, null, $"Usuario {username} inicio sesion");
                return new LoginResult { Success = true, User = user };
            }
            catch (Exception ex)
            {
                return new LoginResult { Success = false, Message = "Error: " + ex.Message };
            }
        }

        public static void Logout()
        {
            if (_currentUser != null)
            {
                AuditService.Log("LOGOUT", null, null, $"Usuario {_currentUser.Username} cerro sesion");
                _currentUser = null;
            }
        }

        public static bool ChangePassword(int userId, string currentPassword, string newPassword)
        {
            string currentHash = HashPassword(currentPassword);
            string newHash = HashPassword(newPassword);
            using var db = new AppDbContext();
            var user = db.Users.FirstOrDefault(u => u.UserId == userId && u.PasswordHash == currentHash);
            if (user == null) return false;
            user.PasswordHash = newHash;
            db.SaveChanges();
            AuditService.Log("CHANGE_PASSWORD", "Users", userId, "Contraseña actualizada");
            return true;
        }

        public static bool HasPermission(int minRole)
            => IsLoggedIn && _currentUser.RoleId <= minRole;
    }

    public class LoginResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public User User { get; set; }
    }
}
