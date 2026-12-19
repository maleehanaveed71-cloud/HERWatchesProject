
using HERWatchesProject.Data;
using HERWatchesProject.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HERWatchesProject.Controllers
{
    public class ShopController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ShopController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Display products with search, category, sorting and availability filters
        public async Task<IActionResult> Index(
            string? search,
            int? categoryId,
            string? sortOrder,
            string? availability)
        {
            var products = _context.Products
                .Include(p => p.Category)
                .Where(p => p.IsActive);

            // Search by product name
            if (!string.IsNullOrWhiteSpace(search))
            {
                products = products.Where(p =>
                    p.Name.Contains(search));
            }

            // Filter by category
            if (categoryId.HasValue)
            {
                products = products.Where(p =>
                    p.CategoryId == categoryId.Value);
            }

            // Filter by stock availability
            if (availability == "InStock")
            {
                products = products.Where(p =>
                    p.StockQuantity > 0);
            }
            else if (availability == "OutOfStock")
            {
                products = products.Where(p =>
                    p.StockQuantity <= 0);
            }

            // Sort products by price
            switch (sortOrder)
            {
                case "priceLow":
                    products = products.OrderBy(p => p.Price);
                    break;

                case "priceHigh":
                    products = products.OrderByDescending(p => p.Price);
                    break;

                default:
                    products = products.OrderBy(p => p.Id);
                    break;
            }

            // Load categories for the filter
            ViewBag.Categories = await _context.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();

            // Preserve selected filter values
            ViewBag.Search = search;
            ViewBag.SelectedCategory = categoryId;
            ViewBag.SortOrder = sortOrder;
            ViewBag.Availability = availability;

            return View(await products.ToListAsync());
        }

        // Display individual product details and reviews
        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

            if (product == null)
                return NotFound();

            // Load approved reviews
            ViewBag.Reviews = await _context.ProductReviews
                .Include(r => r.User)
                .Where(r => r.ProductId == id && r.IsApproved)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            ViewBag.UserCanReview = false;
            ViewBag.HasReviewed = false;

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                var user = await _userManager.GetUserAsync(User);

                if (user != null)
                {
                    ViewBag.HasReviewed = await _context.ProductReviews
                        .AnyAsync(r =>
                            r.ProductId == id &&
                            r.UserId == user.Id);

                    ViewBag.UserCanReview = await _context.OrderItems
                        .AnyAsync(oi =>
                            oi.ProductId == id &&
                            oi.Order != null &&
                            oi.Order.UserId == user.Id &&
                            oi.Order.Status == "Delivered");
                }
            }

            return View(product);
        }
    }
}
