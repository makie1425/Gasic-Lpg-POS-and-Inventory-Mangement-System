using System;
using Microsoft.AspNetCore.Mvc;
using GasicLPGMvc.Filters;
using GasicLPGMvc.Models.ViewModels;
using GasicLPGMvc.Services;
using MySql.Data.MySqlClient;
using System.Collections.Generic;

namespace GasicLPGMvc.Controllers
{
    [AuthorizeRole("ADMIN")]
    public class TanksController : Controller
    {
        private readonly DatabaseService _db;

        public TanksController(DatabaseService db)
        {
            _db = db;
        }

        // ----------------------------------------------------
        // INDEX (LIST ACTIVE + FORM)
        // ----------------------------------------------------
        [HttpGet]
        public IActionResult Index(string? search, string? status)
        {
            var vm = new TankIndexViewModel
            {
                Search = search,
                StatusFilter = status
            };

            using var conn = _db.GetConnection();
            conn.Open();

            // 1) ITEMS DROPDOWN
            string itemsSql = @"
                SELECT i.id,
                       i.item_name,
                       i.net_weight,
                       i.item_type,
                       b.name AS BrandName
                FROM items i
                JOIN brands b ON b.id = i.brand_id
                ORDER BY b.name, i.item_name;
            ";

            using (var cmd = new MySqlCommand(itemsSql, conn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    var id = Convert.ToInt32(r["id"]);
                    var name = r["item_name"].ToString() ?? "";
                    var brand = r["BrandName"].ToString() ?? "";
                    var type = r["item_type"].ToString() ?? "";
                    string display = $"{brand} {name}";

                    if (r["net_weight"] != DBNull.Value)
                    {
                        var w = Convert.ToDecimal(r["net_weight"]);
                        display += $" {w:0.###}kg";
                    }

                    if (!string.IsNullOrWhiteSpace(type))
                        display += $" ({type})";

                    vm.Items.Add(new TankItemChoice
                    {
                        Id = id,
                        DisplayName = display
                    });
                }
            }

            // 2) SUPPLIERS DROPDOWN
            string suppSql = @"
                SELECT id, supplier_name
                FROM suppliers
                ORDER BY supplier_name;
            ";

            using (var cmd = new MySqlCommand(suppSql, conn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    vm.Suppliers.Add(new TankSupplierChoice
                    {
                        Id = Convert.ToInt32(r["id"]),
                        Name = r["supplier_name"].ToString() ?? ""
                    });
                }
            }

            // 3) TANK LIST (ACTIVE ONLY: is_archived = 0)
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
                    t.is_archived,
                    t.archived_at,
                    i.item_name,
                    i.item_type,
                    b.name AS BrandName,
                    s.supplier_name
                FROM tanks t
                JOIN items i ON i.id = t.item_id
                JOIN brands b ON b.id = i.brand_id
                LEFT JOIN suppliers s ON s.id = t.supplier_id
                WHERE t.is_archived = 0
            ";

            if (!string.IsNullOrWhiteSpace(search))
                tankSql += " AND (t.serial_number LIKE @term OR i.item_name LIKE @term OR b.name LIKE @term) ";

            if (!string.IsNullOrWhiteSpace(status) && status != "ALL")
                tankSql += " AND t.status = @status ";

            tankSql += " ORDER BY t.created_at DESC;";

            using (var cmd = new MySqlCommand(tankSql, conn))
            {
                if (!string.IsNullOrWhiteSpace(search))
                    cmd.Parameters.AddWithValue("@term", "%" + search + "%");

                if (!string.IsNullOrWhiteSpace(status) && status != "ALL")
                    cmd.Parameters.AddWithValue("@status", status);

                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    vm.Tanks.Add(new TankListItem
                    {
                        Id = Convert.ToInt32(r["id"]),
                        ItemId = Convert.ToInt32(r["item_id"]),
                        SerialNumber = r["serial_number"] == DBNull.Value
                            ? ""
                            : r["serial_number"].ToString() ?? "",
                        IsDamaged = Convert.ToBoolean(r["is_damaged"]),
                        DamageNotes = r["damage_notes"] == DBNull.Value ? null : r["damage_notes"].ToString(),
                        Status = r["status"].ToString() ?? "IN_STOCK",
                        NetWeight = r["net_weight"] == DBNull.Value
                            ? (decimal?)null
                            : Convert.ToDecimal(r["net_weight"]),
                        LastInspectionDate = r["last_inspection_date"] == DBNull.Value
                            ? (DateTime?)null
                            : Convert.ToDateTime(r["last_inspection_date"]),
                        ExpiryDate = r["expiry_date"] == DBNull.Value
                            ? (DateTime?)null
                            : Convert.ToDateTime(r["expiry_date"]),
                        SupplierId = r["supplier_id"] == DBNull.Value
                            ? (int?)null
                            : Convert.ToInt32(r["supplier_id"]),
                        BatchNo = r["batch_no"] == DBNull.Value ? null : r["batch_no"].ToString(),
                        Remarks = r["remarks"] == DBNull.Value ? null : r["remarks"].ToString(),
                        ItemName = r["item_name"].ToString() ?? "",
                        ItemType = r["item_type"].ToString() ?? "",
                        BrandName = r["BrandName"].ToString() ?? "",
                        SupplierName = r["supplier_name"] == DBNull.Value
                            ? null
                            : r["supplier_name"].ToString()
                    });
                }
            }

