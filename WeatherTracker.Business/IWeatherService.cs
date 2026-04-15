using WeatherTracker.Common;
using WeatherTracker.Dtos;
using WeatherTracker.Entities;

namespace WeatherTracker.Business;

public interface IWeatherService
{
    Task<ServiceResponse<WeatherResponseDto>> GetWeatherAsync(WeatherRequestDto request);
    Task<ServiceResponse<WeatherResponseDto>> GetWeatherByCityAsync(string city);
    Task<ServiceResponse<List<WeatherResponseDto>>> GetWeatherHistoryAsync(string city, int days = 7);
    Task<ServiceResponse<WeatherRecord>> SaveWeatherRecordAsync(WeatherRecord record);
}
