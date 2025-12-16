using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using MySql.Data.MySqlClient;
using GasicLPGMvc.Filters;
using GasicLPGMvc.Services;
using GasicLPGMvc.Models.ViewModels;

namespace GasicLPGMvc.Controllers
{
    [AuthorizeRole("CASHIER")]   // Cashier lang dito
    public class CashierPosController : Controller
    {
        private readonly DatabaseService _db;

        public CashierPosController(DatabaseService db)
        {
            _db = db;
        }

        // --------------------------------------------------------------------
        // CASHIER POS SCREEN (same as Admin POS)
        // --------------------------------------------------------------------
        public IActionResult Index(string? search)
        {
            var vm = new PosViewModel();

            using var conn = _db.GetConnection();
            conn.Open();

            string sql = @"
                SELECT 
                    i.id            AS ItemId,
                    i.item_name     AS ItemName,
                    b.name          AS BrandName,
                    i.item_type     AS ItemType,
                    i.net_weight    AS NetWeight,
                    i.stock         AS Stock,
                    i.selling_price AS SellingPrice,
                    i.photo_path    AS PhotoPath,
                    COALESCE(i.description, '') AS Description
                FROM items i
                JOIN brands b ON b.id = i.brand_id
            ";

            if (!string.IsNullOrWhiteSpace(search))
            {
                sql += @" AND (
                              i.item_name  LIKE @term
                           OR b.name       LIKE @term
                           OR i.item_type  LIKE @term
                         ) ";
            }

            sql += " ORDER BY i.item_name;";

            using (var cmd = new MySqlCommand(sql, conn))
            {
                if (!string.IsNullOrWhiteSpace(search))
                    cmd.Parameters.AddWithValue("@term", "%" + search + "%");

                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    vm.Products.Add(new PosProductRow
                    {
                        ItemId       = Convert.ToInt32(r["ItemId"]),
                        ItemName     = r["ItemName"].ToString() ?? "",
                        BrandName    = r["BrandName"].ToString() ?? "",
                        ItemType     = r["ItemType"] == DBNull.Value ? "" : r["ItemType"].ToString()!,
                        NetWeight    = r["NetWeight"] == DBNull.Value ? null : Convert.ToDecimal(r["NetWeight"]),
                        Stock        = Convert.ToInt32(r["Stock"]),
                        SellingPrice = Convert.ToDecimal(r["SellingPrice"]),
                        PhotoPath    = r["PhotoPath"] == DBNull.Value ? null : r["PhotoPath"].ToString(),
                        Description  = r["Description"].ToString() ?? ""
                    });
                }
            }

