using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using GameApi.Data;
using GameApi.DTOs;
using GameApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace GameApi.Services;

public sealed class AuthService(AppDbContext db, IConfiguration configuration, ILogger<AuthService> logger)
{
    // 32 ký tự: chữ in hoa bỏ I, O và số 2–9 bỏ 0, 1 – để người chơi gõ nội dung chuyển khoản đỡ nhầm.
    private const string AccountCodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const string AccountCodePrefix = "GA";
    private const int AccountCodeRandomLength = 6;

    private readonly PasswordHasher<Account> passwordHasher = new();

    /// <summary>Mã tài khoản dạng GA + 6 ký tự ngẫu nhiên (RandomNumberGenerator, không dùng Random).</summary>
    public static string GenerateAccountCode()
    {
        var characters = new char[AccountCodeRandomLength];
        for (var index = 0; index < characters.Length; index++)
            characters[index] = AccountCodeAlphabet[RandomNumberGenerator.GetInt32(AccountCodeAlphabet.Length)];

        return AccountCodePrefix + new string(characters);
    }

    public async Task<RegisterResponse?> RegisterAsync(RegisterRequest request)
    {
        if (await db.Accounts.AnyAsync(account => account.Username == request.Username))
            return null;

        var account = new Account
        {
            Username = request.Username,
            PasswordHash = string.Empty,
            AccountCode = await GenerateUniqueAccountCodeAsync(),
            Balance = 0,
            RoleId = AppRoles.PlayerId // đăng ký luôn là Player, không nhận vai trò từ client
        };
        account.PasswordHash = passwordHasher.HashPassword(account, request.Password);
        db.Accounts.Add(account);
        await db.SaveChangesAsync();

        return new RegisterResponse(account.Id, account.Username, account.AccountCode);
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        var account = await db.Accounts
            .Include(item => item.Role)
            .SingleOrDefaultAsync(item => item.Username == request.Username);
        if (account is null || passwordHasher.VerifyHashedPassword(account, account.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return null;

        var roleName = account.Role?.Name ?? AppRoles.Player;

        var keyText = configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT signing key is not configured.");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyText));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            claims:
            [
                new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
                new Claim(ClaimTypes.Name, account.Username),
                // Lab 7: vai trò nằm trong token. [Authorize(Roles = "Admin")] đọc claim này.
                new Claim(ClaimTypes.Role, roleName)
            ],
            expires: DateTime.UtcNow.AddDays(1),
            signingCredentials: credentials);

        return new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token), account.Username, roleName);
    }

    /// <summary>
    /// Gọi lúc khởi động (Program.cs, ngay sau Migrate): nếu chưa có tài khoản nào là Admin thì tạo
    /// theo mục SeedAdmin trong appsettings.json. Không seed bằng HasData vì mật khẩu băm có muối ngẫu nhiên.
    /// </summary>
    public async Task EnsureAdminAsync()
    {
        if (await db.Accounts.AnyAsync(account => account.RoleId == AppRoles.AdminId))
            return;

        var username = configuration["SeedAdmin:Username"];
        var password = configuration["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Chưa có tài khoản Admin và appsettings.json thiếu mục SeedAdmin (Username, Password).");
            return;
        }

        if (await db.Accounts.AnyAsync(account => account.Username == username))
        {
            // Không tự nâng một tài khoản Player sẵn có lên Admin.
            logger.LogWarning("Không tạo được Admin: tên đăng nhập '{Username}' đã thuộc về một tài khoản khác.", username);
            return;
        }

        var admin = new Account
        {
            Username = username,
            PasswordHash = string.Empty,
            AccountCode = await GenerateUniqueAccountCodeAsync(),
            Balance = 0,
            RoleId = AppRoles.AdminId
        };
        admin.PasswordHash = passwordHasher.HashPassword(admin, password);
        db.Accounts.Add(admin);
        await db.SaveChangesAsync();
        logger.LogInformation("Đã tạo tài khoản Admin '{Username}' từ mục SeedAdmin.", username);
    }

    private async Task<string> GenerateUniqueAccountCodeAsync()
    {
        while (true)
        {
            var code = GenerateAccountCode();
            if (!await db.Accounts.AnyAsync(account => account.AccountCode == code))
                return code;
        }
    }
}
