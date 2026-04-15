using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using WeatherTracker.Entities;

namespace WeatherTracker.DataAccess;

public class MongoDbContext
{
    private readonly IMongoDatabase _database;

    public MongoDbContext(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("MongoDb")
            ?? throw new ArgumentNullException("MongoDb connection string is not configured");

        var databaseName = configuration["MongoDbSettings:DatabaseName"] ?? "WeatherTrackerDb";

        var client = new MongoClient(connectionString);
        _database = client.GetDatabase(databaseName);

        CreateIndexes();
    }

    public IMongoCollection<WeatherRecord> WeatherRecords =>
        _database.GetCollection<WeatherRecord>("weather_records");

    private void CreateIndexes()
    {
        var indexKeysDefinition = Builders<WeatherRecord>.IndexKeys
            .Ascending(x => x.City)
            .Descending(x => x.Date);

        var indexModel = new CreateIndexModel<WeatherRecord>(
            indexKeysDefinition,
            new CreateIndexOptions { Name = "city_date_idx" });

        WeatherRecords.Indexes.CreateOne(indexModel);
    }
}
