using System;
using System.Collections.Generic;

namespace GasicLPGMvc.Models.ViewModels
{
    public class TankListItem
    {
        public int Id { get; set; }

        public int ItemId { get; set; }

        // Basic info
        public string SerialNumber { get; set; } = "";
        public string ItemName { get; set; } = "";
        public string BrandName { get; set; } = "";
        public string ItemType { get; set; } = "";

        public decimal? NetWeight { get; set; }

        // Status / condition
        public string Status { get; set; } = "IN_STOCK";
        public bool IsDamaged { get; set; }
        public string? DamageNotes { get; set; }

        // Supplier
        public int? SupplierId { get; set; }
        public string? SupplierName { get; set; }

        // Dates
        public DateTime? LastInspectionDate { get; set; }
        public DateTime? ExpiryDate { get; set; }

        // Extra
        public string? BatchNo { get; set; }
        public string? Remarks { get; set; }

        // 🔸 Archive fields (used by TanksController.ArchiveList)
        public bool IsArchived { get; set; }          // from tanks.is_archived (if you want to map it)
        public DateTime? ArchivedAt { get; set; }     // from tanks.archived_at
    }

    public class TankItemChoice
    {
        public int Id { get; set; }
        public string DisplayName { get; set; } = "";
    }

    public class TankSupplierChoice
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
    }

    public class TankIndexViewModel
    {
        public List<TankListItem> Tanks { get; set; } = new();
        public List<TankItemChoice> Items { get; set; } = new();
        public List<TankSupplierChoice> Suppliers { get; set; } = new();

        public string? Search { get; set; }
        public string? StatusFilter { get; set; }

        public List<string> Statuses { get; set; } = new()
        {
            "ALL",
            "IN_STOCK",
            "SOLD",
            "RETURNED",
        };
    }

    // optional, just to avoid breaking old code
    public class TankEditViewModel
    {
        public int Id { get; set; }
        public int ItemId { get; set; }
        public string SerialNumber { get; set; } = "";
        public bool IsDamaged { get; set; }
        public string? DamageNotes { get; set; }
        public string Status { get; set; } = "IN_STOCK";
        public string? NetWeightText { get; set; }
        public DateTime? LastInspectionDate { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public int? SupplierId { get; set; }
        public string? BatchNo { get; set; }
        public string? Remarks { get; set; }

        public List<TankItemChoice> Items { get; set; } = new();
        public List<TankSupplierChoice> Suppliers { get; set; } = new();
        public List<string> Statuses { get; set; } = new()
        {
            "IN_STOCK",
            "SOLD",
            "RETURNED",

        };
    }
}
