using InterviewEcommerce.Data;
using InterviewEcommerce.Repositories;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);
var hasHttpsUrl = builder.Configuration["urls"]?
    .Split(';', StringSplitOptions.RemoveEmptyEntries)
    .Any(url => Uri.TryCreate(url, UriKind.Absolute, out var address) &&
        address.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) == true;

// The app is run directly from the CLI here, where the Windows Event Log
// provider may not have permission to write and can interrupt request logs.
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

builder.Services.AddControllersWithViews();

// Keep this project's data-protection keys local to the app. This avoids
// loading keys encrypted for another Windows user or machine profile.
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, ".keys")));

builder.Services.AddScoped<DBConnection>();

builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddScoped<IAccountRepository, AccountRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<ICustomerAccountRepository, CustomerAccountRepository>();
builder.Services.AddScoped<Microsoft.AspNetCore.Identity.IPasswordHasher<InterviewEcommerce.Models.AdminUserModel>,
    Microsoft.AspNetCore.Identity.PasswordHasher<InterviewEcommerce.Models.AdminUserModel>>();
builder.Services.AddScoped<Microsoft.AspNetCore.Identity.IPasswordHasher<InterviewEcommerce.Models.CustomerAccountModel>,
    Microsoft.AspNetCore.Identity.PasswordHasher<InterviewEcommerce.Models.CustomerAccountModel>>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

if (!app.Environment.IsDevelopment() || hasHttpsUrl)
{
    app.UseHttpsRedirection();
}

app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
