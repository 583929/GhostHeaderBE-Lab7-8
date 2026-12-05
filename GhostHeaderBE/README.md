# Ghost Header – Backend (Game API)

ASP.NET Core Web API của game **Ghost Header** (ASM 1 → Lab 5 → **Lab 7**, môn GAM106). Một API dùng chung cho **web Next.js** (Lab 8) và **game Unity** (ASM 2):

- Đăng ký / đăng nhập bằng **JWT**, token mang **vai trò** `Admin` hoặc `Player`.
- Nhân vật có **lớp** (Warrior / Mage / Archer, lưu trong bảng), chỉ số tính theo cấp, **thăng cấp** tới 100.
- **Nạp tiền demo**: người chơi tạo đơn theo gói, admin duyệt thì Xu mới được cộng.
- Trang quản trị: duyệt / từ chối đơn, xem tài khoản, xem và xóa nhân vật.

> Bản demo phục vụ học tập – **không có ngân hàng thật, không thu tiền thật**. Không có API nào cho admin sửa thẳng số dư hay đổi vai trò.

Project chạy độc lập ở cổng **5254** (thử bằng Swagger). Web (cổng 3000) chỉ nối với API qua HTTP ở mục `Cors:AllowedOrigins`.

## Công nghệ

- .NET 10 / ASP.NET Core Web API, JWT Bearer
- Entity Framework Core 9, Pomelo MySQL provider, MySQL 8
- Swagger UI (có nút **Authorize** để dán token)

## Cấu trúc thư mục

```text
Controllers/  Nhận request, lấy Id tài khoản từ token, đổi kết quả nghiệp vụ thành mã HTTP
Data/         AppDbContext (6 bảng + dữ liệu mẫu HasData) và EF design-time factory
DTOs/         Request / response và validation (thông báo lỗi tiếng Việt)
Migrations/   InitialCreate, AddCharacters (ASM 1) + Lab7 (bạn tạo bằng lệnh ở mục Cài đặt)
Models/       Role, Account, CharacterClass, Character, TopupPackage, TopupOrder, TopupStatus, AppRoles
Services/     Auth, Account, Class, Character, Topup, Admin (+ ServiceResult, Utc)
tools/        smoke-api.mjs – kiểm thử tự động TC-A01 … TC-A22 (cần Node.js 18+)
```

## Cơ sở dữ liệu (6 bảng)

| Bảng | Nội dung | Dữ liệu mẫu |
|---|---|---|
| `Roles` | Id, Name (unique) | 1 `Admin`, 2 `Player` |
| `Accounts` | + `AccountCode` (GA + 6 ký tự, unique), `Balance` (Xu, mặc định 0), `RoleId` (mặc định 2) | admin tạo lúc khởi động từ `SeedAdmin` |
| `CharacterClasses` | Base HP/Công/Thủ và lượng tăng mỗi cấp | Warrior 150/12/10 (+20/+3/+3), Mage 90/18/4 (+10/+5/+1), Archer 110/15/6 (+14/+4/+2) |
| `Characters` | `ClassId` (FK, Restrict), `Level`, `Hp`, `Attack`, `Defense` | – |
| `TopupPackages` | Name, Price (VNĐ), Xu, BonusXu, IsActive | Đồng 20.000 ₫ / 200 Xu · Bạc 50.000 ₫ / 500 + 25 · Vàng 100.000 ₫ / 1000 + 100 · Kim Cương 200.000 ₫ / 2000 + 300 |
| `TopupOrders` | AccountId, PackageId, Amount, XuReceived, TransferContent, Status (lưu dạng chữ), Note, CreatedAt, ProcessedAt, ProcessedById | – |

Chỉ số nhân vật: `chỉ số = gốc + (cấp − 1) × tăng mỗi cấp`. Ví dụ Mage cấp 2: HP 100, Công 23, Thủ 5.

`TopupOrders` có **2 khóa ngoại tới `Accounts`** (người nạp – Cascade; admin xử lý – Restrict) nên được cấu hình rõ trong `AppDbContext`.

## Cài đặt và chạy

Cần **.NET 10 SDK**, **MySQL Server 8** (nhớ mật khẩu root) và công cụ `dotnet-ef` (đã khai báo trong `dotnet-tools.json`).

### 1. Tạo lại database bằng migration (làm một lần)

Mở PowerShell trong thư mục project:

