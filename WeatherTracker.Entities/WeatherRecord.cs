using MongoDB.Bson.Serialization.Attributes;
using WeatherTracker.Common;

namespace WeatherTracker.Entities;

public class WeatherRecord : BaseEntity, ISearchable
{
    [BsonElement("city")]
    public string City { get; set; } = string.Empty;

    [BsonElement("date")]
    public DateTime Date { get; set; }

    [BsonElement("temperature")]
    public double Temperature { get; set; }

    [BsonElement("humidity")]
    public int Humidity { get; set; }

    [BsonElement("precipitation")]
    public string Precipitation { get; set; } = string.Empty;

    [BsonElement("description")]
    public string Description { get; set; } = string.Empty;

    [BsonElement("windSpeed")]
    public double WindSpeed { get; set; }

    [BsonElement("feelsLike")]
    public double FeelsLike { get; set; }

    [BsonElement("precipitationProbability")]
    public double PrecipitationProbability { get; set; }

    public string GetSearchableText()
    {
        return $"{City} {Precipitation} {Description}".ToLowerInvariant();
    }
}
