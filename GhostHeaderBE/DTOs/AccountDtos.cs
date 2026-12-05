using System.ComponentModel.DataAnnotations;

namespace GameApi.DTOs;

/// <summary>GET /api/accounts/me. Không bao giờ chứa PasswordHash. CreatedAt mang Kind = Utc (JSON có chữ Z).</summary>
public sealed record AccountMeResponse(int Id, string Username, string Role, string AccountCode, int Balance, DateTime CreatedAt);

public sealed class ChangePasswordRequest
{
    [Required(ErrorMessage = "Mật khẩu hiện tại là bắt buộc.")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu mới là bắt buộc.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu mới phải từ 6 đến 100 ký tự.")]
    public string NewPassword { get; set; } = string.Empty;
}