```powershell
Get-ChildItem -Recurse | Unblock-File          # nếu tải code dạng zip
$env:ConnectionStrings__Default = "Server=127.0.0.1;Port=3306;Database=game_asm1;User=root;Password=MAT_KHAU_MYSQL;"
dotnet tool restore
dotnet ef database drop                         # gõ y – database cũ của ASM 1 / Lab 5 còn nhân vật không có lớp
dotnet ef migrations add Lab7
dotnet ef database update
```

- Giữ nguyên 2 migration cũ của ASM 1; `Lab7` tạo 4 bảng mới, thêm cột vào `Accounts` / `Characters` và chèn dữ liệu mẫu.
- **Kiểm tra trong MySQL Workbench:** đủ 6 bảng (+ `__EFMigrationsHistory`); `Roles` 2 dòng, `CharacterClasses` 3 dòng, `TopupPackages` 4 dòng.
- Biến `$env:...` chỉ có hiệu lực trong cửa sổ PowerShell đang mở.

### 2. Chạy API

```powershell
.\run-local.ps1
```

Script hỏi **mật khẩu MySQL** và **khóa ký JWT** (gõ một chuỗi bất kỳ dài ít nhất 32 ký tự, ví dụ `ghost-header-khoa-bi-mat-cho-lab7-2026`; lần sau gõ lại đúng chuỗi đó để token cũ còn dùng được). Cả hai đều chỉ nằm trong environment của tiến trình, không ghi vào file hay Git.

- API: `http://localhost:5254` · Swagger: `http://localhost:5254/swagger`
- Lúc khởi động, API tự áp migration còn thiếu và tạo tài khoản **admin / Admin@123** (mục `SeedAdmin` trong `appsettings.json`) nếu chưa có Admin nào. Đây là mật khẩu demo, không phải mật khẩu thật của bạn.

### Thử trên Swagger

1. `POST /api/auth/login` → chép giá trị `token`.
2. Bấm **Authorize**, dán token (không cần gõ chữ `Bearer`) → Authorize.
3. Gọi các API còn lại. Đăng nhập tài khoản khác thì bấm Authorize → Logout rồi dán token mới.

## API (20 endpoint)

| # | Method | Endpoint | Quyền | Kết quả đúng |
|---|---|---|---|---|
| 1 | POST | `/api/auth/register` | Công khai | 201 `{ id, username, accountCode }` · trùng tên 409 |
| 2 | POST | `/api/auth/login` | Công khai | 200 `{ token, username, role }` · sai 401 |
| 3 | GET | `/api/classes` | Công khai | 200 – 3 lớp kèm chỉ số |
| 4 | GET | `/api/topup-packages` | Công khai | 200 – gói đang bán, giá tăng dần, có `totalXu` |
| 5 | GET | `/api/accounts/me` | Đăng nhập | 200 `{ id, username, role, accountCode, balance, createdAt }` |
| 6 | PUT | `/api/accounts/me/password` | Đăng nhập | 204 · sai mật khẩu cũ 400 |
| 7 | GET | `/api/characters` | Đăng nhập | 200 – nhân vật của mình |
| 8 | POST | `/api/characters` | Đăng nhập | 201 `{ name, classId }` → cấp 1, chỉ số theo lớp · lớp sai 400 |
| 9 | PUT | `/api/characters/{id}` | Đăng nhập | 200 – **chỉ đổi tên** |
| 10 | DELETE | `/api/characters/{id}` | Đăng nhập | 204 · không phải của mình 404 |
| 11 | POST | `/api/characters/{id}/level-up` | Đăng nhập | 200 cấp + 1 · cấp 100 → 409 |
| 12 | GET | `/api/topups` | Đăng nhập | 200 – đơn của mình, mới nhất trước |
| 13 | POST | `/api/topups` | Đăng nhập | 201 `{ packageId }` → đơn Pending · đang có đơn chờ 409 · gói sai 400 |
| 14 | PUT | `/api/topups/{id}/cancel` | Đăng nhập | 200 Cancelled · đã xử lý 409 · không phải của mình 404 |
| 15 | GET | `/api/admin/topups?status=` | **Admin** | 200 – lọc theo trạng thái (Pending: cũ nhất trước) |
| 16 | PUT | `/api/admin/topups/{id}/approve` | **Admin** | 200 Approved + cộng Xu · đã xử lý 409 |
| 17 | PUT | `/api/admin/topups/{id}/reject` | **Admin** | 200 Rejected `{ note }` (3–255 ký tự) · đã xử lý 409 |
| 18 | GET | `/api/admin/accounts` | **Admin** | 200 – tài khoản kèm số dư, số nhân vật |
| 19 | GET | `/api/admin/characters` | **Admin** | 200 – mọi nhân vật kèm `ownerUsername` |
| 20 | DELETE | `/api/admin/characters/{id}` | **Admin** | 204 · không có 404 |

