using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using GasicLPGMvc.Filters;
using GasicLPGMvc.Services;
using GasicLPGMvc.Models.ViewModels;
using System;

namespace GasicLPGMvc.Controllers
{
    [AuthorizeRole("ADMIN")]
    public class ArchiveController : Controller
    {
        private readonly DatabaseService _db;

        public ArchiveController(DatabaseService db)
        {
            _db = db;
        }

        // ============================================================
        // ARCHIVE INDEX: ITEMS + TANKS
        // ============================================================
public IActionResult Index(string? search)
{
    var model = new ArchiveIndexViewModel
    {
        Search = search,
        Items = new List<ArchiveItemViewModel>() // Initialize the Items list
    };

    using var conn = _db.GetConnection();
    conn.Open();

    // SQL query to select archived items with only BrandName and Description
    string itemSql = @"
        SELECT 
            i.id,
            b.name AS brand_name,  -- Fetching BrandName only
            i.item_type,
            i.net_weight,
            i.stock,
            i.selling_price,
            i.description,
            i.archived_at
        FROM items i
        JOIN brands b ON b.id = i.brand_id
        WHERE i.is_archived = 1"; // Only fetch archived items

    if (!string.IsNullOrWhiteSpace(search))
    {
        itemSql += " AND (i.item_name LIKE @term OR b.name LIKE @term)"; // Search for both ItemName and BrandName
    }

    itemSql += " ORDER BY i.archived_at DESC;"; // Order by the archived date, descending

    using (var cmd = new MySqlCommand(itemSql, conn))
    {
        if (!string.IsNullOrWhiteSpace(search))
            cmd.Parameters.AddWithValue("@term", "%" + search + "%"); // Add search parameter

        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            model.Items.Add(new ArchiveItemViewModel
            {
                Id = Convert.ToInt32(r["id"]),
                BrandName = r["brand_name"].ToString() ?? "", // Use BrandName here
                ItemType = r["item_type"].ToString() ?? "",
                NetWeight = r["net_weight"] == DBNull.Value ? null : Convert.ToDecimal(r["net_weight"]),
                Stock = Convert.ToInt32(r["stock"]),
                SellingPrice = Convert.ToDecimal(r["selling_price"]),
                ArchivedAt = r["archived_at"] == DBNull.Value ? null : Convert.ToDateTime(r["archived_at"]),
                Description = r["description"]?.ToString() // Fetch Description
            });
        }
    }


            // ===================== ARCHIVED TANKS =====================
            string tankSql = @"
                SELECT 
                    t.id,
                    t.item_id,
                    t.serial_number,
                    t.is_damaged,
                    t.damage_notes,
                    t.status,
                    t.net_weight,
                    t.last_inspection_date,
                    t.expiry_date,
                    t.supplier_id,
                    t.batch_no,
                    t.remarks,
                    t.archived_at,
                    i.item_name,
                    i.item_type,
                    b.name AS brand_name,
                    s.supplier_name
                FROM tanks t
                JOIN items i       ON i.id = t.item_id
                JOIN brands b      ON b.id = i.brand_id
                LEFT JOIN suppliers s ON s.id = t.supplier_id
                WHERE t.is_archived = 1
            ";

            if (!string.IsNullOrWhiteSpace(search))
            {
                tankSql += @"
                    AND (
                        t.serial_number LIKE @term2
                        OR i.item_name LIKE @term2
                        OR b.name      LIKE @term2
                        OR s.supplier_name LIKE @term2
                    )
                ";
            }

            tankSql += " ORDER BY t.archived_at DESC;";

            using (var cmd2 = new MySqlCommand(tankSql, conn))
            {
                if (!string.IsNullOrWhiteSpace(search))
                    cmd2.Parameters.AddWithValue("@term2", "%" + search + "%");

                using var r2 = cmd2.ExecuteReader();
                while (r2.Read())
                {
                    model.Tanks.Add(new ArchiveTankViewModel
                    {
                        Id          = Convert.ToInt32(r2["id"]),
                        ItemId      = Convert.ToInt32(r2["item_id"]),
                        SerialNumber= r2["serial_number"] == DBNull.Value ? "" : r2["serial_number"].ToString() ?? "",
                        IsDamaged   = Convert.ToBoolean(r2["is_damaged"]),
                        DamageNotes = r2["damage_notes"] == DBNull.Value ? null : r2["damage_notes"].ToString(),
                        Status      = r2["status"].ToString() ?? "IN_STOCK",
                        NetWeight   = r2["net_weight"] == DBNull.Value ? null : Convert.ToDecimal(r2["net_weight"]),
                        LastInspectionDate = r2["last_inspection_date"] == DBNull.Value
                                                ? (DateTime?)null
                                                : Convert.ToDateTime(r2["last_inspection_date"]),
                        ExpiryDate  = r2["expiry_date"] == DBNull.Value
                                                ? (DateTime?)null
                                                : Convert.ToDateTime(r2["expiry_date"]),
                        BatchNo     = r2["batch_no"] == DBNull.Value ? null : r2["batch_no"].ToString(),
                        Remarks     = r2["remarks"] == DBNull.Value ? null : r2["remarks"].ToString(),
                        ItemName    = r2["item_name"].ToString() ?? "",
                        ItemType    = r2["item_type"].ToString() ?? "",
                        BrandName   = r2["brand_name"].ToString() ?? "",
                        SupplierName= r2["supplier_name"] == DBNull.Value ? null : r2["supplier_name"].ToString(),
                        ArchivedAt  = r2["archived_at"] == DBNull.Value ? null : Convert.ToDateTime(r2["archived_at"])
                    });
                }
            }

            ViewBag.Search = search ?? "";
            ViewData["PageTitle"] = "Archive";

            return View(model);
        }

        // ============================================================
        // ITEMS: RESTORE
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RestoreItem(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            string sql = @"
                UPDATE items
                SET is_archived = 0,
                    archived_at = NULL
                WHERE id = @id;
            ";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();

            TempData["Success"] = "Item successfully restored.";
            return RedirectToAction("Index");
        }

      
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult HardDeleteItem(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();

            try
            {
               
                string delTanksSql = "DELETE FROM tanks WHERE item_id = @id;";
                using (var tcmd = new MySqlCommand(delTanksSql, conn, tx))
                {
                    tcmd.Parameters.AddWithValue("@id", id);
                    tcmd.ExecuteNonQuery();
                }

                // 2) Delete the item
                string sql = "DELETE FROM items WHERE id = @id;";
                using (var cmd = new MySqlCommand(sql, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }

                tx.Commit();
                TempData["Success"] = "Item and related tanks permanently deleted.";
            }
            catch (Exception ex)
            {
                tx.Rollback();
                TempData["Error"] = "Unable to hard delete item: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        // ============================================================
        // TANKS: RESTORE
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RestoreTank(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            string sql = @"
                UPDATE tanks
                SET is_archived = 0,
                    archived_at = NULL
                WHERE id = @id;
            ";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();

            TempData["Success"] = "Tank successfully restored.";
            return RedirectToAction("Index");
        }

        // ============================================================
        // TANKS: HARD DELETE
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult HardDeleteTank(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            string sql = "DELETE FROM tanks WHERE id = @id;";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();

            TempData["Success"] = "Tank permanently deleted.";
            return RedirectToAction("Index");
        }
    }
}
