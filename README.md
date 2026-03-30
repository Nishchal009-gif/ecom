# 🌿 AgroMart — Agricultural E-Commerce Platform

A full-featured ASP.NET Core 8 MVC application for buying and selling fresh agricultural produce with role-based access, automatic product expiry logic, cart/checkout, and a simulated e-banking payment system.

---

## 📁 Project Structure

```
AgroMart/
├── Controllers/
│   ├── AccountController.cs      # Login, Register, Logout
│   ├── AdminController.cs        # Admin dashboard, users, products, orders
│   ├── CustomerController.cs     # Shop, cart, checkout, orders
│   ├── FarmerController.cs       # Product CRUD, farmer dashboard
│   └── HomeController.cs         # Landing page
├── Data/
│   ├── AppDbContext.cs            # EF Core DbContext + relationship config
│   └── DatabaseSeeder.cs         # Runtime seed (BCrypt hashes, sample products)
├── Filters/
│   └── RequireAuthAttribute.cs   # Custom role-based auth filter
├── Migrations/
│   ├── 20240101000000_InitialCreate.cs   # Schema migration
│   └── AppDbContextModelSnapshot.cs     # EF Core snapshot
├── Models/
│   └── Models.cs                 # User, Product, Order, OrderItem, Payment, CartItem
├── Services/
│   └── Services.cs               # CartService, ProductExpiryService, PaymentService
├── ViewModels/
│   └── ViewModels.cs             # LoginVM, RegisterVM, ProductCreateVM, etc.
├── Views/
│   ├── Account/                  # Login, Register, AccessDenied
│   ├── Admin/                    # Dashboard, Users, Products, Orders
│   ├── Customer/                 # Shop, ProductDetail, Cart, Checkout, Orders
│   ├── Farmer/                   # Dashboard, Products, Create/Edit
│   ├── Home/                     # Landing page
│   └── Shared/                   # _Layout.cshtml
├── wwwroot/
│   ├── css/site.css              # Custom organic green UI
│   ├── js/site.js                # Quantity steppers, payment toggle, image preview
│   └── images/products/          # Uploaded product images
├── appsettings.json              # DB connection string
└── Program.cs                    # App bootstrap, DI, middleware
```

---

## ⚙️ Prerequisites

