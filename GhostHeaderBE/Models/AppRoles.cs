namespace GameApi.Models;

/// <summary>
/// Id và tên 2 vai trò trong bảng Roles (seed bằng HasData). Tên phải trùng đúng chữ hoa / thường
/// với chuỗi trong [Authorize(Roles = ...)] và claim Role trong token.
/// </summary>
public static class AppRoles
{
    public const int AdminId = 1;
    public const int PlayerId = 2;

    public const string Admin = "Admin";
    public const string Player = "Player";
}
