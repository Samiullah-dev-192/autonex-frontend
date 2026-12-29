namespace AutoNex.Api.Dtos;

public sealed record OperationResult<T>(T? Value, string? Error, int StatusCode)
{
    public static OperationResult<T> Success(T value)
    {
        return new OperationResult<T>(value, null, StatusCodes.Status200OK);
    }

    public static OperationResult<T> Failure(string error, int statusCode)
    {
        return new OperationResult<T>(default, error, statusCode);
    }
}
