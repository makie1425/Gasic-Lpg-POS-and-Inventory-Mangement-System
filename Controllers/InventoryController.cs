using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using GasicLPGMvc.Filters;
using GasicLPGMvc.Models.ViewModels;
using GasicLPGMvc.Services;

namespace GasicLPGMvc.Controllers
{
    [AuthorizeRole("ADMIN")]
    public class InventoryController : Controller
    {
        private readonly DatabaseService _db;
        private readonly IWebHostEnvironment _env;

        public InventoryController(DatabaseService db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        // --------------------------------------------------
        // INVENTORY LIST /Inventory/Index
        // --------------------------------------------------
        public IActionResult Index(string? search, string stockFilter = "all")
        {
            var items      = new List<ItemListItem>();
            var categories = new List<string>();
            var suppliers  = new List<SupplierListItem>();

            using var conn = _db.GetConnection();
            conn.Open();

            // Categories
            using (var cmdCat = new MySqlCommand("SELECT id, name FROM item_categories ORDER BY name;", conn))
            using (var rCat = cmdCat.ExecuteReader())
            {
                while (rCat.Read())
                {
                    categories.Add(rCat["name"].ToString() ?? "");
                }
            }

            // Suppliers
            using (var cmdSup = new MySqlCommand("SELECT id, supplier_name FROM suppliers ORDER BY supplier_name;", conn))
            using (var rSup = cmdSup.ExecuteReader())
            {
                while (rSup.Read())
                {
                    suppliers.Add(new SupplierListItem
                    {
                        Id           = Convert.ToInt32(rSup["id"]),
                        SupplierName = rSup["supplier_name"].ToString() ?? ""
                    });
                }
            }

            // Low / out of stock counts (exclude archived)
            int lowStockCount = 0, outOfStockCount = 0;
            using (var cmdCountLow = new MySqlCommand("SELECT COUNT(*) FROM items WHERE stock < 10 AND is_archived = 0;", conn))
            {
                lowStockCount = Convert.ToInt32(cmdCountLow.ExecuteScalar());
            }
            using (var cmdCountOut = new MySqlCommand("SELECT COUNT(*) FROM items WHERE stock = 0 AND is_archived = 0;", conn))
            {
                outOfStockCount = Convert.ToInt32(cmdCountOut.ExecuteScalar());
            }

            // Items + serial numbers
            string sql = @"
                SELECT 
                    i.id,
                    i.item_name,
                    b.name        AS brand_name,
                    i.item_type,
                    i.net_weight,
                    i.stock,
                    i.unit_price,
                    i.selling_price,
                    i.description,
                    i.supplier_id,
                    s.supplier_name,
                    i.photo_path,
                    i.archived_at,
                    i.is_archived,
                    (
                        SELECT GROUP_CONCAT(t.serial_number ORDER BY t.id SEPARATOR ',')
                        FROM tanks t
                        WHERE t.item_id = i.id
                    ) AS serials
                FROM items i
                LEFT JOIN brands    b ON b.id = i.brand_id
                LEFT JOIN suppliers s ON s.id = i.supplier_id
                WHERE 1 = 1
            ";

            if (stockFilter == "low")
                sql += " AND i.stock < 10 AND i.is_archived = 0";
            else if (stockFilter == "out")
                sql += " AND i.stock = 0 AND i.is_archived = 0";
            else if (stockFilter == "all")
                sql += " AND i.is_archived = 0";

            if (!string.IsNullOrWhiteSpace(search))
                sql += " AND (i.item_name LIKE @term OR b.name LIKE @term OR s.supplier_name LIKE @term OR i.item_type LIKE @term)";

            sql += " ORDER BY b.name;";

            using (var cmd = new MySqlCommand(sql, conn))
            {
                if (!string.IsNullOrWhiteSpace(search))
                    cmd.Parameters.AddWithValue("@term", "%" + search.Trim() + "%");

                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    // convert serials string -> List<string>
                    List<string>? serials = null;
                    if (r["serials"] != DBNull.Value)
                    {
                        serials = r["serials"]
                            .ToString()!
                            .Split(',', StringSplitOptions.RemoveEmptyEntries)
                            .Select(s => s.Trim())
                            .ToList();
                    }

                    items.Add(new ItemListItem
                    {
                        Id           = Convert.ToInt32(r["id"]),
                        ItemName     = r["item_name"].ToString() ?? "",
                        BrandName    = r["brand_name"].ToString() ?? "",
                        ItemType     = r["item_type"].ToString() ?? "",
                        NetWeight    = r["net_weight"]  == DBNull.Value ? null : (decimal?)Convert.ToDecimal(r["net_weight"]),
                        Stock        = Convert.ToInt32(r["stock"]),
                        UnitPrice    = r["unit_price"]  == DBNull.Value ? 0 : Convert.ToDecimal(r["unit_price"]),
                        SellingPrice = r["selling_price"] == DBNull.Value ? 0 : Convert.ToDecimal(r["selling_price"]),
                        Description  = r["description"] == DBNull.Value ? null : r["description"].ToString(),
                        SupplierId   = r["supplier_id"] == DBNull.Value ? null : (int?)Convert.ToInt32(r["supplier_id"]),
                        SupplierName = r["supplier_name"] == DBNull.Value ? null : r["supplier_name"].ToString(),
                        PhotoPath    = r["photo_path"]  == DBNull.Value ? null : r["photo_path"].ToString(),
                        ArchivedAt   = r["archived_at"] == DBNull.Value ? null : (DateTime?)Convert.ToDateTime(r["archived_at"]),
                        IsArchived   = Convert.ToBoolean(r["is_archived"]),
                        SerialNumbers = serials
                    });
                }
            }

            ViewBag.Search          = search ?? "";
            ViewBag.Categories      = categories;
            ViewBag.Suppliers       = suppliers;
            ViewBag.LowStockCount   = lowStockCount;
            ViewBag.OutOfStockCount = outOfStockCount;
            ViewBag.StockFilter     = stockFilter;

            var itemFormViewModel = new ItemFormViewModel();
            return View(new Tuple<List<ItemListItem>, ItemFormViewModel>(items, itemFormViewModel));
        }

