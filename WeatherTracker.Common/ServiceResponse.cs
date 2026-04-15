namespace WeatherTracker.Common;

public class ServiceResponse<T>
{
    public T? Data { get; set; }
    public bool Success { get; set; } = true;
    public string Message { get; set; } = string.Empty;
    public int StatusCode { get; set; } = 200;

    public static ServiceResponse<T> SuccessResult(T data, string message = "İşlem başarılı")
    {
        return new ServiceResponse<T>
        {
            Data = data,
            Success = true,
            Message = message,
            StatusCode = 200
        };
    }

    public static ServiceResponse<T> FailureResult(string message, int statusCode = 400)
    {
        return new ServiceResponse<T>
        {
            Data = default,
            Success = false,
            Message = message,
            StatusCode = statusCode
        };
    }
}
