using System;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using MySql.Data.MySqlClient;
using GasicLPGMvc.Models.ViewModels;

namespace GasicLPGMvc.Controllers
{
    public class AuthController : Controller
    {
        private readonly string _connectionString;

        public AuthController(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                               ?? throw new Exception("Missing connection string");
        }

        private MySqlConnection GetConnection()
            => new MySqlConnection(_connectionString);

        private static string HashPassword(string plain)
        {
            using var sha = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(plain);
            var hash = sha.ComputeHash(bytes);
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }

        // -------------------------------------------------
        // LOGIN (GET)
        // -------------------------------------------------
        [HttpGet]
        public IActionResult Login()
        {
            var vm = new LoginViewModel();

            // optional: pre-fill username from cookie
            if (Request.Cookies.TryGetValue("RememberUsername", out var remembered) &&
                !string.IsNullOrWhiteSpace(remembered))
            {
                vm.Username = remembered;
                vm.RememberMe = true;
            }

            return View(vm);
        }

        // -------------------------------------------------
        // LOGIN (POST)
        // -------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            using var conn = GetConnection();
            conn.Open();

            string sql = @"
                SELECT u.id, u.username, u.first_name, u.last_name,
                       r.name AS RoleName
                FROM users u
                JOIN roles r ON r.id = u.role_id
                WHERE u.username = @username
                  AND u.password_hash = @password
                LIMIT 1;
            ";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@username", model.Username.Trim());
            cmd.Parameters.AddWithValue("@password", HashPassword(model.Password));

            using var reader = cmd.ExecuteReader();

            if (!reader.Read())
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
                return View(model);
            }

            int userId = Convert.ToInt32(reader["id"]);
            string username = reader["username"].ToString() ?? "";
            string firstName = reader["first_name"].ToString() ?? "";
            string lastName = reader["last_name"].ToString() ?? "";
            string role = reader["RoleName"].ToString() ?? "";

            // SESSION
            HttpContext.Session.SetInt32("UserId", userId);
            HttpContext.Session.SetString("Username", username);
            HttpContext.Session.SetString("FullName", $"{firstName} {lastName}".Trim());
            HttpContext.Session.SetString("Role", role); // "ADMIN" or "CASHIER"

            // REMEMBER ME (simple username cookie)
            if (model.RememberMe)
            {
                Response.Cookies.Append("RememberUsername", username, new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddDays(7)
                });
            }
            else
            {
                if (Request.Cookies.ContainsKey("RememberUsername"))
                {
                    Response.Cookies.Delete("RememberUsername");
                }
            }

            // REDIRECT BY ROLE
            if (role == "CASHIER")
            {
                return RedirectToAction("Dashboard", "Cashier");
            }

            // default: ADMIN
            return RedirectToAction("Dashboard", "Admin");
        }

        // -------------------------------------------------
        // LOGOUT (POST – for form)
        // -------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Auth");
        }

        
        [HttpGet]
        [ActionName("Logout")]
        public IActionResult LogoutGet()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Auth");
        }
    }
}
