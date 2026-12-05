using GameApi.Data;
using GameApi.DTOs;
using GameApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GameApi.Services;

public enum ChangePasswordResult
{
    Changed,
    WrongCurrentPassword,
    AccountNotFound
}

public sealed class AccountService(AppDbContext db)
{
    private readonly PasswordHasher<Account> passwordHasher = new();

    public async Task<AccountMeResponse?> GetMeAsync(int accountId)
    {
        var account = await db.Accounts
            .AsNoTracking()
            .Include(item => item.Role)
            .SingleOrDefaultAsync(item => item.Id == accountId);

        return account is null
            ? null
            : new AccountMeResponse(
                account.Id,
                account.Username,
                account.Role?.Name ?? string.Empty,
                account.AccountCode,
                account.Balance,
                Utc.Mark(account.CreatedAt));
    }

    public async Task<ChangePasswordResult> ChangePasswordAsync(int accountId, ChangePasswordRequest request)
    {
        var account = await db.Accounts.SingleOrDefaultAsync(item => item.Id == accountId);
        if (account is null)
            return ChangePasswordResult.AccountNotFound;

        if (passwordHasher.VerifyHashedPassword(account, account.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
            return ChangePasswordResult.WrongCurrentPassword;

        account.PasswordHash = passwordHasher.HashPassword(account, request.NewPassword);
        await db.SaveChangesAsync();
        return ChangePasswordResult.Changed;
    }
}
