using AgroMart.Data;
using AgroMart.Filters;
using AgroMart.Models;
using AgroMart.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgroMart.Controllers
{
    [RequireAuth(UserRole.Farmer)]
    public class FarmerController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly IHttpContextAccessor _accessor;

        public FarmerController(AppDbContext db, IWebHostEnvironment env, IHttpContextAccessor accessor)
        {
            _db = db; _env = env; _accessor = accessor;
        }

        private int FarmerId => HttpContext.Session.GetInt32("UserId")!.Value;

        // GET /Farmer/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var products = await _db.Products.Where(p => p.FarmerId == FarmerId).ToListAsync();
            var vm = new FarmerDashboardViewModel
            {
                TotalProducts = products.Count,
                ActiveProducts = products.Count(p => p.IsActive && !p.IsExpired),
                ExpiredProducts = products.Count(p => p.IsExpired || !p.IsActive),
                NearExpiryProducts = products.Count(p => p.IsActive && p.IsNearExpiry),
                RecentProducts = products.OrderByDescending(p => p.CreatedAt).Take(5).ToList()
            };
            return View(vm);
        }

        // GET /Farmer/Products
        public async Task<IActionResult> Products()
        {
            var products = await _db.Products
                .Where(p => p.FarmerId == FarmerId)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
            return View(products);
        }

        // GET /Farmer/Create
        public IActionResult Create() => View(new ProductCreateViewModel { DateOfProduction = DateTime.Today });

        // POST /Farmer/Create
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductCreateViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            string? imagePath = null;
            if (model.Image != null)
                imagePath = await SaveImage(model.Image);

            var product = new Product
            {
                Name = model.Name,
                Category = model.Category,
                DateOfProduction = DateTime.SpecifyKind(model.DateOfProduction, DateTimeKind.Utc),
                PricePerKg = model.PricePerKg,
                PlaceOfHarvest = model.PlaceOfHarvest,
                Description = model.Description,
                StockKg = model.StockKg,
                ImagePath = imagePath,
                FarmerId = FarmerId
            };

            _db.Products.Add(product);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Product added successfully!";
            return RedirectToAction("Products");
        }

        // GET /Farmer/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _db.Products.FindAsync(id);
            if (product == null || product.FarmerId != FarmerId) return NotFound();

            var vm = new ProductCreateViewModel
            {
                ProductId = product.Id,
                Name = product.Name,
                Category = product.Category,
                DateOfProduction = product.DateOfProduction,
                PricePerKg = product.PricePerKg,
                PlaceOfHarvest = product.PlaceOfHarvest,
                Description = product.Description,
                StockKg = product.StockKg,
                ExistingImagePath = product.ImagePath
            };
            return View(vm);
        }

        // POST /Farmer/Edit/5
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductCreateViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var product = await _db.Products.FindAsync(id);
            if (product == null || product.FarmerId != FarmerId) return NotFound();

            product.Name = model.Name;
            product.Category = model.Category;
            product.DateOfProduction = DateTime.SpecifyKind(model.DateOfProduction, DateTimeKind.Utc);
            product.PricePerKg = model.PricePerKg;
            product.PlaceOfHarvest = model.PlaceOfHarvest;
            product.Description = model.Description;
            product.StockKg = model.StockKg;

            if (model.Image != null)
            {
                DeleteOldImage(product.ImagePath);
                product.ImagePath = await SaveImage(model.Image);
            }

            await _db.SaveChangesAsync();
            TempData["Success"] = "Product updated successfully!";
            return RedirectToAction("Products");
        }

        // POST /Farmer/Delete/5
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _db.Products.FindAsync(id);
            if (product == null || product.FarmerId != FarmerId) return NotFound();

            DeleteOldImage(product.ImagePath);
            _db.Products.Remove(product);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Product deleted.";
            return RedirectToAction("Products");
        }

        private async Task<string> SaveImage(IFormFile file)
        {
            var uploads = Path.Combine(_env.WebRootPath, "images", "products");
            Directory.CreateDirectory(uploads);
            var ext = Path.GetExtension(file.FileName);
            var fileName = $"{Guid.NewGuid()}{ext}";
            var path = Path.Combine(uploads, fileName);
            using var stream = new FileStream(path, FileMode.Create);
            await file.CopyToAsync(stream);
            return $"/images/products/{fileName}";
        }

        private void DeleteOldImage(string? path)
        {
            if (string.IsNullOrEmpty(path)) return;
            var full = Path.Combine(_env.WebRootPath, path.TrimStart('/'));
            if (System.IO.File.Exists(full))
                System.IO.File.Delete(full);
        }
    }
}
