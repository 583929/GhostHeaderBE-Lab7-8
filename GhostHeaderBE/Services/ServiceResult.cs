namespace GameApi.Services;

/// <summary>Kết quả nghiệp vụ: Ok hoặc một lỗi kèm câu thông báo. Controller đổi thành mã HTTP.</summary>
public enum ServiceStatus
{
    Ok,
    BadRequest,
    NotFound,
    Conflict
}

public sealed class ServiceResult<T>
{
    private ServiceResult(ServiceStatus status, T? value, string? message)
    {
        Status = status;
        Value = value;
        Message = message;
    }

    public ServiceStatus Status { get; }
    public T? Value { get; }
    public string? Message { get; }

    public static ServiceResult<T> Ok(T value) => new(ServiceStatus.Ok, value, null);

    public static ServiceResult<T> Fail(ServiceStatus status, string message) => new(status, default, message);
}
