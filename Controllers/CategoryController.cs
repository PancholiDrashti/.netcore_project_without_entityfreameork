using Microsoft.AspNetCore.Mvc;
using InterviewEcommerce.Models;
using InterviewEcommerce.Repositories;

namespace InterviewEcommerce.Controllers
{
    public class CategoryController : AdminController
    {
        private readonly ICategoryRepository _dal;

        public CategoryController(ICategoryRepository dal)
        {
            _dal = dal;
        }

        public async Task<IActionResult> Index()
        {
            var data = await _dal.GetAllAsync();
            return View(data);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CategoryModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            await _dal.InsertAsync(model);

            TempData["Success"] = "Category added.";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Edit(int id)
        {
            var data = await _dal.GetByIdAsync(id);

            if (data == null)
                return NotFound();

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(CategoryModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            await _dal.UpdateAsync(model);

            TempData["Success"] = "Category updated.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            if (await _dal.DeleteAsync(id) == 0)
            {
                TempData["Error"] = "Category could not be deleted while products still use it.";
                return RedirectToAction("Index");
            }

            TempData["Success"] = "Category deleted.";
            return RedirectToAction("Index");
        }
    }
}
