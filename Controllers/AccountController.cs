
using HERWatchesProject.Models;
using HERWatchesProject.ViewModels;
using HERWatchesProject.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace HERWatchesProject.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        // REGISTER - GET
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // REGISTER - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = new ApplicationUser
            {
                FullName = model.FullName,
                UserName = model.Email,
                Email = model.Email
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                var roleResult = await _userManager.AddToRoleAsync(user, "Customer");

                if (!roleResult.Succeeded)
                {
                    await _userManager.DeleteAsync(user);

                    foreach (var error in roleResult.Errors)
                        ModelState.AddModelError(string.Empty, error.Description);

                    return View(model);
                }

                await _signInManager.SignInAsync(user, isPersistent: false);

                return RedirectToAction("Index", "Shop");
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        // LOGIN - GET
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        

        // LOGIN - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
                return View(model);

            // Find the account before attempting login
            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty,
                    "Invalid email or password.");

                return View(model);
            }

            // Prevent deactivated customers from logging in
            // Admin accounts are not affected by this check
            if (await _userManager.IsInRoleAsync(user, "Customer")
                && !user.IsActive)
            {
                ModelState.AddModelError(string.Empty,
                    "Your account has been deactivated. Please contact the administrator.");

                return View(model);
            }

            // Verify password
            var result = await _signInManager.PasswordSignInAsync(
                model.Email,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                if (await _userManager.IsInRoleAsync(user, "Admin"))
                    return RedirectToAction("Dashboard", "Admin");

                if (await _userManager.IsInRoleAsync(user, "Customer"))
                    return RedirectToAction("Index", "Shop");

                return RedirectToAction("Index", "Shop");
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty,
                    "Your account is temporarily locked. Please try again later.");
            }
            else
            {
                ModelState.AddModelError(string.Empty,
                    "Invalid email or password.");
            }

            return View(model);
        }


        // CUSTOMER PROFILE - GET
        [Authorize(Roles = "Customer")]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var model = new ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber
            };

            return View(model);
        }

        // EDIT PROFILE - GET
        [Authorize(Roles = "Customer")]
        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var model = new ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber
            };

            return View(model);
        }

        // EDIT PROFILE - POST
        [Authorize(Roles = "Customer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(ProfileViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            user.FullName = model.FullName;
            user.PhoneNumber = model.PhoneNumber;

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                TempData["ProfileSuccess"] = "Your profile was updated successfully.";
                return RedirectToAction(nameof(Profile));
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            model.Email = user.Email ?? string.Empty;

            return View(model);
        }

        // CHANGE PASSWORD - GET
        [HttpGet]
        [Authorize(Roles = "Customer")]
        public IActionResult ChangePassword()
        {
            return View();
        }

        // CHANGE PASSWORD - POST
        [HttpPost]
        [Authorize(Roles = "Customer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return NotFound();

            var result = await _userManager.ChangePasswordAsync(
                user,
                model.CurrentPassword,
                model.NewPassword);

            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);

                TempData["Success"] = "Your password has been changed successfully!";

                return RedirectToAction("Profile");
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        // DELIVERY ADDRESSES - LIST
        [Authorize(Roles = "Customer")]
        [HttpGet]
        public async Task<IActionResult> DeliveryAddresses()
        {
            var userId = _userManager.GetUserId(User);

            var addresses = await _context.DeliveryAddresses
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.IsDefault)
                .ToListAsync();

            return View(addresses);
        }

        // ADD ADDRESS - GET
        [Authorize(Roles = "Customer")]
        [HttpGet]
        public IActionResult AddAddress()
        {
            return View();
        }

        // ADD ADDRESS - POST
        [Authorize(Roles = "Customer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAddress(DeliveryAddressViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var existingAddresses = await _context.DeliveryAddresses
                .Where(a => a.UserId == userId)
                .ToListAsync();

            if (model.IsDefault || !existingAddresses.Any())
            {
                foreach (var address in existingAddresses)
                    address.IsDefault = false;
            }

            var newAddress = new DeliveryAddress
            {
                UserId = userId,
                FullName = model.FullName,
                PhoneNumber = model.PhoneNumber,
                AddressLine = model.AddressLine,
                City = model.City,
                PostalCode = model.PostalCode,
                IsDefault = model.IsDefault || !existingAddresses.Any()
            };

            _context.DeliveryAddresses.Add(newAddress);
            await _context.SaveChangesAsync();

            TempData["AddressSuccess"] = "Delivery address added successfully.";

            return RedirectToAction(nameof(DeliveryAddresses));
        }

        // EDIT ADDRESS - GET
        [Authorize(Roles = "Customer")]
        [HttpGet]
        public async Task<IActionResult> EditAddress(int id)
        {
            var userId = _userManager.GetUserId(User);

            var address = await _context.DeliveryAddresses
                .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);

            if (address == null)
                return NotFound();

            var model = new DeliveryAddressViewModel
            {
                Id = address.Id,
                FullName = address.FullName,
                PhoneNumber = address.PhoneNumber,
                AddressLine = address.AddressLine,
                City = address.City,
                PostalCode = address.PostalCode,
                IsDefault = address.IsDefault
            };

            return View(model);
        }

        // EDIT ADDRESS - POST
        [Authorize(Roles = "Customer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAddress(
            int id, DeliveryAddressViewModel model)
        {
            if (id != model.Id)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(model);

            var userId = _userManager.GetUserId(User);

            var address = await _context.DeliveryAddresses
                .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);

            if (address == null)
                return NotFound();

            if (model.IsDefault)
            {
                var otherAddresses = await _context.DeliveryAddresses
                    .Where(a => a.UserId == userId && a.Id != id)
                    .ToListAsync();

                foreach (var item in otherAddresses)
                    item.IsDefault = false;
            }

            address.FullName = model.FullName;
            address.PhoneNumber = model.PhoneNumber;
            address.AddressLine = model.AddressLine;
            address.City = model.City;
            address.PostalCode = model.PostalCode;
            address.IsDefault = model.IsDefault;

            await _context.SaveChangesAsync();

            TempData["AddressSuccess"] = "Delivery address updated successfully.";

            return RedirectToAction(nameof(DeliveryAddresses));
        }

        // DELETE ADDRESS - POST
        [Authorize(Roles = "Customer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAddress(int id)
        {
            var userId = _userManager.GetUserId(User);

            var address = await _context.DeliveryAddresses
                .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);

            if (address == null)
                return NotFound();

            bool wasDefault = address.IsDefault;

            _context.DeliveryAddresses.Remove(address);
            await _context.SaveChangesAsync();

            if (wasDefault)
            {
                var nextAddress = await _context.DeliveryAddresses
                    .FirstOrDefaultAsync(a => a.UserId == userId);

                if (nextAddress != null)
                {
                    nextAddress.IsDefault = true;
                    await _context.SaveChangesAsync();
                }
            }

            TempData["AddressSuccess"] = "Delivery address deleted successfully.";

            return RedirectToAction(nameof(DeliveryAddresses));
        }

        // SET DEFAULT ADDRESS - POST
        [Authorize(Roles = "Customer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetDefaultAddress(int id)
        {
            var userId = _userManager.GetUserId(User);

            var addresses = await _context.DeliveryAddresses
                .Where(a => a.UserId == userId)
                .ToListAsync();

            var selectedAddress = addresses.FirstOrDefault(a => a.Id == id);

            if (selectedAddress == null)
                return NotFound();

            foreach (var address in addresses)
                address.IsDefault = address.Id == id;

            await _context.SaveChangesAsync();

            TempData["AddressSuccess"] = "Default delivery address updated.";

            return RedirectToAction(nameof(DeliveryAddresses));
        }

        // LOGOUT - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Shop");
        }

        // ACCESS DENIED
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
