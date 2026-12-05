using GameApi.Data;
using GameApi.DTOs;
using GameApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GameApi.Services;

/// <summary>Nạp tiền demo: gói nạp, đơn của người chơi và phần duyệt / từ chối của admin.</summary>
public sealed class TopupService(AppDbContext db)
{
    private const string PackageUnavailableMessage = "Gói nạp không tồn tại hoặc đã ngừng bán";
    private const string PendingExistsMessage = "Bạn đang có đơn nạp chờ duyệt. Hãy chờ admin xử lý hoặc hủy đơn đó.";
    private const string MyOrderNotFoundMessage = "Không tìm thấy đơn nạp của bạn";
    private const string CannotCancelMessage = "Đơn này đã được xử lý, không hủy được";
    private const string OrderNotFoundMessage = "Không tìm thấy đơn nạp";
    private const string AlreadyProcessedMessage = "Đơn đã được xử lý trước đó";

    // ---------- Người chơi ----------

    /// <summary>GET /api/topup-packages: gói đang bán, giá tăng dần. TotalXu tính khi trả về.</summary>
    public async Task<IReadOnlyList<TopupPackageResponse>> GetActivePackagesAsync()
    {
        var packages = await db.TopupPackages
            .AsNoTracking()
            .Where(package => package.IsActive)
            .OrderBy(package => package.Price)
            .ThenBy(package => package.Id)
            .ToListAsync();

        return packages
            .Select(package => new TopupPackageResponse(
                package.Id,
                package.Name,
                package.Price,
                package.Xu,
                package.BonusXu,
                package.Xu + package.BonusXu))
            .ToList();
    }

    /// <summary>GET /api/topups: đơn của mình, mới nhất trước.</summary>
    public async Task<IReadOnlyList<TopupOrderResponse>> GetMyOrdersAsync(int accountId)
    {
        var orders = await db.TopupOrders
            .AsNoTracking()
            .Include(order => order.Package)
            .Where(order => order.AccountId == accountId)
            .OrderByDescending(order => order.CreatedAt)
            .ThenByDescending(order => order.Id)
            .ToListAsync();

        return orders.Select(ToResponse).ToList();
    }

    /// <summary>POST /api/topups: làm đúng thứ tự Mục 10.2.</summary>
    public async Task<ServiceResult<TopupOrderResponse>> CreateOrderAsync(int accountId, int packageId)
    {
        // 1. Gói phải tồn tại và còn bán.
        var package = await db.TopupPackages.SingleOrDefaultAsync(item => item.Id == packageId);
        if (package is null || !package.IsActive)
            return ServiceResult<TopupOrderResponse>.Fail(ServiceStatus.BadRequest, PackageUnavailableMessage);

        // 2. Tối đa 1 đơn Pending mỗi tài khoản (nội dung chuyển khoản chỉ là mã tài khoản).
        if (await db.TopupOrders.AnyAsync(order => order.AccountId == accountId && order.Status == TopupStatus.Pending))
            return ServiceResult<TopupOrderResponse>.Fail(ServiceStatus.Conflict, PendingExistsMessage);

        // 3. Mã tài khoản (Id lấy từ token).
        var accountCode = await db.Accounts
            .Where(account => account.Id == accountId)
            .Select(account => account.AccountCode)
            .SingleOrDefaultAsync();
        if (accountCode is null)
            return ServiceResult<TopupOrderResponse>.Fail(ServiceStatus.NotFound, "Không tìm thấy tài khoản");

        // 4. Chép giá và Xu từ gói lúc đặt.
        var newOrder = new TopupOrder
        {
            AccountId = accountId,
            PackageId = package.Id,
            Package = package,
            Amount = package.Price,
            XuReceived = package.Xu + package.BonusXu,
            TransferContent = accountCode,
            Status = TopupStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        db.TopupOrders.Add(newOrder);
        await db.SaveChangesAsync();

        // 5. 201 + đơn.
        return ServiceResult<TopupOrderResponse>.Ok(ToResponse(newOrder));
    }

    /// <summary>
    /// PUT /api/topups/{id}/cancel. Cập nhật có điều kiện Status = Pending để không đè lên một đơn
    /// admin vừa duyệt cùng lúc (nếu đọc rồi SaveChanges thì có thể đổi đơn Approved thành Cancelled).
    /// </summary>
    public async Task<ServiceResult<TopupOrderResponse>> CancelOrderAsync(int accountId, int orderId)
    {
        var now = DateTime.UtcNow;
        var changedRows = await db.TopupOrders
            .Where(order => order.Id == orderId && order.AccountId == accountId && order.Status == TopupStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(order => order.Status, TopupStatus.Cancelled)
                .SetProperty(order => order.ProcessedAt, (DateTime?)now));

        var current = await db.TopupOrders
            .AsNoTracking()
            .Include(order => order.Package)
            .SingleOrDefaultAsync(order => order.Id == orderId && order.AccountId == accountId);
        if (current is null)
            return ServiceResult<TopupOrderResponse>.Fail(ServiceStatus.NotFound, MyOrderNotFoundMessage);
        if (changedRows == 0)
            return ServiceResult<TopupOrderResponse>.Fail(ServiceStatus.Conflict, CannotCancelMessage);

        return ServiceResult<TopupOrderResponse>.Ok(ToResponse(current));
    }

    // ---------- Admin ----------

    /// <summary>GET /api/admin/topups?status=: lọc Pending thì cũ nhất trước, còn lại mới nhất trước.</summary>
    public async Task<IReadOnlyList<AdminTopupOrderResponse>> GetOrdersForAdminAsync(TopupStatus? status)
    {
        var query = db.TopupOrders
            .AsNoTracking()
            .Include(order => order.Package)
            .Include(order => order.Account)
            .AsQueryable();

        if (status.HasValue)
        {
            var wanted = status.Value;
            query = query.Where(order => order.Status == wanted);
        }

        query = status == TopupStatus.Pending
            ? query.OrderBy(order => order.CreatedAt).ThenBy(order => order.Id)
            : query.OrderByDescending(order => order.CreatedAt).ThenByDescending(order => order.Id);

        var orders = await query.ToListAsync();
        return orders.Select(ToAdminResponse).ToList();
    }

    /// <summary>
    /// PUT /api/admin/topups/{id}/approve – đổi trạng thái và cộng Xu cùng thành công hoặc cùng không xảy ra.
    /// Câu UPDATE có điều kiện Status = Pending chỉ cho đúng 1 request đổi được dòng đó, nên bấm 2 lần
    /// hoặc 2 admin cùng bấm cũng chỉ cộng Xu 1 lần (request còn lại nhận 0 dòng → 409).
    /// </summary>
    public async Task<ServiceResult<AdminTopupOrderResponse>> ApproveAsync(int adminId, int orderId)
    {
        // 1. Mở transaction.
        await using var transaction = await db.Database.BeginTransactionAsync();

        // 2. Đọc đơn (không theo dõi thay đổi).
        var order = await db.TopupOrders.AsNoTracking().SingleOrDefaultAsync(item => item.Id == orderId);
        if (order is null)
            return ServiceResult<AdminTopupOrderResponse>.Fail(ServiceStatus.NotFound, OrderNotFoundMessage);

        // 3. Cập nhật có điều kiện: chỉ dòng còn Pending mới đổi sang Approved.
        var now = DateTime.UtcNow;
        var changedRows = await db.TopupOrders
            .Where(item => item.Id == orderId && item.Status == TopupStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.Status, TopupStatus.Approved)
                .SetProperty(item => item.ProcessedAt, (DateTime?)now)
                .SetProperty(item => item.ProcessedById, (int?)adminId));

        // 4. 0 dòng = đơn đã được xử lý trước đó. Không commit nên không có gì thay đổi.
        if (changedRows == 0)
            return ServiceResult<AdminTopupOrderResponse>.Fail(ServiceStatus.Conflict, AlreadyProcessedMessage);

        // 5. Cộng Xu ngay trong câu UPDATE của MySQL (Balance = Balance + XuReceived), không đọc ra rồi cộng trong C#.
        var accountId = order.AccountId;
        var xuReceived = order.XuReceived;
        await db.Accounts
            .Where(account => account.Id == accountId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(account => account.Balance, account => account.Balance + xuReceived));

        // 6. Commit, đọc lại đơn và trả 200.
        await transaction.CommitAsync();
        return ServiceResult<AdminTopupOrderResponse>.Ok(await LoadAdminOrderAsync(orderId));
    }