        // --------------------------------------------------
        // ARCHIVE
        // --------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Archive(long? id)
        {
            if (id == null)
            {
                TempData["Error"] = "No item selected to archive.";
                return RedirectToAction("Index");
            }

            using (var conn = _db.GetConnection())
            {
                conn.Open();

                string sql = "UPDATE items SET is_archived = 1, archived_at = NOW() WHERE id = @id;";
                using (var cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id.Value);
                    cmd.ExecuteNonQuery();
                }

                TempData["Success"] = "Item moved to Archive.";
            }

            return RedirectToAction("Index");
        }

        // --------------------------------------------------
        // SAVE PRODUCT (INSERT / UPDATE) + PHOTO UPLOAD
        // --------------------------------------------------
[HttpPost]
[ValidateAntiForgeryToken]
public IActionResult Save(ItemFormViewModel model)
{
    // 1) Validate brand
    if (string.IsNullOrWhiteSpace(model.BrandName))
    {
        TempData["Error"] = "Brand is required.";
        TempData["OpenItemModal"] = true;
        return RedirectToAction("Index");
    }

    bool isLpg = model.ItemType?.ToUpper() == "LPG";
    var serialNumbers = new List<string>();

    // 2) Serial numbers logic (LPG only)
    if (isLpg)
    {
        var rawSerials = model.SerialNumbers?
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .ToList() ?? new List<string>();

        var internalDuplicates = rawSerials
            .GroupBy(s => s)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        if (internalDuplicates.Any())
        {
            TempData["Error"] = "Duplicate serial numbers in the form: " +
                                string.Join(", ", internalDuplicates);
            TempData["OpenItemModal"] = true;
            return RedirectToAction("Index");
        }

        serialNumbers = rawSerials;

        // Serial numbers of OTHER ITEMS only (exclude current item’s tanks)
        var serialsUsedInOtherItems = _db.GetAllSerialsExceptItem(model.Id);

        var dbDuplicates = serialNumbers
            .Where(s => serialsUsedInOtherItems.Contains(s))
            .ToList();

        if (dbDuplicates.Any())
        {
            TempData["Error"] = "These serial numbers already exist in the system: " +
                                string.Join(", ", dbDuplicates);
            TempData["OpenItemModal"] = true;
            return RedirectToAction("Index");
        }

            if (model.Stock < 0)
    {
        TempData["Error"] = "For LPG items, stock cannot be negative";
        TempData["OpenItemModal"] = true;
        return RedirectToAction("Index");
    }

        if (serialNumbers.Count != model.Stock)
        {
            TempData["Error"] =
                $"For LPG items, the number of serial numbers ({serialNumbers.Count}) must match the stock ({model.Stock}).";
            TempData["OpenItemModal"] = true;
            return RedirectToAction("Index");
        }
    }

    // 3) Photo upload
    string? photoPath = model.ExistingPhotoPath;

    if (model.Photo != null && model.Photo.Length > 0)
    {
        var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "items");
        if (!Directory.Exists(uploadsFolder))
        {
            Directory.CreateDirectory(uploadsFolder);
        }

        var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(model.Photo.FileName)}";
        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            model.Photo.CopyTo(stream);
        }

        // web path stored in DB
        photoPath = "/uploads/items/" + uniqueFileName;
    }

    // 4) Insert / update
    using (var conn = _db.GetConnection())
    {
        conn.Open();
        using (var tx = conn.BeginTransaction())
        {
            try
            {
                long itemId;
                int brandId;

                // 4.1 ensure brand exists
                using (var cmdBrand = new MySqlCommand(
                           "SELECT id FROM brands WHERE name = @brandName LIMIT 1;",
                           conn, tx))
                {
                    cmdBrand.Parameters.AddWithValue("@brandName", model.BrandName.Trim());
                    var result = cmdBrand.ExecuteScalar();

                    if (result != null && result != DBNull.Value)
                    {
                        brandId = Convert.ToInt32(result);
                    }
                    else
                    {
                        using (var cmdInsertBrand = new MySqlCommand(
                                   "INSERT INTO brands (name) VALUES (@brandName); SELECT LAST_INSERT_ID();",
                                   conn, tx))
                        {
                            cmdInsertBrand.Parameters.AddWithValue("@brandName", model.BrandName.Trim());
                            brandId = Convert.ToInt32(cmdInsertBrand.ExecuteScalar());
                        }
                    }
                }

                if (model.Id == null)
                {
                    // ============================
                    // INSERT NEW ITEM
                    // ============================
                    string sql = @"
                        INSERT INTO items
                            (brand_id, item_type, net_weight, stock, unit_price, selling_price, description, supplier_id, photo_path)
                        VALUES
                            (@brandId, @itemType, @netWeight, @stock, @unitPrice, @sellingPrice, @description, @supplierId, @photoPath);
                        SELECT LAST_INSERT_ID();
                    ";

                    using (var cmd = new MySqlCommand(sql, conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@brandId", brandId);
                        cmd.Parameters.AddWithValue("@itemType", model.ItemType);
                        cmd.Parameters.AddWithValue("@netWeight",
                            model.NetWeight.HasValue ? (object)model.NetWeight.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@stock", model.Stock);
                        cmd.Parameters.AddWithValue("@unitPrice", model.UnitPrice);
                        cmd.Parameters.AddWithValue("@sellingPrice", model.SellingPrice);
                        cmd.Parameters.AddWithValue("@description",
                            string.IsNullOrEmpty(model.Description) ? DBNull.Value : (object)model.Description);
                        cmd.Parameters.AddWithValue("@supplierId",
                            model.SupplierId.HasValue ? (object)model.SupplierId.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@photoPath",
                            string.IsNullOrEmpty(photoPath) ? DBNull.Value : (object)photoPath);

                        itemId = Convert.ToInt64(cmd.ExecuteScalar());
                    }

                    // Create tanks with supplier_id copied from item
                    if (isLpg && model.Stock > 0)
                    {
                        foreach (var serial in serialNumbers)
                        {
                            string insertSerial = @"
                                INSERT INTO tanks (item_id, serial_number, status, supplier_id, created_at)
                                VALUES (@itemId, @serial, 'IN_STOCK', @supplierId, NOW());";

                            using (var cmd = new MySqlCommand(insertSerial, conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@itemId", itemId);
                                cmd.Parameters.AddWithValue("@serial", serial);
                                cmd.Parameters.AddWithValue("@supplierId",
                                    model.SupplierId.HasValue ? (object)model.SupplierId.Value : DBNull.Value);
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }
                }
                else
                {
                    // ============================
                    // UPDATE EXISTING ITEM
                    // ============================
                    itemId = model.Id.Value;

                    string updateSql = @"
                        UPDATE items
                        SET brand_id      = @brandId,
                            item_type     = @itemType,
                            net_weight    = @netWeight,
                            stock         = @stock,
                            unit_price    = @unitPrice,
                            selling_price = @sellingPrice,
                            description   = @description,
                            supplier_id   = @supplierId,
                            photo_path    = @photoPath
                        WHERE id = @id;
                    ";

                    using (var cmd = new MySqlCommand(updateSql, conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", itemId);
                        cmd.Parameters.AddWithValue("@brandId", brandId);
                        cmd.Parameters.AddWithValue("@itemType", model.ItemType);
                        cmd.Parameters.AddWithValue("@netWeight",
                            model.NetWeight.HasValue ? (object)model.NetWeight.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@stock", model.Stock);
                        cmd.Parameters.AddWithValue("@unitPrice", model.UnitPrice);
                        cmd.Parameters.AddWithValue("@sellingPrice", model.SellingPrice);
                        cmd.Parameters.AddWithValue("@description",
                            string.IsNullOrEmpty(model.Description) ? DBNull.Value : (object)model.Description);
                        cmd.Parameters.AddWithValue("@supplierId",
                            model.SupplierId.HasValue ? (object)model.SupplierId.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@photoPath",
                            string.IsNullOrEmpty(photoPath) ? DBNull.Value : (object)photoPath);

                        cmd.ExecuteNonQuery();
                    }

                    // 🔁 Sync existing tanks' supplier with item supplier (no deletion)
                    if (model.SupplierId.HasValue)
                    {
                        string updateTanksSupplier = @"
                            UPDATE tanks
                            SET supplier_id = @supplierId
                            WHERE item_id = @itemId;
                        ";

                        using (var cmdUpdateTanks = new MySqlCommand(updateTanksSupplier, conn, tx))
                        {
                            cmdUpdateTanks.Parameters.AddWithValue("@supplierId", model.SupplierId.Value);
                            cmdUpdateTanks.Parameters.AddWithValue("@itemId", itemId);
                            cmdUpdateTanks.ExecuteNonQuery();
                        }
                    }

                    // ⚠️ We NO LONGER delete/recreate tanks here to avoid FK issues with return_logs
                    // If you ever need to change serials for existing tanks, do it via the Tanks page.
                }

                tx.Commit();
                TempData["Success"] = "Product saved successfully!";
            }
            catch (MySqlException ex) when (ex.Number == 1062)
            {
                tx.Rollback();
                TempData["Error"] = "One or more serial numbers already exist. Please enter unique serial numbers.";
                TempData["OpenItemModal"] = true;
            }
            catch (Exception ex)
            {
                tx.Rollback();
                TempData["Error"] = $"Error saving product: {ex.Message}";
                TempData["OpenItemModal"] = true;
            }
        }
    }

    return RedirectToAction("Index");
}

    }
}
