using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using GasicLPGMvc.Filters;
using GasicLPGMvc.Services;
using GasicLPGMvc.Models.ViewModels;

namespace GasicLPGMvc.Controllers
{
    [AuthorizeRole("ADMIN")]
    public class CategoriesController : Controller
    {
        private readonly DatabaseService _db;

        public CategoriesController(DatabaseService db)
        {
            _db = db;
        }

        // ============================
        // INDEX – LIST + SEARCH
        // ============================
        public IActionResult Index(string? search)
        {
            var categories = new List<ItemCategoryViewModel>();

            using var conn = _db.GetConnection();
            conn.Open();

            string sql = @"
                SELECT id, name, description
                FROM item_categories
                WHERE 1 = 1
            ";

            if (!string.IsNullOrWhiteSpace(search))
            {
                sql += " AND (name LIKE @term OR description LIKE @term)";
            }

            sql += " ORDER BY name;";

            using var cmd = new MySqlCommand(sql, conn);
            if (!string.IsNullOrWhiteSpace(search))
            {
                cmd.Parameters.AddWithValue("@term", "%" + search + "%");
            }

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                categories.Add(new ItemCategoryViewModel
                {
                    Id = Convert.ToInt32(r["id"]),
                    Name = r["name"].ToString() ?? "",
                    Description = r["description"] == DBNull.Value
                        ? null
                        : r["description"].ToString()
                });
            }

            ViewBag.Search = search ?? "";
            return View(categories);
        }

        // ============================
        // SAVE – ADD / UPDATE
        // ============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Save(int? Id, string Name, string? Description)
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                TempData["Error"] = "Category name is required.";
                return RedirectToAction("Index");
            }

            using var conn = _db.GetConnection();
            conn.Open();

            try
            {
                if (!Id.HasValue || Id.Value == 0)
                {
                    // INSERT
                    string insertSql = @"
                        INSERT INTO item_categories (name, description)
                        VALUES (@name, @description);
                    ";

                    using var cmd = new MySqlCommand(insertSql, conn);
                    cmd.Parameters.AddWithValue("@name", Name.Trim().ToUpperInvariant());
                    cmd.Parameters.AddWithValue("@description", (object?)Description ?? DBNull.Value);
                    cmd.ExecuteNonQuery();

                    TempData["Success"] = "Category added.";
                }
                else
                {
                    // UPDATE
                    string updateSql = @"
                        UPDATE item_categories
                        SET name = @name,
                            description = @description
                        WHERE id = @id;
                    ";

                    using var cmd = new MySqlCommand(updateSql, conn);
                    cmd.Parameters.AddWithValue("@id", Id.Value);
                    cmd.Parameters.AddWithValue("@name", Name.Trim().ToUpperInvariant());
                    cmd.Parameters.AddWithValue("@description", (object?)Description ?? DBNull.Value);
                    cmd.ExecuteNonQuery();

                    TempData["Success"] = "Category updated.";
                }
            }
            catch (MySqlException ex)
            {
                // Puwede mag-error kung duplicate name
                TempData["Error"] = "Error saving category: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        // ============================
        // DELETE – HARD DELETE
        // ============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            try
            {
                string sql = "DELETE FROM item_categories WHERE id = @id;";
                using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();

                TempData["Success"] = "Category deleted.";
            }
            catch (MySqlException ex)
            {
                // Kung naka-gamit na sa `items.item_type`, may FK / constraint error
                TempData["Error"] = "Unable to delete category. It may be used by items. Details: " + ex.Message;
            }

            return RedirectToAction("Index");
        }
    }
}
