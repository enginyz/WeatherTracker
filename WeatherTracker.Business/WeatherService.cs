using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using WeatherTracker.Common;
using WeatherTracker.DataAccess;
using WeatherTracker.Dtos;
using WeatherTracker.Entities;

namespace WeatherTracker.Business;

public class WeatherService : IWeatherService
{
    private readonly IWeatherRepository _repository;
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<WeatherService> _logger;

    public WeatherService(
        IWeatherRepository repository,
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<WeatherService> logger)
    {
        _repository = repository;
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<ServiceResponse<WeatherResponseDto>> GetWeatherAsync(WeatherRequestDto request)
    {
        try
        {
            var displayCity = request.City.Trim();
            var locationKey = BuildLocationKey(request.City, request.CountryCode);
            var targetTimestamp = RoundToHour(request.Date ?? DateTime.UtcNow);
            var cachedForTimestamp = await _repository.GetByCityAndTimestampAsync(locationKey, targetTimestamp);

            if (cachedForTimestamp != null)
            {
                var sameDayRecords = (await _repository.GetByCityAsync(locationKey, 500))
                    .Where(x => x.Date.Date == targetTimestamp.Date)
                    .ToList();
                return ServiceResponse<WeatherResponseDto>.SuccessResult(
                    BuildResponseFromRecords(displayCity, sameDayRecords, request.IncludeHourlyDetails, targetTimestamp));
            }

            var payload = await FetchVisualCrossingPayloadAsync(locationKey, targetTimestamp.Date, targetTimestamp.Date);
            if (string.IsNullOrWhiteSpace(payload))
            {
                return ServiceResponse<WeatherResponseDto>.FailureResult(
                    $"{request.City} için hava durumu verisi alınamadı", 404);
            }

            var parsed = ParseVisualCrossingPayload(payload, locationKey);
            await SaveVisualCrossingDataAsync(locationKey, parsed);

            var savedRecords = (await _repository.GetByCityAsync(locationKey, 500))
                .Where(x => x.Date.Date == targetTimestamp.Date)
                .ToList();
            if (!savedRecords.Any())
            {
                return ServiceResponse<WeatherResponseDto>.FailureResult(
                    $"{request.City} için istenen saatte hava durumu verisi bulunamadı", 404);
            }

            return ServiceResponse<WeatherResponseDto>.SuccessResult(
                BuildResponseFromRecords(displayCity, savedRecords, request.IncludeHourlyDetails, targetTimestamp));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting weather for {City}", request.City);
            return ServiceResponse<WeatherResponseDto>.FailureResult(
                "Hava durumu verisi alınırken bir hata oluştu", 500);
        }
    }

    public async Task<ServiceResponse<WeatherResponseDto>> GetWeatherByCityAsync(string city)
    {
        return await GetWeatherAsync(new WeatherRequestDto { City = city });
    }

    public async Task<ServiceResponse<List<WeatherResponseDto>>> GetWeatherHistoryAsync(string city, int days = 7)
    {
        try
        {
            var normalizedCity = city.Trim().ToLowerInvariant();
            var records = (await _repository.GetByCityAsync(normalizedCity, Math.Max(days * 24, 24))).ToList();
            var response = records
                .GroupBy(r => r.Date.Date)
                .OrderByDescending(g => g.Key)
                .Take(days)
                .Select(g => BuildResponseFromRecords(
                    normalizedCity,
                    g.ToList(),
                    includeHourly: false,
                    g.Key))
                .ToList();

            return ServiceResponse<List<WeatherResponseDto>>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting weather history for {City}", city);
            return ServiceResponse<List<WeatherResponseDto>>.FailureResult(
                "Hava durumu geçmişi alınırken bir hata oluştu", 500);
        }
    }

    public async Task<ServiceResponse<WeatherRecord>> SaveWeatherRecordAsync(WeatherRecord record)
    {
        try
        {
            var savedRecord = await _repository.UpsertByCityAndTimestampAsync(record);
            return ServiceResponse<WeatherRecord>.SuccessResult(savedRecord);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving weather record");
            return ServiceResponse<WeatherRecord>.FailureResult(
                "Hava durumu kaydedilirken bir hata oluştu", 500);
        }
    }

    private async Task<string?> FetchVisualCrossingPayloadAsync(string city, DateTime startDate, DateTime endDate)
    {
        try
        {
            var apiKey = _configuration["WeatherApi:ApiKey"];
            var baseUrl = _configuration["WeatherApi:BaseUrl"];

            if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(baseUrl))
            {
                _logger.LogWarning("Visual Crossing API configuration is missing");
                return null;
            }

            var start = startDate.ToString("yyyy-MM-dd");
            var end = endDate.ToString("yyyy-MM-dd");
            var requestUrl =
                $"{baseUrl.TrimEnd('/')}/timeline/{Uri.EscapeDataString(city)}/{start}/{end}?key={apiKey}&unitGroup=metric&include=hours,days&contentType=json";

            var response = await _httpClient.GetAsync(requestUrl);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Visual Crossing API returned {StatusCode} for {City}", response.StatusCode, city);
                return null;
            }

            return await response.Content.ReadAsStringAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching Visual Crossing payload for {City}", city);
            return null;
        }
    }

    private static VisualCrossingWeatherResponse ParseVisualCrossingPayload(string payload, string city)
    {
        var parsed = JsonConvert.DeserializeObject<VisualCrossingWeatherResponse>(payload);
        if (parsed == null || parsed.Days.Count == 0)
        {
            throw new InvalidOperationException($"Visual Crossing payload parse edilemedi: {city}");
        }

        return parsed;
    }

    private async Task SaveVisualCrossingDataAsync(string city, VisualCrossingWeatherResponse response)
    {
        foreach (var day in response.Days)
        {
            if (!DateTime.TryParse(day.DateTime, out var dayDate))
            {
                continue;
            }

            var dailyRecord = new WeatherRecord
            {
                City = city,
                Date = dayDate,
                Temperature = day.Temperature,
                Humidity = (int)Math.Round(day.Humidity),
                Precipitation = day.Conditions,
                Description = day.Conditions,
                WindSpeed = day.WindSpeed,
                FeelsLike = day.Temperature,
                PrecipitationProbability = day.PrecipitationProbability
            };

            await _repository.UpsertByCityAndTimestampAsync(dailyRecord);

            foreach (var hour in day.Hours)
            {
                if (!TimeSpan.TryParse(hour.DateTime, out var hourTime))
                {
                    continue;
                }

                var hourlyRecord = new WeatherRecord
                {
                    City = city,
                    Date = dayDate.Date.Add(hourTime),
                    Temperature = hour.Temperature,
                    Humidity = (int)Math.Round(hour.Humidity),
                    Precipitation = hour.Conditions,
                    Description = hour.Conditions,
                    WindSpeed = hour.WindSpeed,
                    FeelsLike = hour.Temperature,
                    PrecipitationProbability = hour.PrecipitationProbability
                };

                await _repository.UpsertByCityAndTimestampAsync(hourlyRecord);
            }
        }
    }

    private static WeatherResponseDto BuildResponseFromRecords(
        string city,
        List<WeatherRecord> records,
        bool includeHourly,
        DateTime targetTimestamp)
    {
        var targetRecord = records
            .Where(r => r.Date == targetTimestamp)
            .OrderByDescending(r => r.Date)
            .FirstOrDefault()
            ?? records.Where(r => r.Date.Date == targetTimestamp.Date)
                .OrderBy(r => Math.Abs((r.Date - targetTimestamp).TotalMinutes))
                .First();

        var dayRecords = records.Where(r => r.Date.Date == targetTimestamp.Date).ToList();
        var minTemp = dayRecords.Min(r => r.Temperature);
        var maxTemp = dayRecords.Max(r => r.Temperature);

        var dto = new WeatherResponseDto
        {
            City = city,
            Date = targetRecord.Date,
            Daily = new DailyWeatherDto
            {
                Temperature = targetRecord.Temperature,
                TemperatureMin = minTemp,
                TemperatureMax = maxTemp,
                Humidity = targetRecord.Humidity,
                Precipitation = targetRecord.Precipitation,
                Description = targetRecord.Description,
                WindSpeed = targetRecord.WindSpeed,
                FeelsLike = targetRecord.FeelsLike,
                PrecipitationProbability = targetRecord.PrecipitationProbability,
                Icon = targetRecord.Precipitation
            },
            Recommendations = BuildRecommendations(targetRecord)
        };

        if (includeHourly)
        {
            dto.HourlyDetails = records
                .Where(r => r.Date.Date == targetTimestamp.Date && r.Date.TimeOfDay != TimeSpan.Zero)
                .OrderBy(r => r.Date)
                .Take(24)
                .Select(r => new HourlyWeatherDto
                {
                    Time = r.Date,
                    Temperature = r.Temperature,
                    Humidity = r.Humidity,
                    Precipitation = r.Precipitation,
                    Description = r.Description,
                    WindSpeed = r.WindSpeed,
                    PrecipitationProbability = r.PrecipitationProbability,
                    Icon = r.Precipitation
                })
                .ToList();
        }

        return dto;
    }

    private static DateTime RoundToHour(DateTime dateTime)
    {
        var utc = dateTime.Kind == DateTimeKind.Utc ? dateTime : dateTime.ToUniversalTime();
        return new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, 0, 0, DateTimeKind.Utc);
    }

    private static string BuildLocationKey(string city, string? countryCode)
    {
        var normalizedCity = city.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(countryCode))
        {
            return normalizedCity;
        }

        return $"{normalizedCity},{countryCode.Trim().ToUpperInvariant()}";
    }

    private static List<string> BuildRecommendations(WeatherRecord record)
    {
        var recommendations = new List<string>();
        if (record.PrecipitationProbability > 50)
        {
            recommendations.Add("Yağış ihtimali yüksek, şemsiye almalısın");
        }

        if (recommendations.Count == 0)
        {
            recommendations.Add("Hava koşulları genel olarak normal görünüyor.");
        }

        return recommendations;
    }
}

