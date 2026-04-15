namespace WeatherTracker.Dtos;

public class WeatherResponseDto
{
    public string City { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public DailyWeatherDto Daily { get; set; } = new();
    public List<HourlyWeatherDto> HourlyDetails { get; set; } = new();
    public List<string> Recommendations { get; set; } = new();
}

public class DailyWeatherDto
{
    public double Temperature { get; set; }
    public double TemperatureMin { get; set; }
    public double TemperatureMax { get; set; }
    public int Humidity { get; set; }
    public string Precipitation { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public double WindSpeed { get; set; }
    public double FeelsLike { get; set; }
    public double PrecipitationProbability { get; set; }
    public string Icon { get; set; } = string.Empty;
}

public class HourlyWeatherDto
{
    public DateTime Time { get; set; }
    public double Temperature { get; set; }
    public int Humidity { get; set; }
    public string Precipitation { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public double WindSpeed { get; set; }
    public double PrecipitationProbability { get; set; }
    public string Icon { get; set; } = string.Empty;
}
