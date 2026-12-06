using InterviewEcommerce.Models;
using InterviewEcommerce.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace InterviewEcommerce.Controllers;

public sealed class CustomerController : AdminController
{
    private readonly ICustomerRepository _customers;

    public CustomerController(ICustomerRepository customers)
    {
        _customers = customers;
    }

    public async Task<IActionResult> Index(string search = "")
    {
        ViewData["Search"] = search;
        return View(await _customers.GetAllAsync(search.Trim()));
    }

    public IActionResult Create()
    {
        return View(new CustomerModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CustomerModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await _customers.InsertAsync(model);
        TempData["Success"] = "Customer added.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var customer = await _customers.GetByIdAsync(id);
        return customer is null ? NotFound() : View(customer);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CustomerModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (await _customers.UpdateAsync(model) == 0)
        {
            return NotFound();
        }

        TempData["Success"] = "Customer updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (await _customers.DeleteAsync(id) == 0)
        {
            TempData["Error"] = "Customer could not be deleted because they have orders.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "Customer deleted.";
        return RedirectToAction(nameof(Index));
    }
}
