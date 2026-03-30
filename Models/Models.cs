using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AgroMart.Models
{
    public enum UserRole { Admin, Farmer, Customer }
    public enum ProductCategory { Fruits, Vegetables, Dairy }
    public enum OrderStatus { Pending, Confirmed, Shipped, Delivered, Cancelled }
    public enum PaymentStatus { Pending, Completed, Failed, Refunded }

    // ───────────────────────── User ─────────────────────────
    public class User
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(200)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        public UserRole Role { get; set; }

        [StringLength(20)]
        public string? Phone { get; set; }

        [StringLength(300)]
        public string? Address { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;

        public ICollection<Product> Products { get; set; } = new List<Product>();
        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }

    // ───────────────────────── Product ─────────────────────────
    public class Product
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string Name { get; set; } = string.Empty;

        public ProductCategory Category { get; set; }

        [Required]
        public DateTime DateOfProduction { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        [Range(0.01, 999999)]
        public decimal PricePerKg { get; set; }

        [StringLength(200)]
        public string? PlaceOfHarvest { get; set; }

        public string? ImagePath { get; set; }

        [StringLength(1000)]
        public string? Description { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal StockKg { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int FarmerId { get; set; }
        public User Farmer { get; set; } = null!;

        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

        // ─── Computed helpers ───
        [NotMapped]
        public double AgeInDays => (DateTime.UtcNow - DateOfProduction).TotalDays;

        [NotMapped]
        public bool IsExpired => AgeInDays > 2.5;

        [NotMapped]
        public bool IsNearExpiry => AgeInDays > 1.5 && !IsExpired;

        [NotMapped]
        public decimal EffectivePrice => IsNearExpiry ? Math.Round(PricePerKg * 0.70m, 2) : PricePerKg;

        [NotMapped]
        public string FreshnessTag => IsExpired ? "Expired" : IsNearExpiry ? "Near Expiry" : "Fresh";
    }

    // ───────────────────────── Order ─────────────────────────
    public class Order
    {
        public int Id { get; set; }

        public int CustomerId { get; set; }
        public User Customer { get; set; } = null!;

        public DateTime OrderDate { get; set; } = DateTime.UtcNow;
        public OrderStatus Status { get; set; } = OrderStatus.Pending;

        [Column(TypeName = "decimal(10,2)")]
        public decimal TotalAmount { get; set; }

        [StringLength(500)]
        public string? ShippingAddress { get; set; }

        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
        public Payment? Payment { get; set; }
    }

    // ───────────────────────── OrderItem ─────────────────────────
    public class OrderItem
    {
        public int Id { get; set; }

        public int OrderId { get; set; }
        public Order Order { get; set; } = null!;

        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;

        [Column(TypeName = "decimal(10,2)")]
        public decimal QuantityKg { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal UnitPrice { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal SubTotal => QuantityKg * UnitPrice;
    }

    // ───────────────────────── Payment ─────────────────────────
    public class Payment
    {
        public int Id { get; set; }

        public int OrderId { get; set; }
        public Order Order { get; set; } = null!;

        [Column(TypeName = "decimal(10,2)")]
        public decimal Amount { get; set; }

        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

        [StringLength(100)]
        public string? TransactionId { get; set; }

        [StringLength(50)]
        public string? PaymentMethod { get; set; }

        public DateTime? PaidAt { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    // ───────────────────────── Cart (session-based) ─────────────────────────
    public class CartItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal PricePerKg { get; set; }
        public decimal QuantityKg { get; set; }
        public string? ImagePath { get; set; }
        public decimal SubTotal => Math.Round(PricePerKg * QuantityKg, 2);
    }
}
