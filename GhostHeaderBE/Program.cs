using System.Text;
using System.Text.Json.Serialization;
using GameApi.Data;
using GameApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

// Tên chính sách CORS cho web Next.js (Lab 5 – Bước 3).
const string FrontendCorsPolicy = "fe";

var builder = WebApplication.CreateBuilder(args);

// Enum (TopupStatus) ra JSON dạng chữ: "Pending", "Approved", … thay vì 0, 1, …
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Game API – Ghost Header", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = []
    });
});

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured. Run .\\run-local.ps1 or set ConnectionStrings__Default in the API process environment.");
if (string.IsNullOrEmpty(new MySqlConnector.MySqlConnectionStringBuilder(connectionString).Password))
    throw new InvalidOperationException("MySQL password is missing. Run .\\run-local.ps1 or set ConnectionStrings__Default in the API process environment.");
var serverVersion = new MySqlServerVersion(new Version(8, 0, 0));
builder.Services.AddDbContext<AppDbContext>(options => options.UseMySql(connectionString, serverVersion));

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<ClassService>();
builder.Services.AddScoped<CharacterService>();
builder.Services.AddScoped<TopupService>();
builder.Services.AddScoped<AdminService>();

var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Set Jwt__Key using user-secrets or an environment variable.");
if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("Jwt:Key must be at least 32 bytes.");

// Không cần thêm gì cho vai trò: ASP.NET Core tự đọc claim Role trong token khi gặp [Authorize(Roles = "Admin")].
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});
builder.Services.AddAuthorization();

// CORS: chỉ cho đúng origin của web (mặc định http://localhost:3000), đọc từ appsettings.json
// mục "Cors:AllowedOrigins". Unity và Swagger không phải trang web nên không bị CORS.
var allowedOrigins = (builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:3000"])
    .Select(origin => origin.Trim().TrimEnd('/'))
    .Where(origin => origin.Length > 0)
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();
if (allowedOrigins.Length == 0 || allowedOrigins.Contains("*"))
    throw new InvalidOperationException("Cors:AllowedOrigins phải ghi đúng origin của web (ví dụ http://localhost:3000), không dùng \"*\".");

builder.Services.AddCors(options =>
    options.AddPolicy(FrontendCorsPolicy, policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()));

var app = builder.Build();

// Áp migration (tạo database nếu chưa có), rồi ngay trong cùng scope tạo tài khoản admin
// theo mục SeedAdmin nếu chưa có Admin nào (Lab 7 – Mục 7.3).
await using (var scope = app.Services.CreateAsyncScope())
{
    var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await database.Database.MigrateAsync();

    var authService = scope.ServiceProvider.GetRequiredService<AuthService>();
    await authService.EnsureAdminAsync();
}

app.UseSwagger();
app.UseSwaggerUI();
// UseCors trước UseAuthentication / UseAuthorization để preflight OPTIONS được trả lời trước khi kiểm token.
app.UseCors(FrontendCorsPolicy);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
