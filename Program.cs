using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using GiaPhaWeb.Data;
using GiaPhaWeb.Options;
using GiaPhaWeb.Services.BackgroundServices;
using GiaPhaWeb.Services.Implementations;
using GiaPhaWeb.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddRazorPages();
builder.Services.Configure<GoogleMapsOptions>(builder.Configuration.GetSection("GoogleMaps"));
builder.Services.Configure<HomePageOptions>(builder.Configuration.GetSection("HomePage"));
builder.Services.AddSingleton<GoogleMapsSettingsStore>();

// Kho tư liệu & văn hóa dòng họ: cấu hình lưu trữ + giới hạn kích thước tải tệp lên
builder.Services.Configure<MediaStorageOptions>(builder.Configuration.GetSection(MediaStorageOptions.SectionName));
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = MediaStorageOptions.MaxRequestSizeBytes;
    options.ValueLengthLimit = 16 * 1024 * 1024;
    options.MultipartHeadersLengthLimit = 64 * 1024;
});
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = MediaStorageOptions.MaxRequestSizeBytes;
});

// Service nghiệp vụ
builder.Services.AddScoped<IFamilyTreeService, FamilyTreeService>();
builder.Services.AddScoped<IPersonService, PersonService>();
builder.Services.AddScoped<IPersonAvatarService, PersonAvatarService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IDeathAnniversaryService, DeathAnniversaryService>();

// Kho tư liệu: muốn chuyển sang Cloudflare R2 / AWS S3 chỉ cần tạo lớp triển khai mới cho
// IStorageService rồi thay dòng đăng ký bên dưới, không sửa nghiệp vụ MediaService.
builder.Services.AddSingleton<IStorageService, LocalStorageService>();
builder.Services.AddSingleton<IImageProcessor, ImageSharpImageProcessor>();
builder.Services.AddScoped<IMediaService, MediaService>();
builder.Services.AddScoped<IClanHistoryService, ClanHistoryService>();

// Thông báo & nhắc lịch giỗ Âm lịch (BackgroundService chạy hằng ngày lúc 7:00)
builder.Services.Configure<NotificationOptions>(builder.Configuration.GetSection(NotificationOptions.SectionName));
builder.Services.PostConfigure<NotificationOptions>(options =>
{
    // Binder cộng dồn DaysBefore trong appsettings vào giá trị mặc định nên cần lọc trùng;
    // đồng thời chặn giờ/phút ngoài miền hợp lệ.
    var reminder = options.Reminder ??= new ReminderOptions();
    reminder.RunAtHour = Math.Clamp(reminder.RunAtHour, 0, 23);
    reminder.RunAtMinute = Math.Clamp(reminder.RunAtMinute, 0, 59);
    reminder.DaysBefore = (reminder.DaysBefore ?? new List<int>())
        .Where(d => d > 0)
        .Distinct()
        .OrderBy(d => d)
        .ToList();
});
builder.Services.AddHttpClient();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddSingleton<DeathAnniversaryReminderService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<DeathAnniversaryReminderService>());

var app = builder.Build();

// Áp dụng migration và khởi tạo dữ liệu mẫu (Roles, Admin, Phả ký/Tộc ước, gia phả 3 đời)
await DbInitializer.InitializeAsync(app.Services);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// Phục vụ tệp tĩnh trong wwwroot, kể cả tệp tư liệu tải lên lúc chạy (wwwroot/uploads/...).
// MapStaticAssets() chỉ biết các tệp có sẵn lúc build nên không phục vụ được tệp upload.
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
