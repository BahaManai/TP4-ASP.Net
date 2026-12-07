using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Repositories;

namespace ASPCoreFirstApp.Services;

public class MongoReviewService : IReviewService
{
    private readonly IReviewRepository _reviewRepository;

    public MongoReviewService(IReviewRepository reviewRepository)
    {
        _reviewRepository = reviewRepository;
    }

    public Task<List<MovieReview>> GetByMovieAsync(int movieId)
        => _reviewRepository.GetByMovieAsync(movieId);

    public Task AddAsync(MovieReview review)
        => _reviewRepository.AddAsync(review);

    public async Task<double> GetAverageRatingAsync(int movieId)
    {
        var reviews = await _reviewRepository.GetByMovieAsync(movieId);
        return reviews.Count == 0 ? 0 : reviews.Average(review => review.Rating);
    }
}