public class VisualCrossingWeatherResponse
{
    [JsonProperty("address")]
    public string Address { get; set; } = string.Empty;

    [JsonProperty("resolvedAddress")]
    public string ResolvedAddress { get; set; } = string.Empty;

    [JsonProperty("days")]
    public List<VisualCrossingDay> Days { get; set; } = new();
}

public class VisualCrossingDay
{
    [JsonProperty("datetime")]
    public string DateTime { get; set; } = string.Empty;

    [JsonProperty("temp")]
    public double Temperature { get; set; }

    [JsonProperty("tempmin")]
    public double TemperatureMin { get; set; }

    [JsonProperty("tempmax")]
    public double TemperatureMax { get; set; }

    [JsonProperty("humidity")]
    public double Humidity { get; set; }

    [JsonProperty("windspeed")]
    public double WindSpeed { get; set; }

    [JsonProperty("conditions")]
    public string Conditions { get; set; } = string.Empty;

    [JsonProperty("icon")]
    public string Icon { get; set; } = string.Empty;

    [JsonProperty("precipprob")]
    public double PrecipitationProbability { get; set; }

    [JsonProperty("hours")]
    public List<VisualCrossingHour> Hours { get; set; } = new();
}

public class VisualCrossingHour
{
    [JsonProperty("datetime")]
    public string DateTime { get; set; } = string.Empty;

    [JsonProperty("temp")]
    public double Temperature { get; set; }

    [JsonProperty("humidity")]
    public double Humidity { get; set; }

    [JsonProperty("windspeed")]
    public double WindSpeed { get; set; }

    [JsonProperty("conditions")]
    public string Conditions { get; set; } = string.Empty;

    [JsonProperty("icon")]
    public string Icon { get; set; } = string.Empty;

    [JsonProperty("precipprob")]
    public double PrecipitationProbability { get; set; }
}
