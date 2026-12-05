using GameApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GameApi.Data;

/// <summary>
/// CSDL Lab 7 có 6 bảng: Roles, Accounts, CharacterClasses, Characters, TopupPackages, TopupOrders.
/// Dữ liệu mẫu (Mục 4.2) seed bằng HasData với Id và số liệu cố định – không dùng giờ hiện tại hay
/// giá trị ngẫu nhiên, nếu không mỗi lần tạo migration EF sẽ thấy dữ liệu đổi.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<CharacterClass> CharacterClasses => Set<CharacterClass>();
    public DbSet<Character> Characters => Set<Character>();
    public DbSet<TopupPackage> TopupPackages => Set<TopupPackage>();
    public DbSet<TopupOrder> TopupOrders => Set<TopupOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(role => role.Id);
            entity.Property(role => role.Name).HasMaxLength(20).IsRequired();
            entity.HasIndex(role => role.Name).IsUnique();

            entity.HasData(
                new Role { Id = AppRoles.AdminId, Name = AppRoles.Admin },
                new Role { Id = AppRoles.PlayerId, Name = AppRoles.Player });
        });

        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(account => account.Id);
            entity.Property(account => account.Username).HasMaxLength(50).IsRequired();
            entity.Property(account => account.PasswordHash).HasMaxLength(255).IsRequired();
            entity.Property(account => account.AccountCode).HasMaxLength(10).IsRequired();
            entity.Property(account => account.Balance).HasDefaultValue(0);
            entity.Property(account => account.RoleId).HasDefaultValue(AppRoles.PlayerId);
            entity.Property(account => account.CreatedAt).IsRequired();

            entity.HasIndex(account => account.Username).IsUnique();
            entity.HasIndex(account => account.AccountCode).IsUnique();

            // 1 Role – n Accounts. Không cho xóa vai trò đang có tài khoản dùng.
            entity.HasOne(account => account.Role)
                .WithMany(role => role.Accounts)
                .HasForeignKey(account => account.RoleId)
                .OnDelete(DeleteBehavior.Restrict);

            // 1 Account – n Characters. Xóa tài khoản thì xóa luôn nhân vật (giữ như ASM 1).
            entity.HasMany(account => account.Characters)
                .WithOne(character => character.Account)
                .HasForeignKey(character => character.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CharacterClass>(entity =>
        {
            entity.HasKey(characterClass => characterClass.Id);
            entity.Property(characterClass => characterClass.Name).HasMaxLength(30).IsRequired();
            entity.HasIndex(characterClass => characterClass.Name).IsUnique();

            entity.HasData(
                new CharacterClass { Id = 1, Name = "Warrior", BaseHp = 150, BaseAttack = 12, BaseDefense = 10, HpPerLevel = 20, AttackPerLevel = 3, DefensePerLevel = 3 },
                new CharacterClass { Id = 2, Name = "Mage", BaseHp = 90, BaseAttack = 18, BaseDefense = 4, HpPerLevel = 10, AttackPerLevel = 5, DefensePerLevel = 1 },
                new CharacterClass { Id = 3, Name = "Archer", BaseHp = 110, BaseAttack = 15, BaseDefense = 6, HpPerLevel = 14, AttackPerLevel = 4, DefensePerLevel = 2 });
        });

        modelBuilder.Entity<Character>(entity =>
        {
            entity.HasKey(character => character.Id);
            entity.Property(character => character.Name).HasMaxLength(50).IsRequired();
            entity.Property(character => character.Level).HasDefaultValue(1);
            entity.Property(character => character.CreatedAt).IsRequired();

            // n Characters – 1 CharacterClass. Restrict: không cho xóa lớp đang có nhân vật dùng.
            entity.HasOne(character => character.CharacterClass)
                .WithMany(characterClass => characterClass.Characters)
                .HasForeignKey(character => character.ClassId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TopupPackage>(entity =>
        {
            entity.HasKey(package => package.Id);
            entity.Property(package => package.Name).HasMaxLength(50).IsRequired();

            entity.HasData(
                new TopupPackage { Id = 1, Name = "Gói Đồng", Price = 20000, Xu = 200, BonusXu = 0, IsActive = true },
                new TopupPackage { Id = 2, Name = "Gói Bạc", Price = 50000, Xu = 500, BonusXu = 25, IsActive = true },
                new TopupPackage { Id = 3, Name = "Gói Vàng", Price = 100000, Xu = 1000, BonusXu = 100, IsActive = true },
                new TopupPackage { Id = 4, Name = "Gói Kim Cương", Price = 200000, Xu = 2000, BonusXu = 300, IsActive = true });
        });

        modelBuilder.Entity<TopupOrder>(entity =>
        {
            entity.HasKey(order => order.Id);
            entity.Property(order => order.TransferContent).HasMaxLength(20).IsRequired();
            entity.Property(order => order.Note).HasMaxLength(255);
            entity.Property(order => order.CreatedAt).IsRequired();

            // Lưu enum dạng chữ ("Pending", "Approved", …) để nhìn trong Workbench là hiểu ngay.
            entity.Property(order => order.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            // TopupOrders có 2 khóa ngoại cùng trỏ tới Accounts nên phải cấu hình rõ từng quan hệ.
            // Người nạp: xóa tài khoản thì xóa luôn đơn của họ.
            entity.HasOne(order => order.Account)
                .WithMany(account => account.TopupOrders)
                .HasForeignKey(order => order.AccountId)
                .OnDelete(DeleteBehavior.Cascade);

            // Admin xử lý: chặn xóa tài khoản admin đã từng duyệt đơn (giữ dấu vết).
            entity.HasOne(order => order.ProcessedBy)
                .WithMany()
                .HasForeignKey(order => order.ProcessedById)
                .OnDelete(DeleteBehavior.Restrict);

            // Không cho xóa gói đã có đơn dùng.
            entity.HasOne(order => order.Package)
                .WithMany(package => package.Orders)
                .HasForeignKey(order => order.PackageId)
                .OnDelete(DeleteBehavior.Restrict);

            // Tìm nhanh "tài khoản này có đơn Pending không" và lọc theo trạng thái.
            entity.HasIndex(order => new { order.AccountId, order.Status });
        });
    }
}
