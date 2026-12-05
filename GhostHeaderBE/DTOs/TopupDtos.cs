using System.ComponentModel.DataAnnotations;
using GameApi.Models;

namespace GameApi.DTOs;

/// <summary>GET /api/topup-packages. TotalXu = Xu + BonusXu, tính khi trả về (không lưu thành cột).</summary>
public sealed record TopupPackageResponse(int Id, string Name, int Price, int Xu, int BonusXu, int TotalXu);

public sealed class CreateTopupRequest
{
    [Required(ErrorMessage = "Hãy chọn gói nạp.")]
    public int? PackageId { get; set; }
}

/// <summary>Đơn nạp của người chơi. Status ra JSON dạng chữ ("Pending"…). Giờ mang Kind = Utc.</summary>
public sealed record TopupOrderResponse(
    int Id,
    int PackageId,
    string PackageName,
    int Amount,
    int XuReceived,
    string TransferContent,
    TopupStatus Status,
    string? Note,
    DateTime CreatedAt,
    DateTime? ProcessedAt);
