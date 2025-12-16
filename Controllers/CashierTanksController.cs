using System;
using Microsoft.AspNetCore.Mvc;
using GasicLPGMvc.Filters;
using GasicLPGMvc.Models.ViewModels;
using GasicLPGMvc.Services;
using MySql.Data.MySqlClient;

namespace GasicLPGMvc.Controllers
{
    [AuthorizeRole("CASHIER")]
    public class CashierTanksController : Controller
    {
        private readonly DatabaseService _db;

        public CashierTanksController(DatabaseService db)
        {
            _db = db;
        }

        // ============================
        // READ-ONLY LIST FOR CASHIER
        // ============================
        [HttpGet]
        public IActionResult Index(string? search, string? status)
        {
            // Reuse TankIndexViewModel para same look as Admin list
            var vm = new TankIndexViewModel
            {
                Search       = search,
                StatusFilter = string.IsNullOrWhiteSpace(status) ? "ALL" : status
            };

            using var conn = _db.GetConnection();
            conn.Open();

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
                WHERE t.is_archived = 0   -- hide archived tanks
            ";

            if (!string.IsNullOrWhiteSpace(search))
                tankSql += " AND (t.serial_number LIKE @term OR i.item_name LIKE @term OR b.name LIKE @term) ";

            if (!string.IsNullOrWhiteSpace(vm.StatusFilter) && vm.StatusFilter != "ALL")
                tankSql += " AND t.status = @status ";

            tankSql += " ORDER BY t.created_at DESC;";

            using (var cmd = new MySqlCommand(tankSql, conn))
            {
                if (!string.IsNullOrWhiteSpace(search))
                    cmd.Parameters.AddWithValue("@term", "%" + search + "%");

                if (!string.IsNullOrWhiteSpace(vm.StatusFilter) && vm.StatusFilter != "ALL")
                    cmd.Parameters.AddWithValue("@status", vm.StatusFilter);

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
                        DamageNotes = r["damage_notes"] == DBNull.Value 
                            ? null 
                            : r["damage_notes"].ToString(),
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
                        BatchNo = r["batch_no"] == DBNull.Value 
                            ? null 
                            : r["batch_no"].ToString(),
                        Remarks = r["remarks"] == DBNull.Value 
                            ? null 
                            : r["remarks"].ToString(),
                        ItemName = r["item_name"].ToString() ?? "",
                        ItemType = r["item_type"].ToString() ?? "",
                        BrandName = r["BrandName"].ToString() ?? "",
                        SupplierName = r["supplier_name"] == DBNull.Value
                            ? null
                            : r["supplier_name"].ToString()
                    });
                }
            }

            ViewData["Title"]     = "Cashier Tanks";
            ViewData["PageTitle"] = "Cashier Tanks / Cylinders";

            return View(vm);   // Views/CashierTanks/Index.cshtml
        }

        // ❌ No Add / Edit / Archive / UpdateStatus / Delete actions here
        // Cashier can ONLY view & filter.
    }
}
