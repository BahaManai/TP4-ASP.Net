using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Services;
using ASPCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ASPCoreFirstApp.Controllers;

[Authorize]
public class RentalController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IRentalService _rentalService;
    private readonly ICustomerService _customerService;

    public RentalController(
        UserManager<ApplicationUser> userManager,
        IRentalService rentalService,
        ICustomerService customerService)
    {
        _userManager = userManager;
        _rentalService = rentalService;
        _customerService = customerService;
    }

    [HttpPost("Rental/Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return Challenge();

        if (user.CustomerId is null)
        {
            var customer = new Customer
            {
                Name = user.Email ?? user.UserName ?? "Client",
                Email = user.Email,
                MembershipTypeId = 1
            };
            await _customerService.CreateAsync(customer);
            user.CustomerId = customer.Id;
            await _userManager.UpdateAsync(user);
        }

        var result = await _rentalService.RentAsync(movieId, user.CustomerId.Value);
        if (!result.Success)
        {
            TempData["RentError"] = result.Error;
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }

        TempData["RentSuccess"] = "Film loué avec succès.";
        return RedirectToAction(nameof(MesLocations));
    }

    [HttpGet]
    public async Task<IActionResult> MesLocations()
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        var user = await _userManager.FindByIdAsync(userId);
        if (user?.CustomerId is null)
        {
            ViewBag.RentSuccess = TempData["RentSuccess"];
            return View(new List<RentalHistoryItemVm>());
        }

        ViewBag.RentSuccess = TempData["RentSuccess"];
        var history = await _rentalService.GetRentalHistoryAsync(user.CustomerId.Value);
        return View(history);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        var user = await _userManager.FindByIdAsync(userId);
        if (user?.CustomerId is null)
            return Forbid();

        var (status, details) = await _rentalService.GetRentalDetailsForCustomerAsync(id, user.CustomerId.Value);
        return status switch
        {
            RentalAccessStatus.NotFound => NotFound(),
            RentalAccessStatus.Forbidden => Forbid(),
            _ => View(details)
        };
    }
}
