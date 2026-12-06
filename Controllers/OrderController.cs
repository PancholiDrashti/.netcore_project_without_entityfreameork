using InterviewEcommerce.Models;
using InterviewEcommerce.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace InterviewEcommerce.Controllers;

public sealed class OrderController : AdminController
{
    private readonly IOrderRepository _orders;

    public OrderController(IOrderRepository orders)
    {
        _orders = orders;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _orders.GetAllAsync());
    }

    public async Task<IActionResult> Create()
    {
        var model = new OrderModel();
        await _orders.PopulateChoicesAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OrderModel model)
    {
        if (!ModelState.IsValid)
        {
            await _orders.PopulateChoicesAsync(model);
            return View(model);
        }

        try
        {
            await _orders.CreateAsync(model);
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            await _orders.PopulateChoicesAsync(model);
            return View(model);
        }

        TempData["Success"] = "Order created and stock updated.";
        return RedirectToAction(nameof(Index));
    }
}
