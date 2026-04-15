using System.ComponentModel.DataAnnotations;

namespace WeatherTracker.Dtos;

public class WeatherRequestDto
{
    [Required(ErrorMessage = "Şehir adı zorunludur")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Şehir adı 2-100 karakter arasında olmalıdır")]
    public string City { get; set; } = string.Empty;

    [StringLength(2, MinimumLength = 2, ErrorMessage = "Ülke kodu 2 karakter olmalıdır (örn: TR, FR)")]
    public string? CountryCode { get; set; }

    public DateTime? Date { get; set; }

    public bool IncludeHourlyDetails { get; set; } = false;
}
