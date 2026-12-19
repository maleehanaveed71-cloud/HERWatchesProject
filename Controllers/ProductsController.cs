
using HERWatchesProject.Data;
using HERWatchesProject.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HERWatchesProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProductsController(
            ApplicationDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // Display all products
        public async Task<IActionResult> Index()
        {
            var products = await _context.Products
                .Include(p => p.Category)
                .ToListAsync();

            return View(products);
        }

        // Display product creation form
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadCategories();
            return View();
        }

        // Save new product
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Product product, IFormFile? ImageFile)
        {
            if (ImageFile == null || ImageFile.Length == 0)
            {
                ModelState.AddModelError(
                    "ImageFile", "Please select a product image.");
            }
            else if (!IsValidImage(ImageFile))
            {
                ModelState.AddModelError(
                    "ImageFile", "Only JPG, JPEG, PNG and WEBP images are allowed.");
            }

            if (ModelState.IsValid)
            {
                product.ImageUrl = await SaveImage(ImageFile!);

                _context.Products.Add(product);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await LoadCategories(product.CategoryId);
            return View(product);
        }

        // Display edit form
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Products.FindAsync(id);

            if (product == null)
                return NotFound();

            await LoadCategories(product.CategoryId);
            return View(product);
        }

        // Update existing product
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, Product product, IFormFile? ImageFile)
        {
            if (id != product.Id)
                return NotFound();

            var existingProduct = await _context.Products.FindAsync(id);

            if (existingProduct == null)
                return NotFound();

            if (ImageFile != null && ImageFile.Length > 0 &&
                !IsValidImage(ImageFile))
            {
                ModelState.AddModelError(
                    "ImageFile", "Only JPG, JPEG, PNG and WEBP images are allowed.");
            }

            if (ModelState.IsValid)
            {
                existingProduct.Name = product.Name;
                existingProduct.Description = product.Description;
                existingProduct.Price = product.Price;
                existingProduct.StockQuantity = product.StockQuantity;
                existingProduct.CategoryId = product.CategoryId;
                existingProduct.IsFeatured = product.IsFeatured;
                existingProduct.IsActive = product.IsActive;

                if (ImageFile != null && ImageFile.Length > 0)
                {
                    DeleteImage(existingProduct.ImageUrl);
                    existingProduct.ImageUrl =
                        await SaveImage(ImageFile);
                }

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await LoadCategories(product.CategoryId);
            return View(product);
        }

        // Display delete confirmation
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
                return NotFound();

            return View(product);
        }

        // Delete product
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);

            if (product == null)
                return NotFound();

            DeleteImage(product.ImageUrl);

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // Load categories for dropdown
        private async Task LoadCategories(int? selectedCategory = null)
        {
            var categories = await _context.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.Categories = new SelectList(
                categories, "Id", "Name", selectedCategory);
        }

        // Check image extension and size
        private bool IsValidImage(IFormFile file)
        {
            var extension = Path.GetExtension(file.FileName)
                .ToLowerInvariant();

            string[] allowedExtensions =
                { ".jpg", ".jpeg", ".png", ".webp" };

            return allowedExtensions.Contains(extension)
                && file.Length <= 5 * 1024 * 1024;
        }

        // Save uploaded image
        private async Task<string> SaveImage(IFormFile image)
        {
            string folder = Path.Combine(
                _environment.WebRootPath,
                "images",
                "products");

            Directory.CreateDirectory(folder);

            string extension = Path.GetExtension(image.FileName);
            string fileName = Guid.NewGuid().ToString() + extension;

            string filePath = Path.Combine(folder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await image.CopyToAsync(stream);
            }

            return "/images/products/" + fileName;
        }

        // Delete old product image
        private void DeleteImage(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
                return;

            string fileName = Path.GetFileName(imageUrl);

            string filePath = Path.Combine(
                _environment.WebRootPath,
                "images",
                "products",
                fileName);

            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }
    }
}
