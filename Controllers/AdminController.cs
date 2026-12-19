
using HERWatchesProject.Data;
using HERWatchesProject.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HERWatchesProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ADMIN DASHBOARD
        public async Task<IActionResult> Dashboard()
        {
            ViewBag.TotalProducts = await _context.Products.CountAsync();

            ViewBag.TotalCategories = await _context.Categories.CountAsync();

            ViewBag.TotalOrders = await _context.Orders.CountAsync();

            var customers = await _userManager.GetUsersInRoleAsync("Customer");
            ViewBag.TotalCustomers = customers.Count;

            ViewBag.TotalRevenue = await _context.Orders
                .Where(o => o.Status != "Cancelled")
                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0;

            ViewBag.PendingOrders = await _context.Orders
                .CountAsync(o => o.Status == "Pending");

            return View();
        }

        // SALES AND ORDER REPORTS
        public async Task<IActionResult> Reports()
        {
            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .Where(o => o.Status != "Cancelled")
                .ToListAsync();

            // Overall sales summary
            ViewBag.TotalSales = orders.Sum(o => o.TotalAmount);
            ViewBag.TotalOrders = orders.Count;

            ViewBag.PaidOrders = orders
                .Count(o => o.PaymentStatus == "Paid");

            ViewBag.UnpaidOrders = orders
                .Count(o => o.PaymentStatus != "Paid");

            // Order status report
            ViewBag.PendingOrders = await _context.Orders
                .CountAsync(o => o.Status == "Pending");

            ViewBag.ConfirmedOrders = await _context.Orders
                .CountAsync(o => o.Status == "Confirmed");

            ViewBag.ProcessingOrders = await _context.Orders
                .CountAsync(o => o.Status == "Processing");

            ViewBag.ShippedOrders = await _context.Orders
                .CountAsync(o => o.Status == "Shipped");

            ViewBag.DeliveredOrders = await _context.Orders
                .CountAsync(o => o.Status == "Delivered");

            ViewBag.CancelledOrders = await _context.Orders
                .CountAsync(o => o.Status == "Cancelled");

            // Product-wise sales report
            var productSales = orders
                .SelectMany(o => o.OrderItems)
                .GroupBy(item => new
                {
                    item.ProductId,
                    item.ProductName
                })
                .Select(group => new
                {
                    ProductName = group.Key.ProductName,
                    QuantitySold = group.Sum(item => item.Quantity),
                    TotalSales = group.Sum(item =>
                        item.UnitPrice * item.Quantity)
                })
                .OrderByDescending(p => p.QuantitySold)
                .ToList();

            ViewBag.ProductSales = productSales;

            return View();
        }

        // DISPLAY ALL CUSTOMERS
        public async Task<IActionResult> Customers()
        {
            var customers = await _userManager.GetUsersInRoleAsync("Customer");

            return View(customers.OrderBy(c => c.FullName).ToList());
        }

        // DISPLAY CUSTOMER DETAILS
        public async Task<IActionResult> CustomerDetails(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var customer = await _userManager.FindByIdAsync(id);

            if (customer == null ||
                !await _userManager.IsInRoleAsync(customer, "Customer"))
            {
                return NotFound();
            }

            ViewBag.TotalOrders = await _context.Orders
                .CountAsync(o => o.UserId == id);

            ViewBag.CustomerOrders = await _context.Orders
                .Where(o => o.UserId == id)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(customer);
        }

        // DEACTIVATE CUSTOMER
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateCustomer(string id)
        {
            var customer = await _userManager.FindByIdAsync(id);

            if (customer == null ||
                !await _userManager.IsInRoleAsync(customer, "Customer"))
            {
                return NotFound();
            }

            if (!customer.IsActive)
            {
                TempData["CustomerError"] =
                    "This customer account is already deactivated.";

                return RedirectToAction(nameof(Customers));
            }

            customer.IsActive = false;

            var result = await _userManager.UpdateAsync(customer);

            if (result.Succeeded)
            {
                await _userManager.UpdateSecurityStampAsync(customer);

                TempData["CustomerSuccess"] =
                    "Customer account deactivated successfully.";
            }
            else
            {
                TempData["CustomerError"] =
                    "Unable to deactivate this customer account.";
            }

            return RedirectToAction(nameof(Customers));
        }

        // REACTIVATE CUSTOMER
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReactivateCustomer(string id)
        {
            var customer = await _userManager.FindByIdAsync(id);

            if (customer == null ||
                !await _userManager.IsInRoleAsync(customer, "Customer"))
            {
                return NotFound();
            }

            if (customer.IsActive)
            {
                TempData["CustomerError"] =
                    "This customer account is already active.";

                return RedirectToAction(nameof(Customers));
            }

            customer.IsActive = true;

            var result = await _userManager.UpdateAsync(customer);

            if (result.Succeeded)
            {
                TempData["CustomerSuccess"] =
                    "Customer account reactivated successfully.";
            }
            else
            {
                TempData["CustomerError"] =
                    "Unable to reactivate this customer account.";
            }

            return RedirectToAction(nameof(Customers));
        }

        // PERMANENTLY DELETE CUSTOMER
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCustomer(string id)
        {
            var customer = await _userManager.FindByIdAsync(id);

            if (customer == null ||
                !await _userManager.IsInRoleAsync(customer, "Customer"))
            {
                return NotFound();
            }

            bool hasOrders = await _context.Orders
                .AnyAsync(o => o.UserId == id);

            if (hasOrders)
            {
                TempData["CustomerError"] =
                    "This customer cannot be permanently deleted because they have existing orders. You can deactivate their account instead.";

                return RedirectToAction(nameof(Customers));
            }

            var cartItems = await _context.CustomerCartItems
                .Where(c => c.UserId == id)
                .ToListAsync();

            _context.CustomerCartItems.RemoveRange(cartItems);

            var addresses = await _context.DeliveryAddresses
                .Where(a => a.UserId == id)
                .ToListAsync();

            _context.DeliveryAddresses.RemoveRange(addresses);

            var reviews = await _context.ProductReviews
                .Where(r => r.UserId == id)
                .ToListAsync();

            _context.ProductReviews.RemoveRange(reviews);

            await _context.SaveChangesAsync();

            var result = await _userManager.DeleteAsync(customer);

            if (result.Succeeded)
            {
                TempData["CustomerSuccess"] =
                    "Customer account permanently deleted successfully.";
            }
            else
            {
                TempData["CustomerError"] =
                    "Unable to delete this customer account.";
            }

            return RedirectToAction(nameof(Customers));
        }
    }
}
