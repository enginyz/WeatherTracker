using Microsoft.AspNetCore.Mvc;
using WeatherTracker.Business;
using WeatherTracker.Common;
using WeatherTracker.Dtos;

namespace WeatherTracker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WeatherController : ControllerBase
{
    private readonly IWeatherService _weatherService;
    private readonly ILogger<WeatherController> _logger;

    public WeatherController(IWeatherService weatherService, ILogger<WeatherController> logger)
    {
        _weatherService = weatherService;
        _logger = logger;
    }

    [HttpGet("{city}")]
    [ProducesResponseType(typeof(ServiceResponse<WeatherResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ServiceResponse<WeatherResponseDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetWeather(string city)
    {
        _logger.LogInformation("Getting weather for city: {City}", city);
        var result = await _weatherService.GetWeatherByCityAsync(city);
        return result.Success ? Ok(result) : StatusCode(result.StatusCode, result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ServiceResponse<WeatherResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ServiceResponse<WeatherResponseDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetWeatherWithOptions([FromBody] WeatherRequestDto request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ServiceResponse<WeatherResponseDto>.FailureResult("Geçersiz istek parametreleri"));
        }

        _logger.LogInformation("Getting weather with options for city: {City}", request.City);
        var result = await _weatherService.GetWeatherAsync(request);
        return result.Success ? Ok(result) : StatusCode(result.StatusCode, result);
    }

    [HttpGet("{city}/history")]
    [ProducesResponseType(typeof(ServiceResponse<List<WeatherResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetWeatherHistory(string city, [FromQuery] int days = 7)
    {
        _logger.LogInformation("Getting weather history for city: {City}, days: {Days}", city, days);
        var result = await _weatherService.GetWeatherHistoryAsync(city, days);
        return result.Success ? Ok(result) : StatusCode(result.StatusCode, result);
    }
}
