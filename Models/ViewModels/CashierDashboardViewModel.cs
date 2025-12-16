using System;

namespace GasicLPGMvc.Models.ViewModels
{
    public class CashierDashboardViewModel
    {
        // Summary stats
        public decimal TodaySales { get; set; }
        public int TodayTransactions { get; set; }
        public int ItemsSoldToday { get; set; }
        public int LowStockCount { get; set; }

        // For display only
        public DateTime TodayDate { get; set; } = DateTime.Today;
    }
}
