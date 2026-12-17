using System.Data;
using System.Data.Common;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Nu sa gasit ConnectionString");

builder.Services.AddDbContext<saxafon.Data.AppDbContext>(options => options.UseMySQL(connectionString));
builder.Services.AddControllersWithViews();

builder.Services.AddSingleton<Microsoft.AspNetCore.Identity.IPasswordHasher<saxafon.Models.User>, Microsoft.AspNetCore.Identity.PasswordHasher<saxafon.Models.User>>();
builder.Services.AddScoped<saxafon.Services.IJwtTokenService, saxafon.Services.JwtTokenService>();
builder.Services.AddScoped<saxafon.Services.IUserService, saxafon.Services.UserService>();
builder.Services.AddScoped<saxafon.Services.IResourcesService, saxafon.Services.ResourcesService>();
builder.Services.AddScoped<saxafon.Services.IReservationService, saxafon.Services.ReservationService>();
builder.Services.AddHostedService<saxafon.Services.StaleReservationCleanupService>();

var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is missing in configuration.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "UniLabApi";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "UniLabClient";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();

var clientAdress = builder.Configuration["ClientAdressURL"] ?? throw new InvalidOperationException("ClientBaseUrl is missing in appsettings.json");

var AllowCors = "AllowBlazorClient";
builder.Services.AddCors(options =>
{
    options.AddPolicy(AllowCors, policy =>
    {
        policy.WithOrigins(clientAdress) 
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<saxafon.Data.AppDbContext>();
        await db.Database.MigrateAsync();
        await EnsureMySqlSchemaAsync(db);
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Database migration on startup did not complete.");
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
app.UseCors(AllowCors);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

static async Task EnsureMySqlSchemaAsync(saxafon.Data.AppDbContext db)
{
    var conn = db.Database.GetDbConnection();
    if (conn.State != ConnectionState.Open)
    {
        await conn.OpenAsync();
    }

    var userCols = await GetTableColumnsAsync(conn, "Users");
    if (!userCols.Contains("email_notifications_enabled"))
    {
        await ExecSqlAsync(conn, "ALTER TABLE `Users` ADD COLUMN `email_notifications_enabled` tinyint(1) NOT NULL DEFAULT 1;");
    }
    if (!userCols.Contains("reservation_reminders_enabled"))
    {
        await ExecSqlAsync(conn, "ALTER TABLE `Users` ADD COLUMN `reservation_reminders_enabled` tinyint(1) NOT NULL DEFAULT 1;");
    }
    if (!userCols.Contains("theme"))
    {
        await ExecSqlAsync(conn, "ALTER TABLE `Users` ADD COLUMN `theme` varchar(25) NOT NULL DEFAULT 'SYSTEM';");
    }
    if (!userCols.Contains("booking_banned_until"))
    {
        await ExecSqlAsync(conn, "ALTER TABLE `Users` ADD COLUMN `booking_banned_until` datetime(6) NULL;");
    }
    if (!userCols.Contains("booking_ban_reason"))
    {
        await ExecSqlAsync(conn, "ALTER TABLE `Users` ADD COLUMN `booking_ban_reason` varchar(300) NULL;");
    }

    var resourceCols = await GetTableColumnsAsync(conn, "Resources");
    if (!resourceCols.Contains("assigned_professor_id"))
    {
        await ExecSqlAsync(conn, "ALTER TABLE `Resources` ADD COLUMN `assigned_professor_id` int NULL;");
        await ExecSqlAsync(conn, "CREATE INDEX `IX_Resources_assigned_professor_id` ON `Resources` (`assigned_professor_id`);");
        await ExecSqlAsync(conn, "ALTER TABLE `Resources` ADD CONSTRAINT `FK_Resources_Users_assigned_professor_id` FOREIGN KEY (`assigned_professor_id`) REFERENCES `Users` (`Id`) ON DELETE SET NULL;");
    }

    await ExecSqlAsync(conn, """
        CREATE TABLE IF NOT EXISTS `ResourceBlocks` (
            `Id` int NOT NULL AUTO_INCREMENT,
            `ResourceId` int NOT NULL,
            `CreatedByUserId` int NOT NULL,
            `start_time` datetime(6) NOT NULL,
            `end_time` datetime(6) NOT NULL,
            `reason` varchar(300) NULL,
            `created_at` datetime(6) NOT NULL,
            PRIMARY KEY (`Id`),
            KEY `IX_ResourceBlocks_CreatedByUserId` (`CreatedByUserId`),
            KEY `IX_ResourceBlocks_ResourceId_start_time_end_time` (`ResourceId`, `start_time`, `end_time`),
            CONSTRAINT `FK_ResourceBlocks_Resources_ResourceId` FOREIGN KEY (`ResourceId`) REFERENCES `Resources` (`Id`) ON DELETE CASCADE,
            CONSTRAINT `FK_ResourceBlocks_Users_CreatedByUserId` FOREIGN KEY (`CreatedByUserId`) REFERENCES `Users` (`Id`) ON DELETE CASCADE
        ) CHARACTER SET utf8mb4;
        """);
}

static async Task<HashSet<string>> GetTableColumnsAsync(DbConnection conn, string tableName)
{
    var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    await using var cmd = conn.CreateCommand();
    cmd.CommandText = "SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @t;";
    var p = cmd.CreateParameter();
    p.ParameterName = "@t";
    p.Value = tableName;
    cmd.Parameters.Add(p);

    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        cols.Add(reader.GetString(0));
    }
    return cols;
}

static async Task ExecSqlAsync(DbConnection conn, string sql)
{
    await using var cmd = conn.CreateCommand();
    cmd.CommandText = sql;
    await cmd.ExecuteNonQueryAsync();
}
