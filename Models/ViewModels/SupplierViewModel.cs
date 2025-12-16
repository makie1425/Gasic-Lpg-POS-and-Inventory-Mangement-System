using System.Collections.Generic;

namespace GasicLPGMvc.Models.ViewModels
{
    // Ginagamit sa mga list (Inventory, Suppliers page, dropdowns, etc.)
    public class SupplierListItem
    {
        public int Id { get; set; }

        public string SupplierName { get; set; } = "";
        public string? ContactPerson { get; set; }
        public string? ContactNo { get; set; }
        public string? Address { get; set; }
        public string? Remarks { get; set; }
    }

    // Pang-create / edit form ng supplier (kung may Suppliers maintenance ka)
    public class SupplierEditViewModel
    {
        public int Id { get; set; }

        public string SupplierName { get; set; } = "";
        public string? ContactPerson { get; set; }
        public string? ContactNo { get; set; }
        public string? Address { get; set; }
        public string? Remarks { get; set; }
    }

    // Pang-index (list page) kung meron kang Suppliers view na may search
    public class SupplierIndexViewModel
    {
        public List<SupplierListItem> Suppliers { get; set; } = new();
        public string? Search { get; set; }
    }
}
