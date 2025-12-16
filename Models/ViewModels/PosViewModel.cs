using System.Collections.Generic;

namespace GasicLPGMvc.Models.ViewModels
{
    // Product row shown in product list for POS
    public class PosProductRow
    {
        public int ItemId { get; set; }
        public string ItemName { get; set; } = "";
        public string BrandName { get; set; } = "";
        public string ItemType { get; set; } = "";
        public decimal? NetWeight { get; set; }
        public int Stock { get; set; }
        public decimal SellingPrice { get; set; }
        public string? PhotoPath { get; set; }
          public string Description { get; set; } = "";
    }

    // Row inside cart (binding from view)
    public class PosCartRow
    {
        public int ItemId { get; set; }
        public string ItemName { get; set; } = "";
        public string BrandName { get; set; } = "";
        public string ItemType { get; set; } = "";
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
         

        // CSV ng Tank IDs kapag LPG (ex: "5,8,9")
        public string? TankIdsCsv { get; set; }
    }

    // Main POS view model
    public class PosViewModel
    {
        public List<PosProductRow> Products { get; set; } = new();
        public List<PosCartRow>   Cart     { get; set; } = new();

        public decimal GrandTotal { get; set; }
        public decimal Cash       { get; set; }
        public decimal Change     { get; set; }

        public string PaymentMethod { get; set; } = "CASH";
    }
}
