namespace GameApi.Models;

public sealed class Account
{
    public int Id { get; set; }
    public required string Username { get; set; }
    public required string PasswordHash { get; set; }

    /// <summary>Mã tài khoản GA + 6 ký tự, dùng làm nội dung chuyển khoản (Lab 7).</summary>
    public required string AccountCode { get; set; }

    /// <summary>Số Xu. Chỉ tăng khi admin duyệt đơn nạp, không có API sửa thẳng.</summary>
    public int Balance { get; set; }

    public int RoleId { get; set; } = AppRoles.PlayerId;
    public Role? Role { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Character> Characters { get; set; } = new List<Character>();

    /// <summary>Các đơn nạp do tài khoản này tạo (người nạp).</summary>
    public ICollection<TopupOrder> TopupOrders { get; set; } = new List<TopupOrder>();
}
