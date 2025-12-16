using System;
using System.Collections.Generic;
using System.Linq;

namespace GasicLPGMvc.Models.ViewModels
{
    public class ItemListItem
    {
        public int Id { get; set; }

        public string BrandName { get; set; } = "";
        public string ItemName { get; set; } = "";

        public decimal? NetWeight { get; set; }
        public int Stock { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal SellingPrice { get; set; }

        public string ItemType { get; set; } = "OTHERS"; // Default to "OTHERS"
        public string? Description { get; set; }
        public int? SupplierId { get; set; }
        public string? SupplierName { get; set; }

        // List of serial numbers for LPG products
        public List<string>? SerialNumbers { get; set; }

        // Helper so views / POS can easily get a CSV string
        public string SerialNumbersCsv =>
            SerialNumbers == null || SerialNumbers.Count == 0
                ? ""
                : string.Join(",", SerialNumbers);

        public string Status { get; set; } = "IN_STOCK";
        public bool IsDamaged { get; set; }
        public string? DamageNotes { get; set; }
        public DateTime? LastInspectionDate { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public string? BatchNo { get; set; }
        public string? Remarks { get; set; }

        public bool IsArchived { get; set; }
        public DateTime? ArchivedAt { get; set; }

        public string? PhotoPath { get; set; }
    }
}
