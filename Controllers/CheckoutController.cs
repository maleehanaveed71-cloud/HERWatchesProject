
using HERWatchesProject.Data;
using HERWatchesProject.Models;
using HERWatchesProject.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HERWatchesProject.Controllers
{
    [Authorize(Roles = "Customer")]
    public class CheckoutController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        private const string CartSessionKey = "ShoppingCart";

        public CheckoutController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // DISPLAY CHECKOUT PAGE
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var customer = await _userManager.GetUserAsync(User);

            if (customer == null)
                return Challenge();

            var cart = await GetCartAsync(customer.Id);

            if (!cart.Any())
            {
                TempData["CartError"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }

            var addresses = await _context.DeliveryAddresses
                .Where(a => a.UserId == customer.Id)
                .OrderByDescending(a => a.IsDefault)
                .ToListAsync();

            var defaultAddress = addresses.FirstOrDefault(a => a.IsDefault);

            var model = new CheckoutViewModel();

            if (defaultAddress != null)
            {
                model.SelectedAddressId = defaultAddress.Id;
                model.FullName = defaultAddress.FullName;
                model.Phone = defaultAddress.PhoneNumber;
                model.Address = defaultAddress.AddressLine;
                model.City = defaultAddress.City;
                model.PostalCode = defaultAddress.PostalCode ?? "";
            }
            else
            {
                model.FullName = customer.FullName;
                model.Phone = customer.PhoneNumber ?? "";
            }

            ViewBag.SavedAddresses = addresses;
            ViewBag.CartItems = cart;
            ViewBag.GrandTotal = cart.Sum(item => item.Total);

            return View(model);
        }

        // PROCESS CHECKOUT FORM
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(CheckoutViewModel model)
        {
            var customer = await _userManager.GetUserAsync(User);

            if (customer == null)
                return Challenge();

            var cart = await GetCartAsync(customer.Id);

            if (!cart.Any())
            {
                TempData["CartError"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }

            // Load selected saved address securely.
            if (model.SelectedAddressId.HasValue)
            {
                var selectedAddress = await _context.DeliveryAddresses
                    .FirstOrDefaultAsync(a =>
                        a.Id == model.SelectedAddressId.Value &&
                        a.UserId == customer.Id);

                if (selectedAddress == null)
                {
                    ModelState.AddModelError(
                        nameof(model.SelectedAddressId),
                        "Please select a valid saved delivery address.");
                }
                else
                {
                    model.FullName = selectedAddress.FullName;
                    model.Phone = selectedAddress.PhoneNumber;
                    model.Address = selectedAddress.AddressLine;
                    model.City = selectedAddress.City;
                    model.PostalCode = selectedAddress.PostalCode ?? "";

                    ModelState.Remove(nameof(model.FullName));
                    ModelState.Remove(nameof(model.Phone));
                    ModelState.Remove(nameof(model.Address));
                    ModelState.Remove(nameof(model.City));
                    ModelState.Remove(nameof(model.PostalCode));
                }
            }

            if (!ModelState.IsValid)
            {
                await LoadCheckoutData(cart, customer.Id);
                return View(model);
            }

            // Load current product information.
            var productIds = cart
                .Select(x => x.ProductId)
                .Distinct()
                .ToList();

            var products = await _context.Products
                .Where(p => productIds.Contains(p.Id) && p.IsActive)
                .ToListAsync();

            if (products.Count != productIds.Count)
            {
                TempData["CartError"] =
                    "One or more products are no longer available.";

                return RedirectToAction("Index", "Cart");
            }

            // Validate stock and calculate current prices.
            decimal grandTotal = 0;

            foreach (var item in cart)
            {
                var product = products.First(p => p.Id == item.ProductId);

                if (item.Quantity < 1 ||
                    item.Quantity > product.StockQuantity)
                {
                    TempData["CartError"] =
                        $"Insufficient stock for {product.Name}.";

                    return RedirectToAction("Index", "Cart");
                }

                grandTotal += product.Price * item.Quantity;
            }

            // Create order and update inventory.
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var order = new Order
            {
                // Generate a unique order number.
                OrderNumber = $"HER-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",

                UserId = customer.Id,
                OrderDate = DateTime.UtcNow,
                Status = "Pending",

                PaymentMethod = "Cash on Delivery",
                PaymentStatus = "Pending",

                ShippingFullName = model.FullName,
                ShippingPhone = model.Phone,
                ShippingAddress = model.Address,
                ShippingCity = model.City,
                PostalCode = model.PostalCode,
                TotalAmount = grandTotal
            };

            foreach (var item in cart)
            {
                var product = products.First(p => p.Id == item.ProductId);

                order.OrderItems.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    UnitPrice = product.Price,
                    Quantity = item.Quantity
                });

                product.StockQuantity -= item.Quantity;
            }

            _context.Orders.Add(order);

            // Delete the customer's saved cart only after creating the order.
            var savedCartItems = await _context.CustomerCartItems
                .Where(x => x.UserId == customer.Id)
                .ToListAsync();

            _context.CustomerCartItems.RemoveRange(savedCartItems);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            // Also clear any old temporary session cart.
            HttpContext.Session.Remove(CartSessionKey);

            return View("Confirmation", order);
        }

        // RELOAD CHECKOUT DATA IF VALIDATION FAILS
        private async Task LoadCheckoutData(
            List<CartItem> cart, string userId)
        {
            var addresses = await _context.DeliveryAddresses
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.IsDefault)
                .ToListAsync();

            ViewBag.SavedAddresses = addresses;
            ViewBag.CartItems = cart;
            ViewBag.GrandTotal = cart.Sum(item => item.Total);
        }

        // GET CUSTOMER CART FROM DATABASE
        private async Task<List<CartItem>> GetCartAsync(string userId)
        {
            var savedItems = await _context.CustomerCartItems
                .Where(x => x.UserId == userId)
                .ToListAsync();

            var productIds = savedItems
                .Select(x => x.ProductId)
                .Distinct()
                .ToList();

            var products = await _context.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            return savedItems
                .Where(x => products.ContainsKey(x.ProductId))
                .Select(x =>
                {
                    var product = products[x.ProductId];

                    return new CartItem
                    {
                        ProductId = product.Id,
                        ProductName = product.Name,
                        ImageUrl = product.ImageUrl,
                        Price = product.Price,
                        Quantity = x.Quantity
                    };
                })
                .ToList();
        }
    }
}