    /// <summary>PUT /api/admin/topups/{id}/reject – một câu UPDATE có điều kiện, không cộng Xu.</summary>
    public async Task<ServiceResult<AdminTopupOrderResponse>> RejectAsync(int adminId, int orderId, string note)
    {
        var now = DateTime.UtcNow;
        var changedRows = await db.TopupOrders
            .Where(item => item.Id == orderId && item.Status == TopupStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.Status, TopupStatus.Rejected)
                .SetProperty(item => item.Note, note)
                .SetProperty(item => item.ProcessedAt, (DateTime?)now)
                .SetProperty(item => item.ProcessedById, (int?)adminId));

        if (changedRows == 0)
        {
            var exists = await db.TopupOrders.AnyAsync(item => item.Id == orderId);
            return exists
                ? ServiceResult<AdminTopupOrderResponse>.Fail(ServiceStatus.Conflict, AlreadyProcessedMessage)
                : ServiceResult<AdminTopupOrderResponse>.Fail(ServiceStatus.NotFound, OrderNotFoundMessage);
        }

        return ServiceResult<AdminTopupOrderResponse>.Ok(await LoadAdminOrderAsync(orderId));
    }

    // ---------- Chuyển sang DTO ----------

    private async Task<AdminTopupOrderResponse> LoadAdminOrderAsync(int orderId)
    {
        var order = await db.TopupOrders
            .AsNoTracking()
            .Include(item => item.Package)
            .Include(item => item.Account)
            .SingleAsync(item => item.Id == orderId);
        return ToAdminResponse(order);
    }

    private static TopupOrderResponse ToResponse(TopupOrder order) =>
        new(
            order.Id,
            order.PackageId,
            order.Package?.Name ?? string.Empty,
            order.Amount,
            order.XuReceived,
            order.TransferContent,
            order.Status,
            order.Note,
            Utc.Mark(order.CreatedAt),
            Utc.Mark(order.ProcessedAt));

    private static AdminTopupOrderResponse ToAdminResponse(TopupOrder order) =>
        new(
            order.Id,
            order.AccountId,
            order.Account?.Username ?? string.Empty,
            order.Account?.AccountCode ?? string.Empty,
            order.PackageId,
            order.Package?.Name ?? string.Empty,
            order.Amount,
            order.XuReceived,
            order.TransferContent,
            order.Status,
            order.Note,
            Utc.Mark(order.CreatedAt),
            Utc.Mark(order.ProcessedAt));
}
