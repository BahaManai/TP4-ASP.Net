using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Repositories;
using ASPCoreFirstApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Services;

public class MovieService : IMovieService
{
    private readonly IMovieRepository _movieRepository;
    private readonly IGenericRepository<Genre, CatalogDbContext> _genreRepository;

    public MovieService(
        IMovieRepository movieRepository,
        IGenericRepository<Genre, CatalogDbContext> genreRepository)
    {
        _movieRepository = movieRepository;
        _genreRepository = genreRepository;
    }

    // 1. Lister les films d'un genre choisi par l'utilisateur
    public Task<List<Movie>> GetByGenreNameAsync(string genreName)
        => _movieRepository.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.Genre != null && m.Genre.Name == genreName)
            .OrderBy(m => m.Name)
            .ToListAsync();

    // 2. Lister tous les films par ordre croissant du nom, puis (ThenBy) du genre
    public Task<List<Movie>> GetAllOrderedByNameThenGenreAsync()
        => _movieRepository.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Genre!.Name)
            .ToListAsync();

    // 3. Récupérer les films par GenreId
    public Task<List<Movie>> GetByGenreIdAsync(Guid genreId)
        => _movieRepository.GetByGenreAsync(genreId);

    // 4. Lister les films disponibles d'un genre, avec tri et pagination
    public async Task<PagedResultVm<Movie>> GetAvailableByGenrePagedAsync(
        Guid genreId,
        string? sortOrder = null,
        int page = 1,
        int pageSize = 5)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = BuildAvailableByGenreQuery(genreId, sortOrder);
        var totalCount = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResultVm<Movie>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public string GetAvailableByGenrePagedSql(
        Guid genreId,
        string? sortOrder = null,
        int page = 1,
        int pageSize = 5)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        return BuildAvailableByGenreQuery(genreId, sortOrder)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToQueryString();
    }

    // 5. Projection vers MovieListItemVm sans exposer l'entité Movie
    public Task<List<MovieListItemVm>> GetMovieListAsync()
        => _movieRepository.Query()
            .AsNoTracking()
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm
            {
                Id = m.Id,
                Name = m.Name,
                GenreName = m.Genre != null ? m.Genre.Name : string.Empty,
                IsAvailable = m.IsAvailable
            })
            .ToListAsync();

    // 6. Nombre de films par genre, trié par effectif décroissant, y compris les genres sans film
    public async Task<List<GenreMovieCountVm>> GetMovieCountByGenreAsync()
    {
        var genres = await _genreRepository.GetAllAsync();
        var countsByGenre = await _movieRepository.Query()
            .AsNoTracking()
            .GroupBy(m => m.GenreId)
            .Select(g => new { GenreId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.GenreId, x => x.Count);

        return genres
            .Select(g => new GenreMovieCountVm
            {
                GenreId = g.Id,
                GenreName = g.Name,
                MovieCount = countsByGenre.GetValueOrDefault(g.Id, 0)
            })
            .OrderByDescending(x => x.MovieCount)
            .ThenBy(x => x.GenreName)
            .ToList();
    }

    // 7. Recherche dynamique avec filtres optionnels insensible à la casse
    public Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable)
    {
        var query = _movieRepository.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(term));
        }

        if (genreId.HasValue)
        {
            query = query.Where(m => m.GenreId == genreId.Value);
        }

        if (onlyAvailable)
        {
            query = query.Where(m => m.IsAvailable);
        }

        return query.OrderBy(m => m.Name).ToListAsync();
    }

    // CRUD & affichage paginé
    public async Task<PagedResultVm<Movie>> GetPagedAsync(string? sortOrder, int page = 1, int pageSize = 5)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        IQueryable<Movie> query = _movieRepository.Query()
            .AsNoTracking()
            .Include(m => m.Genre);

        query = ApplySort(query, sortOrder);

        var totalCount = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResultVm<Movie>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public Task<Movie?> GetByIdAsync(int id)
        => _movieRepository.GetByIdAsync(id);

    public Task<Movie?> GetByIdWithGenreAsync(int id)
        => _movieRepository.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);

    public async Task CreateAsync(Movie movie)
    {
        movie.IsAvailable = true;
        await _movieRepository.AddAsync(movie);
        await _movieRepository.SaveChangesAsync();
    }

    public async Task UpdateAsync(Movie movie)
    {
        var existing = await _movieRepository.GetByIdAsync(movie.Id);
        if (existing is null) return;

        existing.Name = movie.Name;
        existing.GenreId = movie.GenreId;
        existing.IsAvailable = movie.IsAvailable;
        await _movieRepository.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var movie = await _movieRepository.GetByIdAsync(id);
        if (movie is null) return;

        _movieRepository.Remove(movie);
        await _movieRepository.SaveChangesAsync();
    }

    private IQueryable<Movie> BuildAvailableByGenreQuery(Guid genreId, string? sortOrder)
    {
        var query = _movieRepository.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.IsAvailable && m.GenreId == genreId);

        return ApplySort(query, sortOrder);
    }

    private static IQueryable<Movie> ApplySort(IQueryable<Movie> query, string? sortOrder)
        => sortOrder switch
        {
            "name_desc" => query.OrderByDescending(m => m.Name),
            "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
            _ => query.OrderBy(m => m.Name)
        };
}
