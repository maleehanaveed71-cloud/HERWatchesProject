
using HERWatchesProject.Data;
using HERWatchesProject.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HERWatchesProject.Controllers
{
    [Authorize(Roles = "Customer")]
    public class ReviewController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ReviewController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddReview(
            int productId, int rating, string comment)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            // Check that the product exists.
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == productId && p.IsActive);

            if (product == null)
                return NotFound();

            // Customer must have received this product.
            var hasPurchased = await _context.OrderItems
                .AnyAsync(oi =>
                    oi.ProductId == productId &&
                    oi.Order != null &&
                    oi.Order.UserId == user.Id &&
                    oi.Order.Status == "Delivered");

            if (!hasPurchased)
            {
                TempData["ReviewError"] =
                    "You can review this product after your order is delivered.";

                return RedirectToAction("Details", "Shop",
                    new { id = productId });
            }

            // Only one review per customer for each product.
            var alreadyReviewed = await _context.ProductReviews
                .AnyAsync(r =>
                    r.ProductId == productId &&
                    r.UserId == user.Id);

            if (alreadyReviewed)
            {
                TempData["ReviewError"] =
                    "You have already reviewed this product.";

                return RedirectToAction("Details", "Shop",
                    new { id = productId });
            }

            if (rating < 1 || rating > 5)
            {
                TempData["ReviewError"] =
                    "Please select a rating between 1 and 5 stars.";

                return RedirectToAction("Details", "Shop",
                    new { id = productId });
            }

            if (string.IsNullOrWhiteSpace(comment) ||
                comment.Trim().Length < 5 ||
                comment.Trim().Length > 1000)
            {
                TempData["ReviewError"] =
                    "Your review must be between 5 and 1000 characters.";

                return RedirectToAction("Details", "Shop",
                    new { id = productId });
            }

            var review = new ProductReview
            {
                UserId = user.Id,
                ProductId = productId,
                Rating = rating,
                Comment = comment.Trim(),
                CreatedAt = DateTime.UtcNow,
                IsApproved = false
            };

            _context.ProductReviews.Add(review);
            await _context.SaveChangesAsync();

            TempData["ReviewSuccess"] =
                "Thank you! Your review has been submitted for approval.";

            return RedirectToAction("Details", "Shop",
                new { id = productId });
        }
    }
}
