using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ASPCoreFirstApp.Controllers;

[Authorize(Roles = "Admin")]
public class CustomerController : Controller
{
    private readonly ICustomerService _customerService;
    private readonly ILogger<CustomerController> _logger;

    public CustomerController(ICustomerService customerService, ILogger<CustomerController> logger)
    {
        _customerService = customerService;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var includeSql = _customerService.GetIncludeSql();
        var projectionSql = _customerService.GetProjectionSql();

        _logger.LogInformation("SQL avec Include:\n{Sql}", includeSql);
        _logger.LogInformation("SQL avec projection Select:\n{Sql}", projectionSql);

        ViewBag.IncludeSql = includeSql;
        ViewBag.ProjectionSql = projectionSql;
        return View(await _customerService.GetAllWithMembershipAsync());
    }

    public async Task<IActionResult> Create()
    {
        await LoadMembershipsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer customer)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Errors = ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage)
                .Where(message => !string.IsNullOrWhiteSpace(message))
                .ToList();
            await LoadMembershipsAsync(customer.MembershipTypeId);
            return View(customer);
        }

        await _customerService.CreateAsync(customer);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMembershipsAsync(int? selectedId = null)
    {
        ViewBag.Memberships = new SelectList(
            await _customerService.GetMembershipsOrderedAsync(),
            "Id",
            "Name",
            selectedId);
    }
}
