using System;
using System.Collections.Generic;

namespace GasicLPGMvc.Models.ViewModels
{
    // Row for recent transactions table
    public class RecentTransactionRow
    {
        public string InvoiceNo { get; set; } = "";
        public DateTime Date { get; set; }
        public string Payment { get; set; } = "";
        public decimal TotalAmount { get; set; }
    }

    // Row for low stock items table
    public class LowStockRow
    {
        public string Item { get; set; } = "";
        public string Brand { get; set; } = "";
        public decimal NetWeightKg { get; set; }
        public int Stock { get; set; }
    }

    // Row for top 5 products table
    public class TopProductRow
    {
        public string Item { get; set; } = "";
        public string Brand { get; set; } = "";
        public int TotalQty { get; set; }
        public decimal TotalSales { get; set; }
    }

    public class AdminDashboardViewModel
    {
        // Header
        public string UserDisplay { get; set; } = "";

        // Date range (para sa filter)
        public DateTime From { get; set; }
        public DateTime To { get; set; }

        // ====== TODAY CARDS ======
        // Original field na ginagamit sa controller
        public decimal TotalSalesToday { get; set; }

        // Alias para sa view (Dashboard.cshtml) – parehong value lang
        public decimal TodayTotalSales
        {
            get => TotalSalesToday;
            set => TotalSalesToday = value;
        }

        // Bilang ng transactions today
        public long TodayTransactions { get; set; }

        public string TopBrandDisplay { get; set; } = "";
        public string BestProductDisplay { get; set; } = "";

        // ====== LISTS ======
        public List<RecentTransactionRow> RecentTransactions { get; set; } = new();

        // Ito ang gagamitin sa view (Model.LowStock)
        public List<LowStockRow> LowStock { get; set; } = new();

        // ALIAS para sa controller na gumagamit ng LowStockItems
        public List<LowStockRow> LowStockItems
        {
            get => LowStock;
            set => LowStock = value ?? new List<LowStockRow>();
        }

        public List<TopProductRow> TopProducts { get; set; } = new();

        // Total sales for selected date range
        public decimal RangeTotalSales { get; set; }
    }
}
