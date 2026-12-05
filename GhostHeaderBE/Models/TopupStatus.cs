namespace GameApi.Models;

/// <summary>
/// Trạng thái đơn nạp. Đơn mới luôn là Pending; chỉ Pending mới được duyệt, từ chối hoặc hủy.
/// Approved, Rejected, Cancelled là trạng thái cuối. Lưu xuống MySQL dạng chữ (xem AppDbContext).
/// </summary>
public enum TopupStatus
{
    Pending,
    Approved,
    Rejected,
    Cancelled
}
