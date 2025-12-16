using Microsoft.AspNetCore.Http;

namespace GasicLPGMvc.Models.ViewModels
{
    public class ItemFormViewModel
    {
        public int? Id { get; set; }

        public string BrandName { get; set; } = "";
        public string ItemType { get; set; } = "";
        public decimal? NetWeight { get; set; }
        public int Stock { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal SellingPrice { get; set; }
        public string? Description { get; set; }
        public int? SupplierId { get; set; }

        public IFormFile? Photo { get; set; }
        public string? ExistingPhotoPath { get; set; }

        // Serial numbers array (this will capture the serial numbers dynamically from the form)
        public string[]? SerialNumbers { get; set; }
    }
}
