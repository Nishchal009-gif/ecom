using AgroMart.Data;
using AgroMart.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgroMart.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _db;
        public HomeController(AppDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var featured = await _db.Products
                .Include(p => p.Farmer)
                .Where(p => p.IsActive && p.DateOfProduction > DateTime.UtcNow.AddDays(-2.5))
                .OrderByDescending(p => p.CreatedAt)
                .Take(8)
                .ToListAsync();
            return View(featured);
        }
    }
}
