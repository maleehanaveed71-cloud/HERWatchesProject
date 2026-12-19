
using HERWatchesProject.Data;
using HERWatchesProject.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HERWatchesProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminOrdersController : Controller
    {
        private readonly ApplicationDbContext _context;

        private readonly string[] _allowedStatuses =
        {
            "Pending",
            "Confirmed",
            "Processing",
            "Shipped",
            "Delivered",
            "Cancelled"
        };

        public AdminOrdersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Display all orders
        public async Task<IActionResult> Index()
        {
            var orders = await _context.Orders
                .Include(o => o.User)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        // Display order details
        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // Update order status
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            if (!_allowedStatuses.Contains(status))
            {
                return BadRequest("Invalid order status.");
            }

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            if (order.Status == "Cancelled" || order.Status == "Delivered")
            {
                TempData["OrderError"] =
                    "This order can no longer be modified.";

                return RedirectToAction(nameof(Details), new { id });
            }

            // Restore product stock when an order is cancelled
            if (status == "Cancelled")
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync();

                var productIds = order.OrderItems
                    .Select(item => item.ProductId)
                    .Distinct()
                    .ToList();

                var products = await _context.Products
                    .Where(p => productIds.Contains(p.Id))
                    .ToListAsync();

                foreach (var item in order.OrderItems)
                {
                    var product = products.FirstOrDefault(
                        p => p.Id == item.ProductId);

                    if (product != null)
                    {
                        product.StockQuantity += item.Quantity;
                    }
                }

                order.Status = status;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            else
            {
                order.Status = status;

                await _context.SaveChangesAsync();
            }

            TempData["OrderSuccess"] =
                "Order status updated successfully.";

            return RedirectToAction(nameof(Details), new { id });
        }

        // Mark Cash on Delivery payment as Paid
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkPaymentPaid(int id)
        {
            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            if (order.Status == "Cancelled")
            {
                TempData["OrderError"] =
                    "Payment cannot be updated for a cancelled order.";

                return RedirectToAction(nameof(Details), new { id });
            }

            // Fix older orders with an empty payment method
            if (string.IsNullOrWhiteSpace(order.PaymentMethod))
            {
                order.PaymentMethod = "Cash on Delivery";
            }
            else if (order.PaymentMethod != "Cash on Delivery")
            {
                TempData["OrderError"] =
                    "This payment method cannot be updated here.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (order.PaymentStatus == "Paid")
            {
                TempData["OrderError"] =
                    "This order has already been marked as paid.";

                return RedirectToAction(nameof(Details), new { id });
            }

            order.PaymentStatus = "Paid";

            await _context.SaveChangesAsync();

            TempData["OrderSuccess"] =
                "Payment marked as Paid successfully.";

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
