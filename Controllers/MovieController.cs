using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Services;
using ASPCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ASPCoreFirstApp.Controllers;

public class MovieController : Controller
{
    private readonly IMovieService _movieService;
    private readonly IGenreService _genreService;
    private readonly ICustomerService _customerService;
    private readonly IRentalService _rentalService;
    private readonly IReviewService _reviewService;

    public MovieController(
        IMovieService movieService,
        IGenreService genreService,
        ICustomerService customerService,
        IRentalService rentalService,
        IReviewService reviewService)
    {
        _movieService = movieService;
        _genreService = genreService;
        _customerService = customerService;
        _rentalService = rentalService;
        _reviewService = reviewService;
    }

    public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
    {
        ViewBag.NameSortParam = string.IsNullOrEmpty(sortOrder) ? "name_desc" : "";
        ViewBag.GenreSortParam = sortOrder == "genre" ? "genre_desc" : "genre";

        var result = await _movieService.GetPagedAsync(sortOrder, page, pageSize);

        ViewBag.Page = result.Page;
        ViewBag.PageSize = result.PageSize;
        ViewBag.TotalPages = result.TotalPages;
        ViewBag.SortOrder = sortOrder;
        return View(result.Items);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id is null) return NotFound();
        var movie = await _movieService.GetByIdWithGenreAsync(id.Value);
        if (movie is null) return NotFound();

        ViewBag.Customers = new SelectList(
            await _customerService.GetAllOrderedAsync(),
            "Id",
            "Name");
        ViewBag.RentError = TempData["RentError"];
        ViewBag.ReviewError = TempData["ReviewError"];

        var reviews = await _reviewService.GetByMovieAsync(movie.Id);
        var averageRating = await _reviewService.GetAverageRatingAsync(movie.Id);
        var viewModel = new MovieDetailsViewModel
        {
            Movie = movie,
            Reviews = reviews,
            AverageRating = averageRating
        };
        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(
        int movieId,
        int rating,
        string comment,
        string? tags,
        string? language,
        bool spoiler)
    {
        if (rating < 1 || rating > 5)
        {
            TempData["ReviewError"] = "La note doit être comprise entre 1 et 5.";
            return RedirectToAction(nameof(Details), new { id = movieId });
        }

        if (string.IsNullOrWhiteSpace(comment))
        {
            TempData["ReviewError"] = "Le commentaire est obligatoire.";
            return RedirectToAction(nameof(Details), new { id = movieId });
        }

        await _reviewService.AddAsync(new MovieReview
        {
            MovieId = movieId,
            Rating = rating,
            Comment = comment.Trim(),
            Tags = string.IsNullOrWhiteSpace(tags)
                ? new List<string>()
                : tags.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(tag => tag.Trim())
                    .ToList(),
            Language = string.IsNullOrWhiteSpace(language) ? null : language.Trim(),
            Spoiler = spoiler,
            CreatedAt = DateTime.UtcNow
        });

        return RedirectToAction(nameof(Details), new { id = movieId });
    }

    public async Task<IActionResult> Create()
    {
        await LoadGenresAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        await _movieService.CreateAsync(movie);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        var result = await _rentalService.RentAsync(id, customerId);
        if (!result.Success)
        {
            TempData["RentError"] = result.Error;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();
        var movie = await _movieService.GetByIdAsync(id.Value);
        if (movie is null) return NotFound();

        await LoadGenresAsync(movie.GenreId);
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId,IsAvailable")] Movie movie)
    {
        if (id != movie.Id) return NotFound();
        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        await _movieService.UpdateAsync(movie);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null) return NotFound();
        var movie = await _movieService.GetByIdWithGenreAsync(id.Value);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _movieService.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadGenresAsync(Guid? selectedGenreId = null)
    {
        ViewBag.GenreId = new SelectList(
            await _genreService.GetAllOrderedAsync(),
            "Id", "Name", selectedGenreId);
    }
}
