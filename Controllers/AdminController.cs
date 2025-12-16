using System;
using Microsoft.AspNetCore.Mvc;
using GasicLPGMvc.Filters;
using GasicLPGMvc.Services;

namespace GasicLPGMvc.Controllers
{
    [AuthorizeRole("ADMIN")]
    public class AdminController : Controller
    {
        private readonly DatabaseService _db;

        public AdminController(DatabaseService db)
        {
            _db = db;
        }

        // ===================== ADMIN HOME =====================
        public IActionResult Index()
        {
       
            return RedirectToAction("Index", "Dashboard");
        }

        public IActionResult Dashboard(DateTime? from, DateTime? to)
        {
           
            return RedirectToAction("Index", "Dashboard", new { from, to });
        }

      
        public IActionResult Reports(
            DateTime? from,
            DateTime? to,
            int? itemId,
            int? brandId,
            int? categoryId)
        {
            return RedirectToAction(
                "Index",
                "Reports",
                new { from, to, itemId, brandId, categoryId }
            );
        }
    }
}
