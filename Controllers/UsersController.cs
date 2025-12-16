using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using GasicLPGMvc.Filters;
using GasicLPGMvc.Services;
using GasicLPGMvc.Models.ViewModels;
using GasicLPGMvc.Helpers;
using MySql.Data.MySqlClient;

namespace GasicLPGMvc.Controllers
{
    [AuthorizeRole("ADMIN")]   // ADMIN lang puwede sa Users
    public class UsersController : Controller
    {
        private readonly DatabaseService _db;

        public UsersController(DatabaseService db)
        {
            _db = db;
        }

        // ----------------- INDEX + SEARCH -----------------
        public IActionResult Index(string? search)
        {
            var list = new List<UserListItem>();

            using var conn = _db.GetConnection();
            conn.Open();

            string sql = @"
                SELECT 
                    u.id, 
                    u.username, 
                    u.first_name, 
                    u.last_name, 
                    r.name AS role_name
                FROM users u
                JOIN roles r ON r.id = u.role_id
                WHERE 1 = 1
            ";

            if (!string.IsNullOrWhiteSpace(search))
            {
                sql += @"
                    AND (
                        u.username   LIKE @term
                        OR u.first_name LIKE @term
                        OR u.last_name  LIKE @term
                        OR r.name       LIKE @term
                    )
                ";
            }

            sql += " ORDER BY u.username;";

            using (var cmd = new MySqlCommand(sql, conn))
            {
                if (!string.IsNullOrWhiteSpace(search))
                {
                    cmd.Parameters.AddWithValue("@term", "%" + search.Trim() + "%");
                }

                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new UserListItem
                    {
                        Id        = Convert.ToInt32(r["id"]),
                        Username  = r["username"].ToString()!,
                        FirstName = r["first_name"].ToString()!,
                        LastName  = r["last_name"].ToString()!,
                        RoleName  = r["role_name"].ToString()!
                    });
                }
            }

            ViewBag.Search = search ?? "";
            return View(list);
        }

        // optional: kung may link ka papuntang /Users/Create or /Users/Edit/id
        [HttpGet]
        public IActionResult Create()
        {
            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            return RedirectToAction("Index");
        }

        // ----------------- SAVE (CREATE / UPDATE) -----------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Save(
            int? Id,
            string Username,
            string FirstName,
            string LastName,
            string? Password,
            string? ConfirmPassword
        )
        {
            if (string.IsNullOrWhiteSpace(Username) ||
                string.IsNullOrWhiteSpace(FirstName) ||
                string.IsNullOrWhiteSpace(LastName))
            {
                TempData["Error"] = "Please fill all required fields.";
                return RedirectToAction("Index");
            }

            bool isNew = !Id.HasValue || Id.Value == 0;

            // Password required for NEW users
            if (isNew && string.IsNullOrWhiteSpace(Password))
            {
                TempData["Error"] = "Password is required for new users.";
                return RedirectToAction("Index");
            }

            // Validate password confirmation if provided
            if (!string.IsNullOrEmpty(Password) &&
                Password != (ConfirmPassword ?? string.Empty))
            {
                TempData["Error"] = "Password and Confirm Password do not match.";
                return RedirectToAction("Index");
            }

            using var conn = _db.GetConnection();
            conn.Open();

            if (isNew)
            {
                // Get CASHIER role id (automatic role for new accounts)
                int cashierRoleId = 0;
                string roleSql = "SELECT id FROM roles WHERE name = 'CASHIER' LIMIT 1;";

                using (var roleCmd = new MySqlCommand(roleSql, conn))
                using (var r = roleCmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        cashierRoleId = Convert.ToInt32(r["id"]);
                    }
                }

                if (cashierRoleId == 0)
                {
                    TempData["Error"] = "CASHIER role not found in roles table.";
                    return RedirectToAction("Index");
                }

                string sql = @"
                    INSERT INTO users
                        (username, password_hash, first_name, last_name, role_id)
                    VALUES
                        (@u, @p, @f, @l, @r);
                ";

                using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@u", Username.Trim());
                cmd.Parameters.AddWithValue("@p", PasswordHasher.Hash(Password!.Trim()));
                cmd.Parameters.AddWithValue("@f", FirstName.Trim());
                cmd.Parameters.AddWithValue("@l", LastName.Trim());
                cmd.Parameters.AddWithValue("@r", cashierRoleId);

                cmd.ExecuteNonQuery();
                TempData["Success"] = "User (Cashier) created successfully.";
            }
            else
            {
                // UPDATE: role_id HINDI na pinapalitan sa UI
                if (!string.IsNullOrEmpty(Password))
                {
                    string sql = @"
                        UPDATE users SET
                            username      = @u,
                            password_hash = @p,
                            first_name    = @f,
                            last_name     = @l
                        WHERE id=@id;
                    ";

                    using var cmd = new MySqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@u", Username.Trim());
                    cmd.Parameters.AddWithValue("@p", PasswordHasher.Hash(Password.Trim()));
                    cmd.Parameters.AddWithValue("@f", FirstName.Trim());
                    cmd.Parameters.AddWithValue("@l", LastName.Trim());
                    cmd.Parameters.AddWithValue("@id", Id.Value);

                    cmd.ExecuteNonQuery();
                }
                else
                {
                    string sql = @"
                        UPDATE users SET
                            username   = @u,
                            first_name = @f,
                            last_name  = @l
                        WHERE id=@id;
                    ";

                    using var cmd = new MySqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@u", Username.Trim());
                    cmd.Parameters.AddWithValue("@f", FirstName.Trim());
                    cmd.Parameters.AddWithValue("@l", LastName.Trim());
                    cmd.Parameters.AddWithValue("@id", Id.Value);

                    cmd.ExecuteNonQuery();
                }

                TempData["Success"] = "User updated successfully.";
            }

            return RedirectToAction("Index");
        }

        // ----------------- RESET PASSWORD (ADMIN ENTERS NEW PASSWORD) -----------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ResetPassword(int Id, string NewPassword, string ConfirmNewPassword)
        {
            if (Id <= 0)
            {
                TempData["Error"] = "Please select a user to reset password.";
                return RedirectToAction("Index");
            }

            if (string.IsNullOrWhiteSpace(NewPassword))
            {
                TempData["Error"] = "New password is required.";
                return RedirectToAction("Index");
            }

            if (NewPassword != (ConfirmNewPassword ?? string.Empty))
            {
                TempData["Error"] = "New Password and Confirm Password do not match.";
                return RedirectToAction("Index");
            }

            using var conn = _db.GetConnection();
            conn.Open();

            string sql = "UPDATE users SET password_hash = @p WHERE id = @id;";
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@p", PasswordHasher.Hash(NewPassword.Trim()));
            cmd.Parameters.AddWithValue("@id", Id);
            cmd.ExecuteNonQuery();

            TempData["Success"] = "Password has been reset successfully.";
            return RedirectToAction("Index");
        }

        // ----------------- DELETE -----------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int Id)
        {
            if (Id <= 0)
            {
                TempData["Error"] = "Please select a user to delete.";
                return RedirectToAction("Index");
            }

            using var conn = _db.GetConnection();
            conn.Open();

            string sql = "DELETE FROM users WHERE id=@id;";
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", Id);
            cmd.ExecuteNonQuery();

            TempData["Success"] = "User deleted.";
            return RedirectToAction("Index");
        }
    }
}
