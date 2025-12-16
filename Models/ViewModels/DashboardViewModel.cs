using System;
using System.Collections.Generic;

namespace GasicLPGMvc.Models.ViewModels
{
    public class DashboardTransactionRow
    {
        public string InvoiceNo { get; set; } = "";
        public DateTime DateTime { get; set; }
        public string Payment { get; set; } = "";
        public decimal TotalAmount { get; set; }
    }

    public class DashboardTopProductRow
    {
        public int ItemId { get; set; }
        public string ItemName { get; set; } = "";
        public string BrandName { get; set; } = "";
        public int TotalQty { get; set; }
        public decimal TotalSales { get; set; }
    }

    public class DashboardLowStockRow
    {
        public int ItemId { get; set; }
        public string ItemName { get; set; } = "";
        public string BrandName { get; set; } = "";
        public int Stock { get; set; }
        public decimal SellingPrice { get; set; }
    }

    public class DashboardViewModel
    {
        // ===== DATE RANGE (FILTER) =====
        public DateTime From { get; set; }
        public DateTime To { get; set; }

        // ===== SUMMARY CARDS =====
        public decimal TodaySales { get; set; }

        // bagong card: bilang ng transactions today
        public int TodayTransactions { get; set; }

        // total sales sa buong range (ginagamit sa "Range total")
        public decimal RangeTotalSales { get; set; }

        // old props – puwede mo pa ring gamitin sa ibang views kung meron
        public decimal TotalSales { get; set; }          // total sales sa range (old)
        public long TotalTransactions { get; set; }      // tx count sa range (old)

        // total items in stock (for "Items In Stock" card)
        public int TotalItemsInStock { get; set; }

        // ===== TABLES =====
        public List<DashboardTransactionRow> RecentTransactions { get; set; } = new();
        public List<DashboardTopProductRow> TopProducts { get; set; } = new();
        public List<DashboardLowStockRow> LowStockItems { get; set; } = new();

        // ===== CHART DATA =====
        // Line chart: sales per day
        public List<string> SalesLabels { get; set; } = new();   // e.g. "2025-12-01"
        public List<decimal> SalesData { get; set; } = new();    // daily totals

        // 👉 alias para sa cshtml mo na gumagamit ng SalesAmounts
        public List<decimal> SalesAmounts => SalesData;

        // Bar chart: Top 5 products by qty (kung gagamitin mo pa later)
        public List<string> TopProductLabels { get; set; } = new();  // "Gasul 11kg (Petron)"
        public List<int> TopProductQtyData { get; set; } = new();    // quantities
    }
}
