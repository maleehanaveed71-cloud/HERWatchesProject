
using HERWatchesProject.Data;
using HERWatchesProject.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace HERWatchesProject.Controllers
{
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        private const string CartSessionKey = "ShoppingCart";

        public CartController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // DISPLAY SHOPPING CART
        public async Task<IActionResult> Index()
        {
            var cart = await GetCartAsync();
            return View(cart);
        }

        // ADD PRODUCT TO CART
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int quantity = 1)
        {
            if (quantity < 1)
                return BadRequest();

            var product = await _context.Products
                .FirstOrDefaultAsync(p =>
                    p.Id == productId && p.IsActive);

            if (product == null)
                return NotFound();

            if (product.StockQuantity < 1)
            {
                TempData["CartError"] = "This product is out of stock.";
                return RedirectToAction("Details", "Shop",
                    new { id = productId });
            }

            var customer = await _userManager.GetUserAsync(User);

            if (customer != null)
            {
                var existingItem = await _context.CustomerCartItems
                    .FirstOrDefaultAsync(x =>
                        x.UserId == customer.Id &&
                        x.ProductId == productId);

                int newQuantity = quantity +
                    (existingItem?.Quantity ?? 0);

                if (newQuantity > product.StockQuantity)
                {
                    TempData["CartError"] =
                        "The requested quantity exceeds available stock.";

                    return RedirectToAction("Details", "Shop",
                        new { id = productId });
                }

                if (existingItem != null)
                {
                    existingItem.Quantity = newQuantity;
                }
                else
                {
                    _context.CustomerCartItems.Add(new CustomerCartItem
                    {
                        UserId = customer.Id,
                        ProductId = product.Id,
                        Quantity = quantity
                    });
                }

                await _context.SaveChangesAsync();
            }
            else
            {
                // Temporary session cart for visitors who are not logged in.
                var cart = GetSessionCart();

                var existingItem = cart.FirstOrDefault(
                    x => x.ProductId == productId);

                int newQuantity = quantity +
                    (existingItem?.Quantity ?? 0);

                if (newQuantity > product.StockQuantity)
                {
                    TempData["CartError"] =
                        "The requested quantity exceeds available stock.";

                    return RedirectToAction("Details", "Shop",
                        new { id = productId });
                }

                if (existingItem != null)
                {
                    existingItem.Quantity = newQuantity;
                }
                else
                {
                    cart.Add(new CartItem
                    {
                        ProductId = product.Id,
                        ProductName = product.Name,
                        ImageUrl = product.ImageUrl,
                        Price = product.Price,
                        Quantity = quantity
                    });
                }

                SaveSessionCart(cart);
            }

            TempData["CartSuccess"] = "Product added to your cart!";

            return RedirectToAction(nameof(Index));
        }

        // UPDATE CART QUANTITY
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int productId, int quantity)
        {
            var customer = await _userManager.GetUserAsync(User);

            if (customer != null)
            {
                var item = await _context.CustomerCartItems
                    .FirstOrDefaultAsync(x =>
                        x.UserId == customer.Id &&
                        x.ProductId == productId);

                if (item == null)
                    return NotFound();

                if (quantity < 1)
                {
                    _context.CustomerCartItems.Remove(item);
                    await _context.SaveChangesAsync();

                    return RedirectToAction(nameof(Index));
                }

                var product = await _context.Products
                    .FirstOrDefaultAsync(p =>
                        p.Id == productId && p.IsActive);

                if (product == null || quantity > product.StockQuantity)
                {
                    TempData["CartError"] =
                        "The requested quantity is not available.";

                    return RedirectToAction(nameof(Index));
                }

                item.Quantity = quantity;

                await _context.SaveChangesAsync();
            }
            else
            {
                var cart = GetSessionCart();

                var item = cart.FirstOrDefault(
                    x => x.ProductId == productId);

                if (item == null)
                    return NotFound();

                if (quantity < 1)
                {
                    cart.Remove(item);
                    SaveSessionCart(cart);

                    return RedirectToAction(nameof(Index));
                }

                var product = await _context.Products
                    .FirstOrDefaultAsync(p =>
                        p.Id == productId && p.IsActive);

                if (product == null || quantity > product.StockQuantity)
                {
                    TempData["CartError"] =
                        "The requested quantity is not available.";

                    return RedirectToAction(nameof(Index));
                }

                item.Quantity = quantity;
                SaveSessionCart(cart);
            }

            return RedirectToAction(nameof(Index));
        }

        // REMOVE PRODUCT FROM CART
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int productId)
        {
            var customer = await _userManager.GetUserAsync(User);

            if (customer != null)
            {
                var item = await _context.CustomerCartItems
                    .FirstOrDefaultAsync(x =>
                        x.UserId == customer.Id &&
                        x.ProductId == productId);

                if (item != null)
                {
                    _context.CustomerCartItems.Remove(item);
                    await _context.SaveChangesAsync();
                }
            }
            else
            {
                var cart = GetSessionCart();

                var item = cart.FirstOrDefault(
                    x => x.ProductId == productId);

                if (item != null)
                {
                    cart.Remove(item);
                    SaveSessionCart(cart);
                }
            }

            return RedirectToAction(nameof(Index));
        }

        // GET CART FOR THE CURRENT CUSTOMER
        private async Task<List<CartItem>> GetCartAsync()
        {
            var customer = await _userManager.GetUserAsync(User);

            if (customer == null)
                return GetSessionCart();

            var savedItems = await _context.CustomerCartItems
                .Where(x => x.UserId == customer.Id)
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

        // GET TEMPORARY CART FOR VISITORS
        private List<CartItem> GetSessionCart()
        {
            var cartJson = HttpContext.Session.GetString(
                CartSessionKey);

            if (string.IsNullOrEmpty(cartJson))
                return new List<CartItem>();

            return JsonSerializer.Deserialize<List<CartItem>>(
                cartJson) ?? new List<CartItem>();
        }

        // SAVE TEMPORARY CART FOR VISITORS
        private void SaveSessionCart(List<CartItem> cart)
        {
            var cartJson = JsonSerializer.Serialize(cart);

            HttpContext.Session.SetString(
                CartSessionKey, cartJson);
        }
    }
}
