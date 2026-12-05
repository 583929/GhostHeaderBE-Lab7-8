namespace GameApi.Models;

/// <summary>Bảng Roles: Admin (1), Player (2). 1 Role – n Accounts.</summary>
public sealed class Role
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public ICollection<Account> Accounts { get; set; } = new List<Account>();
}
