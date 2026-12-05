namespace GameApi.Models;

/// <summary>
/// Bảng TopupOrders: đơn nạp. Amount và XuReceived được chép từ gói lúc đặt, nên đổi giá gói
/// về sau không làm sai các đơn cũ.
/// </summary>
public sealed class TopupOrder
{
    public int Id { get; set; }

    /// <summary>Người nạp.</summary>
    public int AccountId { get; set; }
    public Account? Account { get; set; }

    public int PackageId { get; set; }
    public TopupPackage? Package { get; set; }

    public int Amount { get; set; }
    public int XuReceived { get; set; }

    /// <summary>Nội dung chuyển khoản = AccountCode của người nạp.</summary>
    public required string TransferContent { get; set; }

    public TopupStatus Status { get; set; } = TopupStatus.Pending;

    /// <summary>Lý do từ chối (chỉ có khi Rejected).</summary>
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }

    /// <summary>Admin đã duyệt / từ chối đơn (rỗng khi còn Pending hoặc người chơi tự hủy).</summary>
    public int? ProcessedById { get; set; }
    public Account? ProcessedBy { get; set; }
}
