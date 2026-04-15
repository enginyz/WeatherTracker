using WeatherTracker.Entities;

namespace WeatherTracker.DataAccess;

public interface IWeatherRepository
{
    Task<WeatherRecord?> GetByIdAsync(string id);
    Task<WeatherRecord?> GetByCityAndDateAsync(string city, DateTime date);
    Task<WeatherRecord?> GetByCityAndTimestampAsync(string city, DateTime timestamp);
    Task<IEnumerable<WeatherRecord>> GetByCityAsync(string city, int limit = 10);
    Task<IEnumerable<WeatherRecord>> GetAllAsync(int page = 1, int pageSize = 20);
    Task<WeatherRecord> CreateAsync(WeatherRecord record);
    Task<WeatherRecord> UpsertByCityAndTimestampAsync(WeatherRecord record);
    Task<bool> UpdateAsync(string id, WeatherRecord record);
    Task<bool> DeleteAsync(string id);
    Task<bool> ExistsAsync(string city, DateTime date);
}