            return View(vm);
        }

        // ----------------------------------------------------
        // SAVE (CREATE / UPDATE)
        // ----------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Save(
            int? Id,
            int ItemId,
            string? SerialNumber,
            string Status,
            bool IsDamaged,
            string? DamageNotes,
            string? NetWeightText,
            DateTime? LastInspectionDate,
            DateTime? ExpiryDate,
            int? SupplierId,
            string? BatchNo,
            string? Remarks
        )
        {
            if (ItemId <= 0)
            {
                TempData["Error"] = "Please select an item.";
                return RedirectToAction("Index");
            }

            if (string.IsNullOrWhiteSpace(Status))
                Status = "IN_STOCK";

            // 🚫 RULE: Damaged tank cannot be usable (IN_STOCK)
            // If IsDamaged is checked, user CANNOT save as IN_STOCK.
            if (IsDamaged && Status == "IN_STOCK")
            {
                TempData["Error"] = "Damaged tanks cannot be marked as IN_STOCK. Change the status (e.g. SCRAP/RETURNED) or uncheck Damaged.";
                return RedirectToAction("Index");
            }

            decimal? netWeight = null;
            if (!string.IsNullOrWhiteSpace(NetWeightText) &&
                decimal.TryParse(NetWeightText, out var w))
            {
                netWeight = w;
            }

            using var conn = _db.GetConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();

            bool isNew = !Id.HasValue || Id.Value == 0;
            int oldItemId = ItemId;
            string oldStatus = "";

            if (!isNew)
            {
                string getOldSql = "SELECT item_id, status FROM tanks WHERE id = @id FOR UPDATE;";
                using var getCmd = new MySqlCommand(getOldSql, conn, tx);
                getCmd.Parameters.AddWithValue("@id", Id!.Value);

                using var r = getCmd.ExecuteReader();
                if (r.Read())
                {
                    oldItemId = Convert.ToInt32(r["item_id"]);
                    oldStatus = r["status"].ToString() ?? "";
                }
                r.Close();
            }

            try
            {
                if (isNew)
                {
                    string insertSql = @"
                        INSERT INTO tanks
                            (item_id, serial_number, is_damaged, damage_notes,
                             status, net_weight, last_inspection_date, expiry_date,
                             supplier_id, batch_no, remarks, created_at, is_archived, archived_at)
                        VALUES
                            (@item_id, @serial_number, @is_damaged, @damage_notes,
                             @status, @net_weight, @last_inspection_date, @expiry_date,
                             @supplier_id, @batch_no, @remarks, NOW(), 0, NULL);
                    ";

                    using var cmd = new MySqlCommand(insertSql, conn, tx);
                    cmd.Parameters.AddWithValue("@item_id", ItemId);

                    if (string.IsNullOrWhiteSpace(SerialNumber))
                        cmd.Parameters.AddWithValue("@serial_number", DBNull.Value);
                    else
                        cmd.Parameters.AddWithValue("@serial_number", SerialNumber.Trim());

                    cmd.Parameters.AddWithValue("@is_damaged", IsDamaged ? 1 : 0);
                    cmd.Parameters.AddWithValue("@damage_notes", (object?)DamageNotes ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@status", Status);
                    cmd.Parameters.AddWithValue("@net_weight", (object?)netWeight ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@last_inspection_date", (object?)LastInspectionDate ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@expiry_date", (object?)ExpiryDate ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@supplier_id", (object?)SupplierId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@batch_no", (object?)BatchNo ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@remarks", (object?)Remarks ?? DBNull.Value);
                    cmd.ExecuteNonQuery();

                    if (Status == "IN_STOCK")
                    {
                        string upd = "UPDATE items SET stock = stock + 1 WHERE id = @id;";
                        using var updCmd = new MySqlCommand(upd, conn, tx);
                        updCmd.Parameters.AddWithValue("@id", ItemId);
                        updCmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    TempData["Success"] = "Tank added successfully.";
                }
                else
                {
                    string updateSql = @"
                        UPDATE tanks
                        SET item_id              = @item_id,
                            serial_number        = @serial_number,
                            is_damaged           = @is_damaged,
                            damage_notes         = @damage_notes,
                            status               = @status,
                            net_weight           = @net_weight,
                            last_inspection_date = @last_inspection_date,
                            expiry_date          = @expiry_date,
                            supplier_id          = @supplier_id,
                            batch_no             = @batch_no,
                            remarks              = @remarks
                        WHERE id = @id;
                    ";

                    using var cmd = new MySqlCommand(updateSql, conn, tx);
                    cmd.Parameters.AddWithValue("@id", Id!.Value);
                    cmd.Parameters.AddWithValue("@item_id", ItemId);

                    if (string.IsNullOrWhiteSpace(SerialNumber))
                        cmd.Parameters.AddWithValue("@serial_number", DBNull.Value);
                    else
                        cmd.Parameters.AddWithValue("@serial_number", SerialNumber.Trim());

                    cmd.Parameters.AddWithValue("@is_damaged", IsDamaged ? 1 : 0);
                    cmd.Parameters.AddWithValue("@damage_notes", (object?)DamageNotes ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@status", Status);
                    cmd.Parameters.AddWithValue("@net_weight", (object?)netWeight ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@last_inspection_date", (object?)LastInspectionDate ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@expiry_date", (object?)ExpiryDate ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@supplier_id", (object?)SupplierId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@batch_no", (object?)BatchNo ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@remarks", (object?)Remarks ?? DBNull.Value);
                    cmd.ExecuteNonQuery();

                    // Adjust items.stock on status change
                    if (oldStatus == "IN_STOCK" && Status != "IN_STOCK")
                    {
                        string upd = "UPDATE items SET stock = stock - 1 WHERE id = @id;";
                        using var updCmd = new MySqlCommand(upd, conn, tx);
                        updCmd.Parameters.AddWithValue("@id", oldItemId);
                        updCmd.ExecuteNonQuery();
                    }
                    else if (oldStatus != "IN_STOCK" && Status == "IN_STOCK")
                    {
                        string upd = "UPDATE items SET stock = stock + 1 WHERE id = @id;";
                        using var updCmd = new MySqlCommand(upd, conn, tx);
                        updCmd.Parameters.AddWithValue("@id", ItemId);
                        updCmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    TempData["Success"] = "Tank updated successfully.";
                }
            }
            catch (MySqlException ex)
            {
                tx.Rollback();
                TempData["Error"] = "Error saving tank: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        // ----------------------------------------------------
        // (OPTIONAL) HARD DELETE directly from Index – not used by UI now
        // ----------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int Id)
        {
            if (Id <= 0)
            {
                TempData["Error"] = "Please select a tank to delete.";
                return RedirectToAction("Index");
            }

            using var conn = _db.GetConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();

            try
            {
                int itemId = 0;
                string status = "";

                string getSql = "SELECT item_id, status FROM tanks WHERE id = @id;";
                using (var getCmd = new MySqlCommand(getSql, conn, tx))
                {
                    getCmd.Parameters.AddWithValue("@id", Id);
                    using var r = getCmd.ExecuteReader();
                    if (r.Read())
                    {
                        itemId = Convert.ToInt32(r["item_id"]);
                        status = r["status"].ToString() ?? "";
                    }
                    else
                    {
                        r.Close();
                        tx.Rollback();
                        TempData["Error"] = "Tank not found.";
                        return RedirectToAction("Index");
                    }
                }

                string delSql = "DELETE FROM tanks WHERE id = @id;";
                using (var delCmd = new MySqlCommand(delSql, conn, tx))
                {
                    delCmd.Parameters.AddWithValue("@id", Id);
                    delCmd.ExecuteNonQuery();
                }

                if (status == "IN_STOCK")
                {
                    string upd = "UPDATE items SET stock = stock - 1 WHERE id = @id;";
                    using var updCmd = new MySqlCommand(upd, conn, tx);
                    updCmd.Parameters.AddWithValue("@id", itemId);
                    updCmd.ExecuteNonQuery();
                }

                tx.Commit();
                TempData["Success"] = "Tank deleted successfully.";
            }
            catch (MySqlException ex)
            {
                tx.Rollback();
                TempData["Error"] = "Unable to delete tank: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        // ----------------------------------------------------
        // ARCHIVE (SOFT DELETE)
        // ----------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Archive(int Id)
        {
            if (Id <= 0)
            {
                TempData["Error"] = "Please select a tank to archive.";
                return RedirectToAction("Index");
            }

            using var conn = _db.GetConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();

            try
            {
                int itemId = 0;
                string status = "";

                string getSql = "SELECT item_id, status FROM tanks WHERE id = @id;";
                using (var getCmd = new MySqlCommand(getSql, conn, tx))
                {
                    getCmd.Parameters.AddWithValue("@id", Id);
                    using var r = getCmd.ExecuteReader();
                    if (r.Read())
                    {
                        itemId = Convert.ToInt32(r["item_id"]);
                        status = r["status"].ToString() ?? "";
                    }
                    else
                    {
                        r.Close();
                        tx.Rollback();
                        TempData["Error"] = "Tank not found.";
                        return RedirectToAction("Index");
                    }
                }

                string updSql = @"
                    UPDATE tanks
                    SET is_archived = 1,
                        archived_at = NOW()
                    WHERE id = @id;
                ";

                using (var updCmd = new MySqlCommand(updSql, conn, tx))
                {
                    updCmd.Parameters.AddWithValue("@id", Id);
                    updCmd.ExecuteNonQuery();
                }

                if (status == "IN_STOCK")
                {
                    string updItem = "UPDATE items SET stock = stock - 1 WHERE id = @id;";
                    using var updItemCmd = new MySqlCommand(updItem, conn, tx);
                    updItemCmd.Parameters.AddWithValue("@id", itemId);
                    updItemCmd.ExecuteNonQuery();
                }

                tx.Commit();
                TempData["Success"] = "Tank moved to Archive.";
            }
            catch (MySqlException ex)
            {
                tx.Rollback();
                TempData["Error"] = "Unable to archive tank: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        // ----------------------------------------------------
        // ARCHIVE LIST
        // ----------------------------------------------------
        [HttpGet]
        public IActionResult ArchiveList(string? search, string? status)
        {
            var list = new List<TankListItem>();

            using var conn = _db.GetConnection();
            conn.Open();

            string sql = @"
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
                    t.is_archived,
                    t.archived_at,
                    i.item_name,
                    i.item_type,
                    b.name AS BrandName,
                    s.supplier_name
                FROM tanks t
                JOIN items i ON i.id = t.item_id
                JOIN brands b ON b.id = i.brand_id
                LEFT JOIN suppliers s ON s.id = t.supplier_id
                WHERE t.is_archived = 1
            ";

            if (!string.IsNullOrWhiteSpace(search))
                sql += " AND (t.serial_number LIKE @term OR i.item_name LIKE @term OR b.name LIKE @term) ";

            if (!string.IsNullOrWhiteSpace(status) && status != "ALL")
                sql += " AND t.status = @status ";

            sql += " ORDER BY t.archived_at DESC, t.id DESC;";

            using var cmd = new MySqlCommand(sql, conn);

            if (!string.IsNullOrWhiteSpace(search))
                cmd.Parameters.AddWithValue("@term", "%" + search + "%");

            if (!string.IsNullOrWhiteSpace(status) && status != "ALL")
                cmd.Parameters.AddWithValue("@status", status);

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new TankListItem
                {
                    Id = Convert.ToInt32(r["id"]),
                    ItemId = Convert.ToInt32(r["item_id"]),
                    SerialNumber = r["serial_number"] == DBNull.Value
                        ? ""
                        : r["serial_number"].ToString() ?? "",
                    IsDamaged = Convert.ToBoolean(r["is_damaged"]),
                    DamageNotes = r["damage_notes"] == DBNull.Value ? null : r["damage_notes"].ToString(),
                    Status = r["status"].ToString() ?? "IN_STOCK",
                    NetWeight = r["net_weight"] == DBNull.Value
                        ? (decimal?)null
                        : Convert.ToDecimal(r["net_weight"]),
                    LastInspectionDate = r["last_inspection_date"] == DBNull.Value
                        ? (DateTime?)null
                        : Convert.ToDateTime(r["last_inspection_date"]),
                    ExpiryDate = r["expiry_date"] == DBNull.Value
                        ? (DateTime?)null
                        : Convert.ToDateTime(r["expiry_date"]),
                    SupplierId = r["supplier_id"] == DBNull.Value
                        ? (int?)null
                        : Convert.ToInt32(r["supplier_id"]),
                    BatchNo = r["batch_no"] == DBNull.Value ? null : r["batch_no"].ToString(),
                    Remarks = r["remarks"] == DBNull.Value ? null : r["remarks"].ToString(),
                    ItemName = r["item_name"].ToString() ?? "",
                    ItemType = r["item_type"].ToString() ?? "",
                    BrandName = r["BrandName"].ToString() ?? "",
                    SupplierName = r["supplier_name"] == DBNull.Value
                        ? null
                        : r["supplier_name"].ToString(),
                    IsArchived = r["is_archived"] != DBNull.Value && Convert.ToBoolean(r["is_archived"]),
                    ArchivedAt = r["archived_at"] == DBNull.Value
                        ? (DateTime?)null
                        : Convert.ToDateTime(r["archived_at"])
                });
            }

            ViewBag.Search = search ?? "";
            ViewBag.Status = status ?? "ALL";

            return View(list);
        }

        // ----------------------------------------------------
        // RESTORE FROM ARCHIVE
        // ----------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Restore(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();

            try
            {
                int itemId = 0;
                string status = "";

                string getSql = "SELECT item_id, status FROM tanks WHERE id = @id;";
                using (var getCmd = new MySqlCommand(getSql, conn, tx))
                {
                    getCmd.Parameters.AddWithValue("@id", id);
                    using var r = getCmd.ExecuteReader();
                    if (r.Read())
                    {
                        itemId = Convert.ToInt32(r["item_id"]);
                        status = r["status"].ToString() ?? "";
                    }
                    else
                    {
                        r.Close();
                        tx.Rollback();
                        TempData["Error"] = "Tank not found.";
                        return RedirectToAction("ArchiveList");
                    }
                }

                string updSql = @"
                    UPDATE tanks
                    SET is_archived = 0,
                        archived_at = NULL
                    WHERE id = @id;
                ";
                using (var updCmd = new MySqlCommand(updSql, conn, tx))
                {
                    updCmd.Parameters.AddWithValue("@id", id);
                    updCmd.ExecuteNonQuery();
                }

                if (status == "IN_STOCK")
                {
                    string updItem = "UPDATE items SET stock = stock + 1 WHERE id = @id;";
                    using var updItemCmd = new MySqlCommand(updItem, conn, tx);
                    updItemCmd.Parameters.AddWithValue("@id", itemId);
                    updItemCmd.ExecuteNonQuery();
                }

                tx.Commit();
                TempData["Success"] = "Tank restored.";
            }
            catch (MySqlException ex)
            {
                tx.Rollback();
                TempData["Error"] = "Unable to restore tank: " + ex.Message;
            }

            return RedirectToAction("ArchiveList");
        }

        // ----------------------------------------------------
        // HARD DELETE FROM ARCHIVE
        // ----------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult HardDelete(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            try
            {
                string delSql = "DELETE FROM tanks WHERE id = @id;";
                using var cmd = new MySqlCommand(delSql, conn);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();

                TempData["Success"] = "Tank permanently deleted.";
            }
            catch (MySqlException ex)
            {
                TempData["Error"] = "Unable to delete tank: " + ex.Message;
            }

            return RedirectToAction("ArchiveList");
        }
    }
}
