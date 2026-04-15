using MongoDB.Driver;
using WeatherTracker.Entities;

namespace WeatherTracker.DataAccess;

public class WeatherRepository : IWeatherRepository
{
    private readonly IMongoCollection<WeatherRecord> _collection;

    public WeatherRepository(MongoDbContext context)
    {
        _collection = context.WeatherRecords;
    }

    public async Task<WeatherRecord?> GetByIdAsync(string id)
    {
        return await _collection.Find(x => x.Id == id).FirstOrDefaultAsync();
    }

    public async Task<WeatherRecord?> GetByCityAndDateAsync(string city, DateTime date)
    {
        var startOfDay = date.Date;
        var endOfDay = startOfDay.AddDays(1);

        var filter = Builders<WeatherRecord>.Filter.And(
            Builders<WeatherRecord>.Filter.Eq(x => x.City, city.ToLowerInvariant()),
            Builders<WeatherRecord>.Filter.Gte(x => x.Date, startOfDay),
            Builders<WeatherRecord>.Filter.Lt(x => x.Date, endOfDay)
        );

        return await _collection.Find(filter).FirstOrDefaultAsync();
    }

    public async Task<WeatherRecord?> GetByCityAndTimestampAsync(string city, DateTime timestamp)
    {
        var normalizedCity = city.ToLowerInvariant();
        return await _collection
            .Find(x => x.City == normalizedCity && x.Date == timestamp)
            .FirstOrDefaultAsync();
    }

    public async Task<IEnumerable<WeatherRecord>> GetByCityAsync(string city, int limit = 10)
    {
        return await _collection
            .Find(x => x.City == city.ToLowerInvariant())
            .SortByDescending(x => x.Date)
            .Limit(limit)
            .ToListAsync();
    }

    public async Task<IEnumerable<WeatherRecord>> GetAllAsync(int page = 1, int pageSize = 20)
    {
        var skip = (page - 1) * pageSize;

        return await _collection
            .Find(_ => true)
            .SortByDescending(x => x.Date)
            .Skip(skip)
            .Limit(pageSize)
            .ToListAsync();
    }

    public async Task<WeatherRecord> CreateAsync(WeatherRecord record)
    {
        record.City = record.City.ToLowerInvariant();
        await _collection.InsertOneAsync(record);
        return record;
    }

    public async Task<WeatherRecord> UpsertByCityAndTimestampAsync(WeatherRecord record)
    {
        record.City = record.City.ToLowerInvariant();
        var filter = Builders<WeatherRecord>.Filter.And(
            Builders<WeatherRecord>.Filter.Eq(x => x.City, record.City),
            Builders<WeatherRecord>.Filter.Eq(x => x.Date, record.Date)
        );

        var update = Builders<WeatherRecord>.Update
            .Set(x => x.City, record.City)
            .Set(x => x.Date, record.Date)
            .Set(x => x.Temperature, record.Temperature)
            .Set(x => x.Humidity, record.Humidity)
            .Set(x => x.Precipitation, record.Precipitation)
            .Set(x => x.Description, record.Description)
            .Set(x => x.WindSpeed, record.WindSpeed)
            .Set(x => x.FeelsLike, record.FeelsLike)
            .Set(x => x.PrecipitationProbability, record.PrecipitationProbability)
            .Set(x => x.CreatedAt, DateTime.UtcNow);

        var options = new UpdateOptions { IsUpsert = true };
        await _collection.UpdateOneAsync(filter, update, options);

        var saved = await _collection.Find(filter).FirstOrDefaultAsync();
        return saved ?? record;
    }

    public async Task<bool> UpdateAsync(string id, WeatherRecord record)
    {
        record.City = record.City.ToLowerInvariant();
        var result = await _collection.ReplaceOneAsync(x => x.Id == id, record);
        return result.ModifiedCount > 0;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var result = await _collection.DeleteOneAsync(x => x.Id == id);
        return result.DeletedCount > 0;
    }

    public async Task<bool> ExistsAsync(string city, DateTime date)
    {
        var record = await GetByCityAndDateAsync(city, date);
        return record != null;
    }
}
