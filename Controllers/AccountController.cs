using InterviewEcommerce.Models;
using InterviewEcommerce.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
 
namespace InterviewEcommerce.Controllers;

public sealed class AccountController : Controller
{
    private readonly IAccountRepository _accounts;
    private readonly ICustomerAccountRepository _customerAccounts;
    private readonly ICustomerRepository _customers;
    private readonly IPasswordHasher<AdminUserModel> _adminPasswordHasher;
    private readonly IPasswordHasher<CustomerAccountModel> _customerPasswordHasher;

    public AccountController(
        IAccountRepository accounts,
        ICustomerAccountRepository customerAccounts,
        ICustomerRepository customers,
        IPasswordHasher<AdminUserModel> adminPasswordHasher,
        IPasswordHasher<CustomerAccountModel> customerPasswordHasher)
    {
        _accounts = accounts;
        _customerAccounts = customerAccounts;
        _customers = customers;
        _adminPasswordHasher = adminPasswordHasher;
        _customerPasswordHasher = customerPasswordHasher;
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var customerId = HttpContext.Session.GetInt32("CustomerId");
        if (customerId is null)
        {
            return RedirectToAction(nameof(Login));
        }

        var customer = await _customers.GetByIdAsync(customerId.Value);
        return customer is null
            ? RedirectToAction(nameof(Logout))
            : View(customer);
    }

    [HttpGet]
    public IActionResult Login()
    {
        if (HttpContext.Session.GetInt32("AdminId") is not null)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        if (HttpContext.Session.GetInt32("CustomerId") is not null)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new LoginModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var admin = await _accounts.GetByEmailAsync(model.Email.Trim());
        if (admin is not null &&
            _adminPasswordHasher.VerifyHashedPassword(admin, admin.PasswordHash, model.Password)
                != PasswordVerificationResult.Failed)
        {
            RemoveCustomerSession();
            HttpContext.Session.SetInt32("AdminId", admin.Id);
            HttpContext.Session.SetString("AdminName", admin.Name);
            HttpContext.Session.SetString("AdminRole", admin.Role);
            return RedirectToAction("Index", "Dashboard");
        }

        var customer = await _customerAccounts.GetByEmailAsync(model.Email.Trim());
        if (customer is not null &&
            _customerPasswordHasher.VerifyHashedPassword(customer, customer.PasswordHash, model.Password)
                != PasswordVerificationResult.Failed)
        {
            SignInCustomer(customer);
            return RedirectToAction("Index", "Home");
        }

        ModelState.AddModelError(string.Empty, "Email or password is incorrect.");
        return View(model);
    }

    [HttpGet]
    public IActionResult Register()
    {
        if (HttpContext.Session.GetInt32("AdminId") is not null)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        if (HttpContext.Session.GetInt32("CustomerId") is not null)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new RegisterModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var account = new CustomerAccountModel
        {
            Name = model.Name.Trim(),
            Email = model.Email.Trim()
        };
        var passwordHash = _customerPasswordHasher.HashPassword(account, model.Password);

        try
        {
            account.CustomerId = await _customerAccounts.RegisterAsync(model, passwordHash);
        }
        catch (MySqlException exception) when (exception.Number == 1062)
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
            return View(model);
        }

        SignInCustomer(account);
        TempData["Success"] = "Your account is ready. Welcome!";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public async Task<IActionResult> Setup()
    {
        if (HttpContext.Session.GetInt32("AdminId") is not null)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        if (HttpContext.Session.GetInt32("CustomerId") is not null)
        {
            return RedirectToAction("Index", "Home");
        }

        if (await _accounts.HasUsersAsync())
        {
            return RedirectToAction(nameof(Login));
        }

        return View(new AdminSetupModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Setup(AdminSetupModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new AdminUserModel
        {
            Name = model.Name.Trim(),
            Email = model.Email.Trim(),
            Role = "Admin"
        };
        user.PasswordHash = _adminPasswordHasher.HashPassword(user, model.Password);

        if (!await _accounts.CreateInitialAdminAsync(user))
        {
            return RedirectToAction(nameof(Login));
        }

        HttpContext.Session.Clear();
        HttpContext.Session.SetInt32("AdminId", user.Id);
        HttpContext.Session.SetString("AdminName", user.Name);
        HttpContext.Session.SetString("AdminRole", user.Role);
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult SwitchToCustomer()
    {
        RemoveAdminSession();
        return RedirectToAction(nameof(Login));
    }

    private void SignInCustomer(CustomerAccountModel customer)
    {
        HttpContext.Session.Remove("AdminId");
        HttpContext.Session.Remove("AdminName");
        HttpContext.Session.Remove("AdminRole");
        HttpContext.Session.SetInt32("CustomerId", customer.CustomerId);
        HttpContext.Session.SetString("CustomerName", customer.Name);
        HttpContext.Session.SetString("CustomerEmail", customer.Email);
    }

    private void RemoveCustomerSession()
    {
        HttpContext.Session.Remove("CustomerId");
        HttpContext.Session.Remove("CustomerName");
        HttpContext.Session.Remove("CustomerEmail");
    }

    private void RemoveAdminSession()
    {
        HttpContext.Session.Remove("AdminId");
        HttpContext.Session.Remove("AdminName");
        HttpContext.Session.Remove("AdminRole");
    }
}
