using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.ViewModels;

namespace ASPCoreFirstApp.Services;

public interface IMovieService
{
    // I.4 Requêtes 1 à 4
    Task<List<Movie>> GetByGenreNameAsync(string genreName);
    Task<List<Movie>> GetAllOrderedByNameThenGenreAsync();
    Task<List<Movie>> GetByGenreIdAsync(Guid genreId);
    Task<PagedResultVm<Movie>> GetAvailableByGenrePagedAsync(Guid genreId, string? sortOrder = null, int page = 1, int pageSize = 5);
    string GetAvailableByGenrePagedSql(Guid genreId, string? sortOrder = null, int page = 1, int pageSize = 5);

    // I.5 Requêtes 5 à 7
    Task<List<MovieListItemVm>> GetMovieListAsync();
    Task<List<GenreMovieCountVm>> GetMovieCountByGenreAsync();
    Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable);

    // CRUD & liste paginée pour MovieController
    Task<PagedResultVm<Movie>> GetPagedAsync(string? sortOrder, int page = 1, int pageSize = 5);
    Task<Movie?> GetByIdAsync(int id);
    Task<Movie?> GetByIdWithGenreAsync(int id);
    Task CreateAsync(Movie movie);
    Task UpdateAsync(Movie movie);
    Task DeleteAsync(int id);
}
