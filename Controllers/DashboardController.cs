using System;
using Microsoft.AspNetCore.Mvc;
using GasicLPGMvc.Filters;
using GasicLPGMvc.Services;
using GasicLPGMvc.Models.ViewModels;
using MySql.Data.MySqlClient;

namespace GasicLPGMvc.Controllers
{
    [AuthorizeRole("ADMIN")]
    public class DashboardController : Controller
    {
        private readonly DatabaseService _db;

        public DashboardController(DatabaseService db)
        {
            _db = db;
        }

        [HttpGet]
        public IActionResult Index(DateTime? from, DateTime? to)
        {
            var vm = new DashboardViewModel();

            // Default range: 1st day of current month up to today
            var today = DateTime.Today;
            vm.From = from ?? new DateTime(today.Year, today.Month, 1);
            vm.To   = to   ?? today;

            using var conn = _db.GetConnection();
            conn.Open();

            // =================================================
            // 1) RANGE SUMMARY: Total Sales & Total Transactions
            // =================================================
            string summarySql = @"
                SELECT
                    COALESCE(SUM(total_amount), 0) AS TotalSales,
                    COUNT(*) AS TxCount
                FROM transactions
                WHERE DATE(trans_date) BETWEEN @from AND @to;
            ";

            using (var cmd = new MySqlCommand(summarySql, conn))
            {
                cmd.Parameters.AddWithValue("@from", vm.From.Date);
                cmd.Parameters.AddWithValue("@to", vm.To.Date);

                using var r = cmd.ExecuteReader();
                if (r.Read())
                {
                    vm.TotalSales = r["TotalSales"] == DBNull.Value
                        ? 0m
                        : Convert.ToDecimal(r["TotalSales"]);

                    vm.TotalTransactions = r["TxCount"] == DBNull.Value
                        ? 0
                        : Convert.ToInt64(r["TxCount"]);
                }
            }

            // =================================================
            // 1b) SALES TREND DATA (LINE CHART)
            // =================================================
            string salesTrendSql = @"
                SELECT
                    DATE(trans_date) AS SaleDate,
                    COALESCE(SUM(total_amount), 0) AS DailyTotal
                FROM transactions
                WHERE DATE(trans_date) BETWEEN @from AND @to
                GROUP BY DATE(trans_date)
                ORDER BY DATE(trans_date);
            ";

            using (var cmd = new MySqlCommand(salesTrendSql, conn))
            {
                cmd.Parameters.AddWithValue("@from", vm.From.Date);
                cmd.Parameters.AddWithValue("@to", vm.To.Date);

                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    var d = Convert.ToDateTime(r["SaleDate"]);
                    var total = Convert.ToDecimal(r["DailyTotal"]);

                    vm.SalesLabels.Add(d.ToString("yyyy-MM-dd"));
                    vm.SalesData.Add(total);
                }
            }

            // =================================================
            // 2) TODAY SALES (separate card, independent of range)
            // =================================================
            string todaySql = @"
                SELECT COALESCE(SUM(total_amount), 0) AS TodaySales
                FROM transactions
                WHERE DATE(trans_date) = CURDATE();
            ";

            using (var cmd = new MySqlCommand(todaySql, conn))
            using (var r = cmd.ExecuteReader())
            {
                if (r.Read())
                {
                    vm.TodaySales = r["TodaySales"] == DBNull.Value
                        ? 0m
                        : Convert.ToDecimal(r["TodaySales"]);
                }
            }

            // =================================================
            // 3) RECENT TRANSACTIONS (filtered by range)
            // =================================================
            string recentSql = @"
                SELECT
                    t.invoice_no,
                    t.trans_date,
                    t.payment_method,
                    t.total_amount
                FROM transactions t
                WHERE DATE(t.trans_date) BETWEEN @from AND @to
                ORDER BY t.trans_date DESC
                LIMIT 10;
            ";

            using (var cmd = new MySqlCommand(recentSql, conn))
            {
                cmd.Parameters.AddWithValue("@from", vm.From.Date);
                cmd.Parameters.AddWithValue("@to", vm.To.Date);

                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    vm.RecentTransactions.Add(new DashboardTransactionRow
                    {
                        InvoiceNo   = r["invoice_no"].ToString() ?? "",
                        DateTime    = Convert.ToDateTime(r["trans_date"]),
                        Payment     = r["payment_method"].ToString() ?? "",
                        TotalAmount = Convert.ToDecimal(r["total_amount"])
                    });
                }
            }

            // =================================================
            // 4) TOP 5 PRODUCTS BY QTY (filtered by range)
            // =================================================
            string topSql = @"
                SELECT
                    ti.item_id,
                    i.item_name,
                    b.name AS brand_name,
                    SUM(ti.quantity)    AS TotalQty,
                    SUM(ti.line_total)  AS TotalSales
                FROM transaction_items ti
                JOIN transactions t ON t.id = ti.transaction_id
                JOIN items i        ON i.id = ti.item_id
                JOIN brands b       ON b.id = i.brand_id
                WHERE DATE(t.trans_date) BETWEEN @from AND @to
                GROUP BY ti.item_id, i.item_name, b.name
                ORDER BY TotalQty DESC
                LIMIT 5;
            ";

            using (var cmd = new MySqlCommand(topSql, conn))
            {
                cmd.Parameters.AddWithValue("@from", vm.From.Date);
                cmd.Parameters.AddWithValue("@to", vm.To.Date);

                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    var row = new DashboardTopProductRow
                    {
                        ItemId     = Convert.ToInt32(r["item_id"]),
                        ItemName   = r["item_name"].ToString() ?? "",
                        BrandName  = r["brand_name"].ToString() ?? "",
                        TotalQty   = Convert.ToInt32(r["TotalQty"]),
                        TotalSales = Convert.ToDecimal(r["TotalSales"])
                    };

                    vm.TopProducts.Add(row);

                    // Data for bar chart
                    vm.TopProductLabels.Add($"{row.ItemName} ({row.BrandName})");
                    vm.TopProductQtyData.Add(row.TotalQty);
                }
            }

            // =================================================
            // 5) LOW STOCK (current inventory, not by range)
            // =================================================
            const int lowStockThreshold = 5;

            string lowSql = @"
                SELECT
                    i.id,
                    i.item_name,
                    b.name AS brand_name,
                    i.stock,
                    i.selling_price
                FROM items i
                JOIN brands b ON b.id = i.brand_id
                WHERE i.stock <= @threshold
                ORDER BY i.stock ASC, i.item_name;
            ";

            using (var cmd = new MySqlCommand(lowSql, conn))
            {
                cmd.Parameters.AddWithValue("@threshold", lowStockThreshold);

                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    vm.LowStockItems.Add(new DashboardLowStockRow
                    {
                        ItemId       = Convert.ToInt32(r["id"]),
                        ItemName     = r["item_name"].ToString() ?? "",
                        BrandName    = r["brand_name"].ToString() ?? "",
                        Stock        = Convert.ToInt32(r["stock"]),
                        SellingPrice = Convert.ToDecimal(r["selling_price"])
                    });
                }
            }

            ViewData["PageTitle"] = "Dashboard";
            return View(vm);   // Views/Dashboard/Index.cshtml
        }
    }
}
