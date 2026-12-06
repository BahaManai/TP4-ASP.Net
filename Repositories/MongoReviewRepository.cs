using ASPCoreFirstApp.Models;
using MongoDB.Driver;

namespace ASPCoreFirstApp.Repositories;

public class MongoReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<MovieReview> _reviews;

    public MongoReviewRepository(IConfiguration configuration)
    {
        var connectionString = configuration["MongoDb:ConnectionString"]
            ?? throw new InvalidOperationException("MongoDb:ConnectionString is not configured.");
        var databaseName = configuration["MongoDb:DatabaseName"]
            ?? throw new InvalidOperationException("MongoDb:DatabaseName is not configured.");

        _reviews = new MongoClient(connectionString)
            .GetDatabase(databaseName)
            .GetCollection<MovieReview>("movieReviews");
    }

    public Task<List<MovieReview>> GetByMovieAsync(int movieId)
        => _reviews.Find(review => review.MovieId == movieId).ToListAsync();

    public Task AddAsync(MovieReview review)
        => _reviews.InsertOneAsync(review);
}
