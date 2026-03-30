using AgroMart.Data;
using AgroMart.Models;
using Microsoft.EntityFrameworkCore;

namespace AgroMart.Data
{
    /// <summary>
    /// Runtime seeder – runs after migrations to ensure demo users
    /// have correct BCrypt passwords (migration seeds use placeholder hashes).
    /// </summary>
    public static class DatabaseSeeder
    {
        public static async Task SeedAsync(AppDbContext db)
        {
            // Upsert demo users with correct password hashes
            var seeds = new[]
            {
                new { Email = "admin@agromart.com",    Password = "Admin@123",    Role = UserRole.Admin,    FullName = "Admin User",          Phone = "9800000001", Address = "Kathmandu, Nepal" },
                new { Email = "farmer@agromart.com",   Password = "Farmer@123",   Role = UserRole.Farmer,   FullName = "Ram Bahadur Farmer",  Phone = "9800000002", Address = "Chitwan, Nepal"   },
                new { Email = "customer@agromart.com", Password = "Customer@123", Role = UserRole.Customer, FullName = "Sita Customer",       Phone = "9800000003", Address = "Pokhara, Nepal"   },
            };

            foreach (var s in seeds)
            {
                var user = await db.Users.FirstOrDefaultAsync(u => u.Email == s.Email);
                if (user == null)
                {
                    db.Users.Add(new User
                    {
                        FullName    = s.FullName,
                        Email       = s.Email,
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword(s.Password),
                        Role        = s.Role,
                        Phone       = s.Phone,
                        Address     = s.Address,
                        IsActive    = true,
                        CreatedAt   = DateTime.UtcNow
                    });
                }
                else
                {
                    // Fix hash if it's a placeholder from migration seed
                    if (!user.PasswordHash.StartsWith("$2a$11$") ||
                        !BCrypt.Net.BCrypt.Verify(s.Password, user.PasswordHash))
                    {
                        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(s.Password);
                    }
                }
            }

            // Seed sample products if the farmer exists and has no products
            var farmer = await db.Users.FirstOrDefaultAsync(u => u.Email == "farmer@agromart.com");
            if (farmer != null && !await db.Products.AnyAsync(p => p.FarmerId == farmer.Id))
            {
                var now = DateTime.UtcNow;
                db.Products.AddRange(
                    new Product { Name = "Fresh Tomatoes",   Category = ProductCategory.Vegetables, DateOfProduction = now.AddHours(-6),  PricePerKg = 80,  PlaceOfHarvest = "Chitwan",       Description = "Farm-fresh red tomatoes, organically grown.", StockKg = 50,  FarmerId = farmer.Id, IsActive = true },
                    new Product { Name = "Alphonso Mangoes", Category = ProductCategory.Fruits,     DateOfProduction = now.AddHours(-10), PricePerKg = 250, PlaceOfHarvest = "Rupandehi",     Description = "Sweet and juicy Alphonso mangoes.",            StockKg = 30,  FarmerId = farmer.Id, IsActive = true },
                    new Product { Name = "Organic Milk",     Category = ProductCategory.Dairy,      DateOfProduction = now.AddHours(-4),  PricePerKg = 120, PlaceOfHarvest = "Kavrepalanchok", Description = "Fresh organic cow milk.",                     StockKg = 100, FarmerId = farmer.Id, IsActive = true },
                    new Product { Name = "Baby Spinach",     Category = ProductCategory.Vegetables, DateOfProduction = now.AddHours(-36), PricePerKg = 60,  PlaceOfHarvest = "Lalitpur",      Description = "Tender baby spinach leaves.",                  StockKg = 20,  FarmerId = farmer.Id, IsActive = true },
                    new Product { Name = "Desi Bananas",     Category = ProductCategory.Fruits,     DateOfProduction = now.AddHours(-2),  PricePerKg = 45,  PlaceOfHarvest = "Dhading",       Description = "Local variety sweet bananas.",                 StockKg = 80,  FarmerId = farmer.Id, IsActive = true },
                    new Product { Name = "Buffalo Ghee",     Category = ProductCategory.Dairy,      DateOfProduction = now.AddHours(-48), PricePerKg = 800, PlaceOfHarvest = "Mustang",       Description = "Pure clarified buffalo butter.",               StockKg = 10,  FarmerId = farmer.Id, IsActive = true }
                );
            }

            await db.SaveChangesAsync();
        }
    }
}
