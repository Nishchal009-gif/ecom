using AgroMart.Data;
using AgroMart.Filters;
using AgroMart.Models;
using AgroMart.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgroMart.Controllers
{
    [RequireAuth(UserRole.Admin)]
    public class AdminController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;

        public AdminController(AppDbContext db, IWebHostEnvironment env)
        {
            _db = db; _env = env;
        }

        // GET /Admin/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var allProducts = await _db.Products.ToListAsync();
            var vm = new AdminDashboardViewModel
            {
                TotalUsers = await _db.Users.CountAsync(u => u.Role != UserRole.Admin),
                TotalFarmers = await _db.Users.CountAsync(u => u.Role == UserRole.Farmer),
                TotalCustomers = await _db.Users.CountAsync(u => u.Role == UserRole.Customer),
                TotalProducts = allProducts.Count,
                ActiveProducts = allProducts.Count(p => p.IsActive && !p.IsExpired),
                ExpiredProducts = allProducts.Count(p => p.IsExpired),
                TotalOrders = await _db.Orders.CountAsync(),
                TotalRevenue = await _db.Payments.Where(p => p.Status == PaymentStatus.Completed).SumAsync(p => p.Amount),
                RecentUsers = await _db.Users.OrderByDescending(u => u.CreatedAt).Take(5).ToListAsync(),
                ExpiredProductsList = allProducts.Where(p => p.IsExpired).Take(10).ToList()
            };
            return View(vm);
        }

        // GET /Admin/Users
        public async Task<IActionResult> Users()
        {
            var users = await _db.Users.OrderByDescending(u => u.CreatedAt).ToListAsync();
            return View(users);
        }

        // POST /Admin/ToggleUser
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUser(int id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();
            user.IsActive = !user.IsActive;
            await _db.SaveChangesAsync();
            TempData["Success"] = $"User {(user.IsActive ? "activated" : "deactivated")}.";
            return RedirectToAction("Users");
        }

        // GET /Admin/Products
        public async Task<IActionResult> Products()
        {
            var products = await _db.Products
                .Include(p => p.Farmer)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
            return View(products);
        }

        // POST /Admin/DeleteProduct
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _db.Products.FindAsync(id);
            if (product == null) return NotFound();

            if (!string.IsNullOrEmpty(product.ImagePath))
            {
                var full = Path.Combine(_env.WebRootPath, product.ImagePath.TrimStart('/'));
                if (System.IO.File.Exists(full)) System.IO.File.Delete(full);
            }

            _db.Products.Remove(product);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Product deleted.";
            return RedirectToAction("Products");
        }

        // GET /Admin/Orders
        public async Task<IActionResult> Orders()
        {
            var orders = await _db.Orders
                .Include(o => o.Customer)
                .Include(o => o.Payment)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();
            return View(orders);
        }

        // POST /Admin/UpdateOrderStatus
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(int id, OrderStatus status)
        {
            var order = await _db.Orders.FindAsync(id);
            if (order == null) return NotFound();
            order.Status = status;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Order status updated.";
            return RedirectToAction("Orders");
        }
    }
}
