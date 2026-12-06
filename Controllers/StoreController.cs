using System.Text.Json;
using InterviewEcommerce.Models;
using InterviewEcommerce.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace InterviewEcommerce.Controllers;

public sealed class StoreController : Controller
{
    private const string CartSessionKey = "ShoppingCart";
    private readonly IProductRepository _products;
    private readonly IOrderRepository _orders;

    public StoreController(IProductRepository products, IOrderRepository orders)
    {
        _products = products;
        _orders = orders;
    }

    [HttpGet]
    public async Task<IActionResult> Cart()
    {
        var cart = ReadCart();
        var products = await _products.GetStoreProductsByIdsAsync(cart.Keys);
        var productsById = products.ToDictionary(product => product.Id);
        var model = new CartViewModel();

        foreach (var item in cart)
        {
            if (!productsById.TryGetValue(item.Key, out var product))
            {
                model.Items.Add(new CartLineModel
                {
                    ProductId = item.Key,
                    ProductName = "Unavailable product",
                    Quantity = item.Value,
                    IsAvailable = false
                });
                continue;
            }

            model.Items.Add(new CartLineModel
            {
                ProductId = product.Id,
                ProductName = product.ProductName,
                Description = product.Description,
                Price = product.Price,
                Quantity = item.Value,
                AvailableQuantity = product.Quantity,
                IsAvailable = product.Status && product.Quantity >= item.Value
            });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToCart(int productId, int quantity = 1)
    {
        var product = await _products.GetStoreProductAsync(productId);
        if (product is null || !product.Status || product.Quantity < 1)
        {
            TempData["Error"] = "This product is no longer available.";
            return RedirectToAction("Index", "Home");
        }

        if (quantity < 1)
        {
            TempData["Error"] = "Choose a quantity of at least one.";
            return RedirectToAction("Index", "Home");
        }

        var cart = ReadCart();
        cart.TryGetValue(productId, out var existingQuantity);
        if (quantity > product.Quantity - existingQuantity)
        {
            TempData["Error"] = $"Only {product.Quantity} item(s) are currently in stock.";
            return RedirectToAction("Index", "Home");
        }

        cart[productId] = existingQuantity + quantity;
        WriteCart(cart);
        TempData["Success"] = $"{product.ProductName} added to your cart.";
        return RedirectToAction(nameof(Cart));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RemoveFromCart(int productId)
    {
        var cart = ReadCart();
        cart.Remove(productId);
        WriteCart(cart);
        return RedirectToAction(nameof(Cart));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout()
    {
        var customerId = HttpContext.Session.GetInt32("CustomerId");
        if (customerId is null)
        {
            TempData["Error"] = "Sign in or register to place your order.";
            return RedirectToAction("Login", "Account");
        }

        var cart = ReadCart();
        try
        {
            await _orders.CreateCartOrderAsync(customerId.Value, cart);
        }
        catch (InvalidOperationException exception)
        {
            TempData["Error"] = exception.Message;
            return RedirectToAction(nameof(Cart));
        }

        HttpContext.Session.Remove(CartSessionKey);
        TempData["Success"] = "Your order has been placed.";
        return RedirectToAction(nameof(MyOrders));
    }

    [HttpGet]
    public async Task<IActionResult> MyOrders()
    {
        var customerId = HttpContext.Session.GetInt32("CustomerId");
        if (customerId is null)
        {
            return RedirectToAction("Login", "Account");
        }

        return View(await _orders.GetByCustomerAsync(customerId.Value));
    }

    private Dictionary<int, int> ReadCart()
    {
        var serializedCart = HttpContext.Session.GetString(CartSessionKey);
        return string.IsNullOrEmpty(serializedCart)
            ? new Dictionary<int, int>()
            : JsonSerializer.Deserialize<Dictionary<int, int>>(serializedCart) ?? new Dictionary<int, int>();
    }

    private void WriteCart(Dictionary<int, int> cart)
    {
        HttpContext.Session.SetString(CartSessionKey, JsonSerializer.Serialize(cart));
    }
}
