using InterviewEcommerce.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace InterviewEcommerce.Controllers;

public sealed class DashboardController : AdminController
{
    private readonly IDashboardRepository _dashboard;

    public DashboardController(IDashboardRepository dashboard)
    {
        _dashboard = dashboard;
    }

    public async Task<IActionResult> Index()
    {
        return View("~/Views/Dashboard.cshtml", await _dashboard.GetSummaryAsync());
    }
}
