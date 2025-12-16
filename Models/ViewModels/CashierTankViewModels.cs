using System.Collections.Generic;

namespace GasicLPGMvc.Models.ViewModels
{
    public class CashierTankRow
    {
        public int Id { get; set; }
        public string SerialNumber { get; set; } = "";
        public string Status { get; set; } = "";
        public string ItemName { get; set; } = "";
        public string BrandName { get; set; } = "";
    }

    public class CashierTankListViewModel
    {
        public string? Search { get; set; }
        public string StatusFilter { get; set; } = "IN_STOCK";

        public List<CashierTankRow> Tanks { get; set; } = new();
    }
}
