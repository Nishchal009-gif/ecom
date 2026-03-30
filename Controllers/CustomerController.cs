using AgroMart.Data;
using AgroMart.Filters;
using AgroMart.Models;
using AgroMart.Services;
using AgroMart.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgroMart.Controllers
{
    public class CustomerController : Controller
    {
        private readonly AppDbContext _db;
        private readonly CartService _cart;
        private readonly PaymentService _payment;

        public CustomerController(AppDbContext db, CartService cart, PaymentService payment)
        {
            _db = db; _cart = cart; _payment = payment;
        }

        private int? CurrentUserId => HttpContext.Session.GetInt32("UserId");

        // GET /Customer/Index - Browse products
        public async Task<IActionResult> Index(ProductFilterViewModel filter)
        {
            var query = _db.Products
                .Include(p => p.Farmer)
                .Where(p => p.IsActive)
                .AsQueryable();

            // Expiry filter - hide expired
            query = query.Where(p => p.DateOfProduction > DateTime.UtcNow.AddDays(-2.5));

            if (!string.IsNullOrEmpty(filter.Search))
                query = query.Where(p => p.Name.Contains(filter.Search) || p.PlaceOfHarvest!.Contains(filter.Search));

            if (filter.Category.HasValue)
                query = query.Where(p => p.Category == filter.Category.Value);

            if (filter.MinPrice.HasValue)
                query = query.Where(p => p.PricePerKg >= filter.MinPrice.Value);

            if (filter.MaxPrice.HasValue)
                query = query.Where(p => p.PricePerKg <= filter.MaxPrice.Value);

            var products = await query.ToListAsync();

            if (filter.Freshness == "Fresh")
                products = products.Where(p => !p.IsNearExpiry && !p.IsExpired).ToList();
            else if (filter.Freshness == "NearExpiry")
                products = products.Where(p => p.IsNearExpiry).ToList();

            products = filter.SortBy switch
            {
                "price_asc" => products.OrderBy(p => p.EffectivePrice).ToList(),
                "price_desc" => products.OrderByDescending(p => p.EffectivePrice).ToList(),
                "newest" => products.OrderByDescending(p => p.DateOfProduction).ToList(),
                _ => products.OrderByDescending(p => p.CreatedAt).ToList()
            };

            filter.Products = products;
            ViewBag.CartCount = _cart.ItemCount;
            return View(filter);
        }

        // GET /Customer/ProductDetail/5
        public async Task<IActionResult> ProductDetail(int id)
        {
            var product = await _db.Products.Include(p => p.Farmer).FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
            if (product == null || product.IsExpired) return NotFound();
            ViewBag.CartCount = _cart.ItemCount;
            return View(product);
        }

        // POST /Customer/AddToCart
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(int productId, decimal qty = 1)
        {
            var product = await _db.Products.FindAsync(productId);
            if (product == null || !product.IsActive || product.IsExpired)
            {
                TempData["Error"] = "Product unavailable.";
                return RedirectToAction("Index");
            }
            _cart.AddItem(product, qty);
            TempData["Success"] = $"{product.Name} added to cart!";
            return RedirectToAction("Index");
        }

        // GET /Customer/Cart
        public IActionResult Cart()
        {
            var items = _cart.GetCart();
            ViewBag.Total = _cart.Total;
            return View(items);
        }

        // POST /Customer/RemoveFromCart
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult RemoveFromCart(int productId)
        {
            _cart.RemoveItem(productId);
            return RedirectToAction("Cart");
        }

        // POST /Customer/UpdateCart
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult UpdateCart(int productId, decimal qty)
        {
            if (qty <= 0) _cart.RemoveItem(productId);
            else _cart.UpdateQuantity(productId, qty);
            return RedirectToAction("Cart");
        }

        // GET /Customer/Checkout
        [RequireAuth(UserRole.Customer)]
        public IActionResult Checkout()
        {
            var items = _cart.GetCart();
            if (!items.Any()) return RedirectToAction("Cart");

            var user = _db.Users.Find(CurrentUserId);
            var vm = new CheckoutViewModel
            {
                CartItems = items,
                TotalAmount = _cart.Total,
                ShippingAddress = user?.Address ?? ""
            };
            return View(vm);
        }

        // POST /Customer/PlaceOrder
        [HttpPost, ValidateAntiForgeryToken]
        [RequireAuth(UserRole.Customer)]
        public async Task<IActionResult> PlaceOrder(CheckoutViewModel model)
        {
            var cartItems = _cart.GetCart();
            if (!cartItems.Any()) return RedirectToAction("Cart");

            // Process payment simulation
            var (success, txId, message) = _payment.ProcessPayment(
                model.PaymentMethod, model.BankAccount, model.BankPin, _cart.Total);

            if (!success)
            {
                ModelState.AddModelError("", message);
                model.CartItems = cartItems;
                model.TotalAmount = _cart.Total;
                return View("Checkout", model);
            }

            // Create order
            var order = new Order
            {
                CustomerId = CurrentUserId!.Value,
                TotalAmount = _cart.Total,
                ShippingAddress = model.ShippingAddress,
                Status = OrderStatus.Confirmed
            };

            foreach (var item in cartItems)
            {
                order.OrderItems.Add(new OrderItem
                {
                    ProductId = item.ProductId,
                    QuantityKg = item.QuantityKg,
                    UnitPrice = item.PricePerKg
                });
            }

            _db.Orders.Add(order);
            await _db.SaveChangesAsync();

            // Record payment
            _db.Payments.Add(new Payment
            {
                OrderId = order.Id,
                Amount = _cart.Total,
                Status = PaymentStatus.Completed,
                TransactionId = txId,
                PaymentMethod = model.PaymentMethod,
                PaidAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();

            _cart.ClearCart();
            TempData["Success"] = $"Order placed! Transaction ID: {txId}";
            return RedirectToAction("OrderConfirmation", new { id = order.Id });
        }

        // GET /Customer/OrderConfirmation/5
        [RequireAuth(UserRole.Customer)]
        public async Task<IActionResult> OrderConfirmation(int id)
        {
            var order = await _db.Orders
                .Include(o => o.OrderItems).ThenInclude(oi => oi.Product)
                .Include(o => o.Payment)
                .FirstOrDefaultAsync(o => o.Id == id && o.CustomerId == CurrentUserId);
            if (order == null) return NotFound();
            return View(order);
        }

        // GET /Customer/OrderHistory
        [RequireAuth(UserRole.Customer)]
        public async Task<IActionResult> OrderHistory()
        {
            var orders = await _db.Orders
                .Include(o => o.OrderItems).ThenInclude(oi => oi.Product)
                .Include(o => o.Payment)
                .Where(o => o.CustomerId == CurrentUserId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();
            return View(orders);
        }
    }
}
