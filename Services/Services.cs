using System.Text.Json;
using AgroMart.Models;

namespace AgroMart.Services
{
    // ─── Session Cart Service ───
    public class CartService
    {
        private const string CartKey = "ShoppingCart";
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CartService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private ISession Session => _httpContextAccessor.HttpContext!.Session;

        public List<CartItem> GetCart()
        {
            var json = Session.GetString(CartKey);
            return json == null ? new List<CartItem>() : JsonSerializer.Deserialize<List<CartItem>>(json)!;
        }

        public void SaveCart(List<CartItem> cart)
        {
            Session.SetString(CartKey, JsonSerializer.Serialize(cart));
        }

        public void AddItem(Product product, decimal quantityKg)
        {
            var cart = GetCart();
            var existing = cart.FirstOrDefault(c => c.ProductId == product.Id);
            if (existing != null)
                existing.QuantityKg += quantityKg;
            else
                cart.Add(new CartItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    PricePerKg = product.EffectivePrice,
                    QuantityKg = quantityKg,
                    ImagePath = product.ImagePath
                });
            SaveCart(cart);
        }

        public void RemoveItem(int productId)
        {
            var cart = GetCart();
            cart.RemoveAll(c => c.ProductId == productId);
            SaveCart(cart);
        }

        public void UpdateQuantity(int productId, decimal qty)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductId == productId);
            if (item != null) item.QuantityKg = qty;
            SaveCart(cart);
        }

        public void ClearCart() => Session.Remove(CartKey);

        public int ItemCount => GetCart().Sum(c => (int)Math.Ceiling(c.QuantityKg));
        public decimal Total => GetCart().Sum(c => c.SubTotal);
    }

    // ─── Product Expiry Background Service ───
    public class ProductExpiryService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ProductExpiryService> _logger;

        public ProductExpiryService(IServiceScopeFactory scopeFactory, ILogger<ProductExpiryService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await ProcessExpiredProducts();
                await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
            }
        }

        private async Task ProcessExpiredProducts()
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AgroMart.Data.AppDbContext>();
                var expiredProducts = db.Products
                    .Where(p => p.IsActive && p.DateOfProduction < DateTime.UtcNow.AddDays(-2.5))
                    .ToList();

                foreach (var product in expiredProducts)
                    product.IsActive = false;

                if (expiredProducts.Any())
                {
                    await db.SaveChangesAsync();
                    _logger.LogInformation("Deactivated {Count} expired products.", expiredProducts.Count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing expired products.");
            }
        }
    }

    // ─── Payment Simulation Service ───
    public class PaymentService
    {
        public (bool Success, string TransactionId, string Message) ProcessPayment(string method, string? account, string? pin, decimal amount)
        {
            // Simulate bank validation
            if (method == "EBanking")
            {
                if (string.IsNullOrWhiteSpace(account) || account.Length < 10)
                    return (false, string.Empty, "Invalid bank account number.");
                if (string.IsNullOrWhiteSpace(pin) || pin.Length < 4)
                    return (false, string.Empty, "Invalid PIN.");
                // Simulate success (pin != "0000" means success)
                if (pin == "0000")
                    return (false, string.Empty, "Insufficient balance or wrong PIN.");
            }
            var txId = "TXN" + DateTime.UtcNow.Ticks.ToString()[^10..];
            return (true, txId, "Payment successful.");
        }
    }
}
