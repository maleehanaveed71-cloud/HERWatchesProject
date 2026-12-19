
using HERWatchesProject.Data;
using HERWatchesProject.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HERWatchesProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminReviewsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminReviewsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Display all customer reviews
        public async Task<IActionResult> Index()
        {
            var reviews = await _context.ProductReviews
                .Include(r => r.User)
                .Include(r => r.Product)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(reviews);
        }

        // Approve a customer review
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var review = await _context.ProductReviews
                .FindAsync(id);

            if (review == null)
                return NotFound();

            review.IsApproved = true;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Review approved successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Hide a customer review
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Hide(int id)
        {
            var review = await _context.ProductReviews
                .FindAsync(id);

            if (review == null)
                return NotFound();

            review.IsApproved = false;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Review hidden successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Delete a review
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var review = await _context.ProductReviews
                .FindAsync(id);

            if (review == null)
                return NotFound();

            _context.ProductReviews.Remove(review);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Review deleted successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
