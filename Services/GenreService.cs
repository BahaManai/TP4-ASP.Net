using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Services;

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre, CatalogDbContext> _genreRepository;
    private readonly IMovieRepository _movieRepository;

    public GenreService(
        IGenericRepository<Genre, CatalogDbContext> genreRepository,
        IMovieRepository movieRepository)
    {
        _genreRepository = genreRepository;
        _movieRepository = movieRepository;
    }

    public Task<List<Genre>> GetAllOrderedAsync()
        => _genreRepository.Query()
            .AsNoTracking()
            .OrderBy(g => g.Name)
            .ToListAsync();

    public async Task CreateAsync(Genre genre)
    {
        await _genreRepository.AddAsync(genre);
        await _genreRepository.SaveChangesAsync();
    }

    // 8. Vrai uniquement si le genre ne contient aucun film
    public async Task<bool> CanDeleteGenreAsync(Guid genreId)
        => !await _movieRepository.Query().AnyAsync(m => m.GenreId == genreId);
}
