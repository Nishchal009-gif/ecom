using System.ComponentModel.DataAnnotations;
using AgroMart.Models;

namespace AgroMart.ViewModels
{
    public class LoginViewModel
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
    }

    public class RegisterViewModel
    {
        [Required, StringLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password), MinLength(6)]
        public string Password { get; set; } = string.Empty;

        [Compare("Password"), DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required]
        public UserRole Role { get; set; } = UserRole.Customer;

        public string? Phone { get; set; }
        public string? Address { get; set; }
    }

    public class ProductCreateViewModel
    {
        [Required, StringLength(200)]
        [Display(Name = "Product Name")]
        public string Name { get; set; } = string.Empty;

        [Required]
        public ProductCategory Category { get; set; }

        [Required]
        [Display(Name = "Date of Production")]
        public DateTime DateOfProduction { get; set; } = DateTime.Today;

        [Required, Range(0.01, 999999)]
        [Display(Name = "Price per KG (NPR)")]
        public decimal PricePerKg { get; set; }

        [Display(Name = "Place of Harvest")]
        public string? PlaceOfHarvest { get; set; }

        public string? Description { get; set; }

        [Range(0.01, 99999)]
        [Display(Name = "Stock (KG)")]
        public decimal StockKg { get; set; }

        [Display(Name = "Product Image")]
        public IFormFile? Image { get; set; }

        public string? ExistingImagePath { get; set; }
        public int? ProductId { get; set; }
    }

    public class ProductFilterViewModel
    {
        public string? Search { get; set; }
        public ProductCategory? Category { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public string? Freshness { get; set; } // "Fresh", "NearExpiry"
        public string? SortBy { get; set; }
        public List<Product> Products { get; set; } = new();
    }

    public class CheckoutViewModel
    {
        [Required]
        [Display(Name = "Shipping Address")]
        public string ShippingAddress { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Payment Method")]
        public string PaymentMethod { get; set; } = "EBanking";

        // E-Banking simulation fields
        [Display(Name = "Bank Account Number")]
        public string? BankAccount { get; set; }

        [Display(Name = "Account Holder Name")]
        public string? AccountHolderName { get; set; }

        [Display(Name = "Bank PIN")]
        [DataType(DataType.Password)]
        public string? BankPin { get; set; }

        public List<CartItem> CartItems { get; set; } = new();
        public decimal TotalAmount { get; set; }
    }

    public class FarmerDashboardViewModel
    {
        public int TotalProducts { get; set; }
        public int ActiveProducts { get; set; }
        public int ExpiredProducts { get; set; }
        public int NearExpiryProducts { get; set; }
        public List<Product> RecentProducts { get; set; } = new();
    }

    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalFarmers { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalProducts { get; set; }
        public int ActiveProducts { get; set; }
        public int ExpiredProducts { get; set; }
        public int TotalOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public List<User> RecentUsers { get; set; } = new();
        public List<Product> ExpiredProductsList { get; set; } = new();
    }

    public class PaymentViewModel
    {
        public int OrderId { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; } = "EBanking";
        public string? BankAccount { get; set; }
        public string? AccountHolderName { get; set; }
        public string? BankPin { get; set; }
    }
}
