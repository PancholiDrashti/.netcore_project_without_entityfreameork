using Microsoft.AspNetCore.Mvc;
using InterviewEcommerce.Models;
using InterviewEcommerce.Repositories;

namespace InterviewEcommerce.Controllers
{
    public class ProductController : AdminController
    {
        private readonly IProductRepository _dal;

        public ProductController(IProductRepository dal)
        {
            _dal = dal;
        }

        public async Task<IActionResult> Index(string search = "")
        {
            ViewBag.Search = search;

            var data = await _dal.GetAllAsync(search);

            return View(data);
        }

        public async Task<IActionResult> Create()
        {
            var model = new ProductModel
            {
                Categories = await _dal.GetCategoriesAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Categories = await _dal.GetCategoriesAsync();
                return View(model);
            }

            await _dal.InsertAsync(model);

            TempData["Success"] = "Product added.";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Edit(int id)
        {
            var model = await _dal.GetByIdAsync(id);

            if (model == null)
                return NotFound();

            model.Categories = await _dal.GetCategoriesAsync();

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProductModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Categories = await _dal.GetCategoriesAsync();
                return View(model);
            }

            await _dal.UpdateAsync(model);

            TempData["Success"] = "Product updated.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            if (await _dal.DeleteAsync(id) == 0)
            {
                TempData["Error"] = "Product could not be deleted because it is used in an order.";
                return RedirectToAction("Index");
            }

            TempData["Success"] = "Product deleted.";
            return RedirectToAction("Index");
        }
    }
}
