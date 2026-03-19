namespace Ecommerce.DTOs.Common;

public class ResponseDto<T>
{
    public bool IsSuccess { get; set; } = true;
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public List<string> Errors { get; set; } = new();

    public static ResponseDto<T> Success(T data, string message = "")
    {
        return new ResponseDto<T>
        {
            IsSuccess = true,
            Data = data,
            Message = message
        };
    }

    public static ResponseDto<T> Failure(string error, string message = "")
    {
        return new ResponseDto<T>
        {
            IsSuccess = false,
            Message = message,
            Errors = new List<string> { error }
        };
    }

    public static ResponseDto<T> Failure(List<string> errors, string message = "")
    {
        return new ResponseDto<T>
        {
            IsSuccess = false,
            Message = message,
            Errors = errors
        };
    }
}