- Id tài khoản **luôn** lấy từ token (claim `NameIdentifier`), không nhận từ query hay body.
- `AdminController` gắn `[Authorize(Roles = "Admin")]` ở **mức lớp**: không token → **401**, token Player → **403**.
- Đăng ký luôn tạo Player; trường `role` gửi kèm bị bỏ qua (DTO không có trường này).
- Trạng thái đơn ra JSON dạng chữ (`"Pending"`, `"Approved"`, `"Rejected"`, `"Cancelled"`); giờ có chữ `Z` (UTC).
- Lỗi nghiệp vụ có dạng `{ "message": "..." }`; lỗi validation có `errors` theo từng trường.

### Vì sao duyệt đơn không cộng Xu 2 lần

`TopupService.ApproveAsync` chạy trong **transaction** và đổi trạng thái bằng một câu `UPDATE … WHERE Id = @id AND Status = 'Pending'`. MySQL chỉ để đúng một request đổi được dòng đó; request thứ hai (bấm 2 lần, hoặc 2 admin cùng bấm) nhận 0 dòng → 409 và không cộng gì. Xu được cộng ngay trong câu `UPDATE Accounts SET Balance = Balance + @xu`, không đọc ra rồi cộng trong C#. Hủy đơn và từ chối đơn cũng dùng cập nhật có điều kiện như vậy.

## CORS cho web

```json
"Cors": { "AllowedOrigins": [ "http://localhost:3000" ] }
```

Chỉ cho đúng origin của web (không dùng `*`, ghi `*` sẽ bị chặn lúc khởi động). `UseCors` đứng trước `UseAuthentication`. Unity và Swagger không chạy trong trang web nên không bị CORS.

## Kiểm thử tự động

BE đang chạy, máy có Node.js 18+:

```powershell
node tools/smoke-api.mjs
# hoặc chỉ rõ địa chỉ và tài khoản admin:
node tools/smoke-api.mjs http://localhost:5254 admin Admin@123
```

Script tự đăng ký 2 tài khoản mới rồi chạy TC-A01 … TC-A22 cùng vài ca thêm (2 lệnh duyệt cùng lúc, status sai, note quá ngắn…). TC-A22 được làm bằng cách gọi level-up tới cấp 100 thay cho sửa tay trong Workbench.

`GameApi.http` có sẵn request mẫu cho cả 20 API (Visual Studio / VS Code REST Client).

## Lỗi thường gặp

| Hiện tượng | Cách xử lý |
|---|---|
| `Access denied` / `using password: NO` | Chạy bằng `.\run-local.ps1`; khi chạy lệnh `dotnet ef` thì đặt `$env:ConnectionStrings__Default` trước |
| Update database báo lỗi khóa ngoại | Database cũ còn nhân vật không có lớp: `dotnet ef database drop` rồi `dotnet ef database update` |
| `Unable to determine the relationship …` | `TopupOrders` có 2 quan hệ tới `Accounts` – đã cấu hình trong `AppDbContext`, đừng xóa đoạn đó |
| Lần nào add migration cũng thấy lệnh cập nhật dữ liệu mẫu | Chỉ dùng hằng số trong `HasData` (không `DateTime.Now`, không `Guid.NewGuid()`) |
| Gọi API admin bị 403 dù đã đăng nhập | Token đang là của Player; đăng nhập `admin` lấy token mới |
| Token cũ bị 401 sau khi chạy lại BE | Đã gõ khóa JWT khác lần trước; đăng nhập lại |
| Không có tài khoản admin | Xem log lúc khởi động; tên `admin` có thể đã bị một Player dùng – đổi `SeedAdmin:Username` |
| `MSB3027` file bị khóa khi build | Một bản API cũ đang chạy: `Stop-Process -Name GameApi` |
| Web báo bị CORS chặn | Mở web bằng `http://localhost:3000`, kiểm tra `Cors:AllowedOrigins`, chạy lại BE |
