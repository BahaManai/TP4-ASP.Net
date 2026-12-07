using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace ASPCoreFirstApp.Controllers;

public class GenreController : Controller
{
    private readonly IGenreService _genreService;

    public GenreController(IGenreService genreService) => _genreService = genreService;

    public async Task<IActionResult> Index()
        => View(await _genreService.GetAllOrderedAsync());

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid) return View(genre);

        await _genreService.CreateAsync(genre);
        return RedirectToAction(nameof(Index));
    }
}
