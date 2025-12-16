using System;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using MySql.Data.MySqlClient;
using GasicLPGMvc.Filters;
using GasicLPGMvc.Services;
using GasicLPGMvc.Models.ViewModels;

namespace GasicLPGMvc.Controllers
{
    [AuthorizeRole("CASHIER")]
    public class CashierController : Controller
    {
        private readonly DatabaseService _db;

        public CashierController(DatabaseService db)
        {
            _db = db;
        }

        // Get current logged-in cashier id from session
        private int? GetCurrentUserId()
        {
            return HttpContext.Session.GetInt32("UserId");
        }

        // ----------------------------------------------------
        // CASHIER DASHBOARD  (with date range filter)
        // URL: /Cashier/Dashboard?from=yyyy-MM-dd&to=yyyy-MM-dd
        // ----------------------------------------------------
        [HttpGet]
        public IActionResult Dashboard(DateTime? from, DateTime? to)
        {
            var vm = new ReportViewModel();
            var cashierId = GetCurrentUserId();

            // Default range = today
            var today = DateTime.Today;
            vm.From = (from ?? today).Date;
            vm.To   = (to   ?? today).Date;

            using var conn = _db.GetConnection();
            conn.Open();

            // ================================
            // 1) TODAY TOTALS (this cashier)
            // ================================
            string todaySql = @"
                SELECT 
                    COALESCE(SUM(total_amount),0) AS TotalSales,
                    COUNT(*) AS TxCount
                FROM transactions
                WHERE DATE(trans_date) = CURDATE()
            ";

            if (cashierId != null)
            {
                todaySql += " AND cashier_id = @cid";
            }

            using (var cmdToday = new MySqlCommand(todaySql, conn))
            {
                if (cashierId != null)
                    cmdToday.Parameters.AddWithValue("@cid", cashierId.Value);

                using var r = cmdToday.ExecuteReader();
                if (r.Read())
                {
                    vm.TodayTotalSales   = r["TotalSales"] == DBNull.Value ? 0m : Convert.ToDecimal(r["TotalSales"]);
                    vm.TodayTransactions = r["TxCount"]     == DBNull.Value ? 0  : Convert.ToInt64(r["TxCount"]);
                }
            }

            // =========================================
            // 2) RANGE TOTALS (From–To, this cashier)
            // =========================================
            string rangeSql = @"
                SELECT
                    COALESCE(SUM(total_amount),0) AS TotalSales,
                    COUNT(*) AS TxCount
                FROM transactions
                WHERE DATE(trans_date) BETWEEN @from AND @to
            ";

            if (cashierId != null)
            {
                rangeSql += " AND cashier_id = @cid";
            }

            using (var cmdRange = new MySqlCommand(rangeSql, conn))
            {
                cmdRange.Parameters.AddWithValue("@from", vm.From);
                cmdRange.Parameters.AddWithValue("@to", vm.To);

                if (cashierId != null)
                    cmdRange.Parameters.AddWithValue("@cid", cashierId.Value);

                using var r2 = cmdRange.ExecuteReader();
                if (r2.Read())
                {
                    vm.TotalSales        = r2["TotalSales"] == DBNull.Value ? 0m : Convert.ToDecimal(r2["TotalSales"]);
                    vm.TotalTransactions = r2["TxCount"]     == DBNull.Value ? 0  : Convert.ToInt64(r2["TxCount"]);
                }
            }

            // =========================================
            // 3) RECEIPTS LIST (range + cashier filter)
            // =========================================
            vm.Rows.Clear();

            string rowsSql = @"
                SELECT 
                    t.id,
                    t.invoice_no,
                    t.trans_date,
                    t.payment_method,
                    t.total_amount
                FROM transactions t
                WHERE DATE(t.trans_date) BETWEEN @from AND @to
            ";

            if (cashierId != null)
            {
                rowsSql += " AND t.cashier_id = @cid";
            }

            rowsSql += " ORDER BY t.trans_date DESC;";

            using (var cmdRows = new MySqlCommand(rowsSql, conn))
            {
                cmdRows.Parameters.AddWithValue("@from", vm.From);
                cmdRows.Parameters.AddWithValue("@to", vm.To);

                if (cashierId != null)
                    cmdRows.Parameters.AddWithValue("@cid", cashierId.Value);

                using var r3 = cmdRows.ExecuteReader();
                while (r3.Read())
                {
                    vm.Rows.Add(new ReportRow
                    {
                        Id          = r3.GetInt64("id"),
                        InvoiceNo   = r3["invoice_no"].ToString() ?? "",
                        DateTime    = Convert.ToDateTime(r3["trans_date"]),
                        Payment     = r3["payment_method"].ToString() ?? "",
                        TotalAmount = Convert.ToDecimal(r3["total_amount"])
                    });
                }
            }

            ViewData["Title"]     = "Cashier Dashboard";
            ViewData["PageTitle"] = "Cashier Dashboard";
            return View(vm);      // Views/Cashier/Dashboard.cshtml
        }
    }
}