| Tool | Version |
|------|---------|
| .NET SDK | 8.0+ |
| SQL Server | 2019+ / LocalDB / Express |
| Visual Studio | 2022+ (or VS Code + C# extension) |

---

## 🚀 Quick Start

### 1. Clone / Extract the Project

```bash
cd AgroMart
```

### 2. Configure the Database Connection

Edit `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=AgroMartDb;Trusted_Connection=True;TrustServerCertificate=True"
  }
}
```

**For SQL Server Express:**
```
Server=.\\SQLEXPRESS;Database=AgroMartDb;Trusted_Connection=True;TrustServerCertificate=True
```

**For SQL Server with credentials:**
```
Server=YOUR_SERVER;Database=AgroMartDb;User Id=sa;Password=YOUR_PASSWORD;TrustServerCertificate=True
```

### 3. Restore NuGet Packages

```bash
dotnet restore
```

### 4. Apply Migrations & Seed Database

The app **automatically runs migrations and seeds data on first launch** via `Program.cs`. No manual EF commands are needed.

If you prefer to run manually:
```bash
dotnet ef database update
```

### 5. Run the Application

```bash
dotnet run
```

Then open: **https://localhost:5001** (or the port shown in the console)

---

## 🔑 Demo Login Credentials

| Role | Email | Password |
|------|-------|----------|
| 👑 Admin | admin@agromart.com | Admin@123 |
| 🌾 Farmer | farmer@agromart.com | Farmer@123 |
| 🛒 Customer | customer@agromart.com | Customer@123 |

---

## 👤 Role Capabilities

### 🛒 Customer
- Browse and filter products by category, price, freshness
- View product details (image, price, harvest location, farmer info)
- Add to cart, update quantities, remove items
- Checkout with simulated E-Banking or Cash on Delivery
- View order history with payment transaction IDs

### 🌾 Farmer
- Dashboard with product stats (total / active / near-expiry / expired)
- Add products with image upload
- Edit and delete own products
- See automatic freshness tags and discount calculations

### 👑 Admin
- Dashboard: total users, products, orders, revenue
- View, activate/deactivate any user
- View and delete any product
- Monitor expired products
- Update order status (Pending → Confirmed → Shipped → Delivered)

---

## 🍃 Product Freshness Logic

| Age | Status | Price | Visibility |
|-----|--------|-------|------------|
| 0 – 1.5 days | ✅ Fresh | Full price | Visible |
| 1.5 – 2.5 days | ⚡ Near Expiry | **-30% discount** | Visible |
| > 2.5 days | ❌ Expired | — | **Hidden from shop** |

- The **`ProductExpiryService`** background service runs every 30 minutes and auto-deactivates expired products.
- Freshness is also checked **at query time** (defense-in-depth).
- Computed properties (`IsExpired`, `IsNearExpiry`, `EffectivePrice`) are on the `Product` model as `[NotMapped]` fields.

---

## 💳 Payment Simulation

The E-Banking gateway is a simulation — no real bank API is called.

| Input | Behaviour |
|-------|-----------|
| Any account ≥10 digits + any PIN except `0000` | ✅ Payment succeeds, transaction ID generated |
| PIN = `0000` | ❌ Payment fails ("Insufficient balance") |
| Account < 10 digits | ❌ Validation error |

A unique transaction ID (`TXN` + timestamp) is generated for each successful payment and stored in the `Payments` table.

---

## 🗄️ Database Schema

```
Users           – Id, FullName, Email, PasswordHash, Role, Phone, Address, CreatedAt, IsActive
Products        – Id, Name, Category, DateOfProduction, PricePerKg, PlaceOfHarvest, ImagePath,
                  Description, StockKg, IsActive, CreatedAt, FarmerId (FK→Users)
Orders          – Id, CustomerId (FK→Users), OrderDate, Status, TotalAmount, ShippingAddress
OrderItems      – Id, OrderId (FK→Orders), ProductId (FK→Products), QuantityKg, UnitPrice
Payments        – Id, OrderId (FK→Orders, 1:1), Amount, Status, TransactionId, PaymentMethod, PaidAt
```

---

## 🔒 Security Features

| Feature | Implementation |
|---------|---------------|
| Password hashing | BCrypt.Net-Next (work factor 11) |
| Session-based auth | `ISession` with `RequireAuth` filter attribute |
| Anti-forgery tokens | `[ValidateAntiForgeryToken]` on all POST actions |
| Input validation | DataAnnotations + model validation |
| SQL injection prevention | Entity Framework parameterised queries only |
| Role enforcement | Custom `RequireAuthAttribute` checked before every action |

---

## 🖼️ Image Uploads

- Stored at `wwwroot/images/products/` with a GUID filename
- Referenced by relative URL path in the database
- Old images are deleted when a product is updated or deleted
- Accepted types: JPG, PNG, WEBP (enforced by `accept` attribute)

---

## 🧩 Key Technical Patterns

- **Code-First EF Core** with fluent relationship configuration
- **Background Service** (`IHostedService`) for expiry processing
- **Session-based cart** serialised as JSON in `ISession`
- **Custom authorization filter** (no ASP.NET Identity dependency)
- **ViewModel separation** – controllers never pass raw models to views
- **Dependency Injection** for all services, DbContext, IHttpContextAccessor

---

## 🔧 Common Development Commands

```bash
# Scaffold a new migration after model changes
dotnet ef migrations add MigrationName

# Apply pending migrations
dotnet ef database update

# Rollback to a specific migration
dotnet ef database update MigrationName

# Drop the database (for a clean slate)
dotnet ef database drop

# Run with hot reload
dotnet watch run
```

---

## 🧪 Testing the Full Flow

1. **Login as Farmer** → Add 2–3 products with today's date
2. **Login as Customer** → Browse, add to cart, checkout (PIN: `1234`)
3. **Login as Admin** → Check dashboard stats, view the order
4. **Wait / backdate** a product's `DateOfProduction` in the DB to test expiry UI
5. **Back as Farmer** → Dashboard shows expiry counts

---

## 📦 NuGet Packages

| Package | Purpose |
|---------|---------|
| `Microsoft.EntityFrameworkCore.SqlServer` 8.0.0 | SQL Server provider |
| `Microsoft.EntityFrameworkCore.Tools` 8.0.0 | CLI migration tools |
| `Microsoft.EntityFrameworkCore.Design` 8.0.0 | Design-time services |
| `BCrypt.Net-Next` 4.0.3 | Password hashing |

Bootstrap 5.3, Bootstrap Icons 1.11, and Google Fonts are loaded via CDN.

---

## 📄 License

MIT – free to use, modify, and distribute.
