using System;
using System.Collections.Generic;

namespace GasicLPGMvc.Models.ViewModels
{
    // ===================== ARCHIVED ITEMS =====================
    public class ArchiveItemViewModel
    {
        public int Id { get; set; }
        public string ItemName { get; set; } = "";
        public string BrandName { get; set; } = "";
        public string ItemType { get; set; } = "";
        public decimal? NetWeight { get; set; }
        public int Stock { get; set; }
        public decimal SellingPrice { get; set; }
        public DateTime? ArchivedAt { get; set; }
        public string? Description { get; set; }
    }

    // ===================== ARCHIVED TANKS =====================
    public class ArchiveTankViewModel
    {
        public int Id { get; set; }
        public int ItemId { get; set; }

        public string SerialNumber { get; set; } = "";
        public string ItemName { get; set; } = "";
        public string BrandName { get; set; } = "";
        public string ItemType { get; set; } = "";

        public decimal? NetWeight { get; set; }

        public string Status { get; set; } = "IN_STOCK";
        public bool IsDamaged { get; set; }
        public string? DamageNotes { get; set; }

        public string? SupplierName { get; set; }
        public DateTime? LastInspectionDate { get; set; }
        public DateTime? ExpiryDate { get; set; }

        public string? BatchNo { get; set; }
        public string? Remarks { get; set; }

        public DateTime? ArchivedAt { get; set; }
    }

    // ===================== PAGE VIEWMODEL =====================
    public class ArchiveIndexViewModel
    {
        public string? Search { get; set; }

        public List<ArchiveItemViewModel> Items { get; set; } = new();
        public List<ArchiveTankViewModel> Tanks { get; set; } = new();
    }
}
