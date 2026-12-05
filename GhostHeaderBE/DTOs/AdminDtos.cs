using System.ComponentModel.DataAnnotations;
using GameApi.Models;

namespace GameApi.DTOs;

public sealed class RejectTopupRequest
{
    [Required(ErrorMessage = "Hãy ghi lý do từ chối.")]
    [StringLength(255, MinimumLength = 3, ErrorMessage = "Lý do từ chối phải từ 3 đến 255 ký tự.")]
    public string Note { get; set; } = string.Empty;
}

/// <summary>Đơn nạp cho admin: thêm accountId, username, accountCode của người nạp để đối chiếu.</summary>
public sealed record AdminTopupOrderResponse(
    int Id,
    int AccountId,
    string Username,
    string AccountCode,
    int PackageId,
    string PackageName,
    int Amount,
    int XuReceived,
    string TransferContent,
    TopupStatus Status,
    string? Note,
    DateTime CreatedAt,
    DateTime? ProcessedAt);

public sealed record AdminAccountResponse(
    int Id,
    string Username,
    string Role,
    string AccountCode,
    int Balance,
    int CharacterCount,
    DateTime CreatedAt);

/// <summary>Các trường của CharacterResponse + ownerUsername.</summary>
public sealed record AdminCharacterResponse(
    int Id,
    string Name,
    int ClassId,
    string ClassName,
    int Level,
    int Hp,
    int Attack,
    int Defense,
    int AccountId,
    string OwnerUsername);
