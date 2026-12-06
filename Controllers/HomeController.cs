using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using InterviewEcommerce.Models;
using InterviewEcommerce.Repositories;

namespace InterviewEcommerce.Controllers;

public class HomeController : Controller
{
    private readonly IProductRepository _products;

    public HomeController(IProductRepository products)
    {
        _products = products;
    }

    public async Task<IActionResult> Index(string search = "", int? categoryId = null)
    {
        ViewData["Search"] = search;
        ViewData["CategoryId"] = categoryId;
        ViewData["Categories"] = await _products.GetCategoriesAsync();
        return View(await _products.GetStoreProductsAsync(search.Trim(), categoryId));
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
