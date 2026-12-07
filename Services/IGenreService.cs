using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Services;

public interface IGenreService
{
    Task<List<Genre>> GetAllOrderedAsync();
    Task CreateAsync(Genre genre);

    // I.5 Requête 8
    Task<bool> CanDeleteGenreAsync(Guid genreId);
}
