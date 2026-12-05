using System.ComponentModel.DataAnnotations;

namespace GameApi.DTOs;

// Không có trường role trong RegisterRequest: người dùng không tự chọn vai trò được.
public sealed class RegisterRequest
{
    [Required(ErrorMessage = "Tên đăng nhập là bắt buộc.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Tên đăng nhập phải từ 3 đến 50 ký tự.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải từ 6 đến 100 ký tự.")]
    public string Password { get; set; } = string.Empty;
}

public sealed class LoginRequest
{
    [Required(ErrorMessage = "Tên đăng nhập là bắt buộc.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>Kết quả đăng ký (201): id, username, accountCode.</summary>
public sealed record RegisterResponse(int Id, string Username, string AccountCode);

/// <summary>Kết quả đăng nhập (200): token JWT, username và vai trò (Admin / Player).</summary>
public sealed record LoginResponse(string Token, string Username, string Role);