            ViewBag.Search = search ?? "";
            return View(vm);   // ➜ Views/CashierPos/Index.cshtml
        }

        // --------------------------------------------------------------------
        // GET: /CashierPos/GetTanks?itemId=#
        // (Same as Admin POS GetTanks, but for CASHIER)
        // --------------------------------------------------------------------
        [HttpGet]
        public IActionResult GetTanks(int itemId)
        {
            var tanks = new List<object>();

            using var conn = _db.GetConnection();
            conn.Open();

            string sql = @"
                SELECT id, serial_number
                FROM tanks
                WHERE item_id = @itemId
                  AND status = 'IN_STOCK'
                ORDER BY serial_number;";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@itemId", itemId);

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                tanks.Add(new
                {
                    Id = Convert.ToInt32(r["id"]),
                    SerialNumber = r["serial_number"].ToString()
                });
            }

            return Json(tanks);
        }

        // --------------------------------------------------------------------
        // GET: /CashierPos/GetSoldTanks
        // --------------------------------------------------------------------
        [HttpGet]
        public IActionResult GetSoldTanks()
        {
            var tanks = new List<object>();

            using var conn = _db.GetConnection();
            conn.Open();

            string sql = @"
                SELECT id, serial_number
                FROM tanks
                WHERE status = 'SOLD'
                ORDER BY serial_number;";

            using var cmd = new MySqlCommand(sql, conn);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                tanks.Add(new
                {
                    Id = Convert.ToInt32(r["id"]),
                    SerialNumber = r["serial_number"].ToString()
                });
            }

            return Json(tanks);
        }

        public class ReturnTankRequest
        {
            public int TankId { get; set; }
        }

        // --------------------------------------------------------------------
        // POST: /CashierPos/ReturnTank
        // --------------------------------------------------------------------
        [HttpPost]
        public IActionResult ReturnTank([FromBody] ReturnTankRequest model)
        {
            if (model == null || model.TankId <= 0)
                return BadRequest(new { success = false, message = "Invalid tank id." });

            using var conn = _db.GetConnection();
            conn.Open();

            using var tx = conn.BeginTransaction();
            try
            {
                // 1) Update tank status to RETURNED
                string updateTankSql = @"
                    UPDATE tanks 
                    SET status = 'RETURNED', updated_at = NOW()
                    WHERE id = @id;";

                using (var cmd = new MySqlCommand(updateTankSql, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@id", model.TankId);
                    int rows = cmd.ExecuteNonQuery();
                    if (rows == 0)
                    {
                        tx.Rollback();
                        return NotFound(new { success = false, message = "Tank not found." });
                    }
                }

                // 2) Add back to item stock
                string updateStockSql = @"
                    UPDATE items i
                    JOIN tanks t ON t.item_id = i.id
                    SET i.stock = i.stock + 1
                    WHERE t.id = @id;";

                using (var cmd = new MySqlCommand(updateStockSql, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@id", model.TankId);
                    cmd.ExecuteNonQuery();
                }

                // 3) Insert into return_logs table
                string insertReturnedLogSql = @"
                    INSERT INTO return_logs (tank_id, return_date)
                    VALUES (@tank_id, NOW());";

                using (var cmd = new MySqlCommand(insertReturnedLogSql, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@tank_id", model.TankId);
                    cmd.ExecuteNonQuery();
                }

                tx.Commit();
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                tx.Rollback();
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // --------------------------------------------------------------------
        // CHECKOUT (CASHIER) – same LPG logic as Admin POS
        // --------------------------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Checkout(PosViewModel model)
        {
            if (model.Cart == null || !model.Cart.Any())
            {
                TempData["Error"] = "Cart is empty. Please add items first.";
                return RedirectToAction("Index");
            }

            if (model.GrandTotal <= 0)
            {
                TempData["Error"] = "Invalid total amount.";
                return RedirectToAction("Index");
            }

            if (model.Cash < model.GrandTotal)
            {
                TempData["Error"] = "Cash is not enough for this transaction.";
                return RedirectToAction("Index");
            }

            var cashierId = HttpContext.Session.GetInt32("UserId");
            if (cashierId == null)
            {
                TempData["Error"] = "Session expired. Please login again.";
                return RedirectToAction("Login", "Account");
            }

            using var conn = _db.GetConnection();
            conn.Open();

            int currentCashierId = cashierId.Value;
            using (var checkCmd = new MySqlCommand("SELECT COUNT(*) FROM users WHERE id = @id;", conn))
            {
                checkCmd.Parameters.AddWithValue("@id", currentCashierId);
                var count = Convert.ToInt32(checkCmd.ExecuteScalar() ?? 0);
                if (count == 0)
                {
                    TempData["Error"] = "Current user no longer exists in the Users list. Please login again or contact admin.";
                    return RedirectToAction("Index");
                }
            }

            using var tx = conn.BeginTransaction();

            try
            {
                decimal total  = model.Cart.Sum(c => c.LineTotal);
                decimal cash   = model.Cash;
                decimal change = cash - total;

                model.GrandTotal = total;
                model.Change     = change;

                string invoiceNo = "INV" + DateTime.Now.ToString("yyyyMMddHHmmss");
                const string paymentMethod = "CASH";

                string insertTrx = @"
                    INSERT INTO transactions
                        (invoice_no, trans_date, cashier_id, total_amount, payment_method, amount_tendered, change_amount)
                    VALUES
                        (@invoice_no, @trans_date, @cashier_id, @total_amount, @payment_method, @amount_tendered, @change_amount);
                    SELECT LAST_INSERT_ID();
                ";

                long trxId;
                using (var cmd = new MySqlCommand(insertTrx, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@invoice_no",   invoiceNo);
                    cmd.Parameters.AddWithValue("@trans_date",   DateTime.Now);
                    cmd.Parameters.AddWithValue("@cashier_id",   currentCashierId);
                    cmd.Parameters.AddWithValue("@total_amount", total);
                    cmd.Parameters.AddWithValue("@payment_method",  paymentMethod);
                    cmd.Parameters.AddWithValue("@amount_tendered", cash);
                    cmd.Parameters.AddWithValue("@change_amount",   change);

                    trxId = Convert.ToInt64(cmd.ExecuteScalar());
                }

                // --- LOOP CART LINES (with LPG tanks support) ---
                foreach (var line in model.Cart)
                {
                    if (line.Quantity <= 0)
                        throw new Exception("Quantity must be greater than zero for all items.");

                    // Parse Tank IDs kung meron (LPG)
                    var tankIds = new List<int>();
                    if (!string.IsNullOrWhiteSpace(line.TankIdsCsv))
                    {
                        tankIds = line.TankIdsCsv
                            .Split(',', StringSplitOptions.RemoveEmptyEntries)
                            .Select(x => int.Parse(x.Trim()))
                            .ToList();
                    }

                    bool hasTanks = tankIds.Any();

                    if (hasTanks)
                    {
                        if (tankIds.Count != line.Quantity)
                        {
                            throw new Exception($"Mismatch between quantity and selected cylinders for item {line.ItemName}.");
                        }

                        foreach (var tankId in tankIds)
                        {
                            string insertItem = @"
                                INSERT INTO transaction_items
                                    (transaction_id, item_id, tank_id, quantity, unit_price, line_total)
                                VALUES
                                    (@transaction_id, @item_id, @tank_id, @qty, @price, @line_total);
                            ";

                            using (var cmdItem = new MySqlCommand(insertItem, conn, tx))
                            {
                                cmdItem.Parameters.AddWithValue("@transaction_id", trxId);
                                cmdItem.Parameters.AddWithValue("@item_id", line.ItemId);
                                cmdItem.Parameters.AddWithValue("@tank_id", tankId);
                                cmdItem.Parameters.AddWithValue("@qty", 1);
                                cmdItem.Parameters.AddWithValue("@price", line.UnitPrice);
                                cmdItem.Parameters.AddWithValue("@line_total", line.UnitPrice);
                                cmdItem.ExecuteNonQuery();
                            }

                            string updateTank = @"
                                UPDATE tanks
                                SET status = 'SOLD'
                                WHERE id = @tank_id;
                            ";
                            using (var cmdTank = new MySqlCommand(updateTank, conn, tx))
                            {
                                cmdTank.Parameters.AddWithValue("@tank_id", tankId);
                                cmdTank.ExecuteNonQuery();
                            }
                        }

                        string updateStock = @"
                            UPDATE items
                            SET stock = stock - @qty
                            WHERE id = @item_id;
                        ";
                        using (var cmdStock = new MySqlCommand(updateStock, conn, tx))
                        {
                            cmdStock.Parameters.AddWithValue("@qty", line.Quantity);
                            cmdStock.Parameters.AddWithValue("@item_id", line.ItemId);
                            cmdStock.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        // Normal items
                        string insertItem = @"
                            INSERT INTO transaction_items
                                (transaction_id, item_id, tank_id, quantity, unit_price, line_total)
                            VALUES
                                (@transaction_id, @item_id, NULL, @qty, @price, @line_total);
                        ";

                        using (var cmdItem = new MySqlCommand(insertItem, conn, tx))
                        {
                            cmdItem.Parameters.AddWithValue("@transaction_id", trxId);
                            cmdItem.Parameters.AddWithValue("@item_id", line.ItemId);
                            cmdItem.Parameters.AddWithValue("@qty", line.Quantity);
                            cmdItem.Parameters.AddWithValue("@price", line.UnitPrice);
                            cmdItem.Parameters.AddWithValue("@line_total", line.LineTotal);
                            cmdItem.ExecuteNonQuery();
                        }

                        string updateStock = @"
                            UPDATE items
                            SET stock = stock - @qty
                            WHERE id = @item_id;
                        ";

                        using (var cmdStock = new MySqlCommand(updateStock, conn, tx))
                        {
                            cmdStock.Parameters.AddWithValue("@qty", line.Quantity);
                            cmdStock.Parameters.AddWithValue("@item_id", line.ItemId);
                            cmdStock.ExecuteNonQuery();
                        }
                    }
                }

                tx.Commit();
                TempData["Success"] = $"Transaction completed. Invoice: {invoiceNo}";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                tx.Rollback();
                TempData["Error"] = "Error saving transaction: " + ex.Message;
                return RedirectToAction("Index");
            }
        }
    }
}
