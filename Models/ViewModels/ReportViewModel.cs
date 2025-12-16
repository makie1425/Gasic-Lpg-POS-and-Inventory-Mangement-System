using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
namespace GasicLPGMvc.Models.ViewModels
{
    public class ReportRow
    {
        public long Id { get; set; }           // DB id
        public string InvoiceNo { get; set; } = "";
        public DateTime DateTime { get; set; }
        public string Payment { get; set; } = "";
        public decimal TotalAmount { get; set; }
        public string? SerialNumber { get; set; }
         public long TransactionId { get; set; } 
    }

    public class ReportViewModel
    {
        // Filters
        public DateTime From { get; set; }
        public DateTime To { get; set; }

        // Dropdown filters (IDs) – for now visual lang muna
        public int? ItemIdFilter { get; set; }
        public int? BrandIdFilter { get; set; }
        public int? CategoryIdFilter { get; set; }

        // Dropdown options
        public List<SelectListItem> Items { get; set; } = new();
        public List<SelectListItem> Brands { get; set; } = new();
        public List<SelectListItem> Categories { get; set; } = new();

        // Optional
        public string PaymentFilter { get; set; } = "All";

        // List of report rows (transactions)
        public List<ReportRow> Rows { get; set; } = new();

        // Totals for range
        public decimal TotalSales { get; set; }
        public long TotalTransactions { get; set; }

        // Today's totals for Cashier Dashboard
        public decimal TodayTotalSales { get; set; }
        public long TodayTransactions { get; set; }

        // List of returned tanks
        public List<ReturnedTankReportRow> ReturnedTanks { get; set; } = new();
    }

    // Returned Tank report row for tracking returned tanks in the report
    public class ReturnedTankReportRow
    {
        public int TankId { get; set; }
        public required string SerialNumber { get; set; }
        public required string BrandName { get; set; }
        public DateTime ReturnDate { get; set; }
    }
}
