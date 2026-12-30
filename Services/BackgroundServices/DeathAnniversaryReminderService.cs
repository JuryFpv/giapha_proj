using System.Net;
using System.Text;
using GiaPhaWeb.DTOs;
using GiaPhaWeb.Helpers;
using GiaPhaWeb.Options;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace GiaPhaWeb.Services.BackgroundServices;

/// <summary>
/// BackgroundService (IHostedService) chạy mỗi ngày lúc 7:00 sáng (cấu hình Notifications:Reminder).
/// Mỗi lần chạy sẽ quét các ngày giỗ còn đúng 3 ngày hoặc 7 ngày nữa là tới,
/// sau đó gọi <see cref="INotificationService"/> để gửi thông báo cho Admin và thành viên (Member)
/// qua Email và/hoặc Telegram Bot.
/// </summary>
public class DeathAnniversaryReminderService : BackgroundService
{
    private static readonly string[] RecipientRoles = { "Admin", "Member" };

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly NotificationOptions _options;
    private readonly ILogger<DeathAnniversaryReminderService> _logger;

    public DeathAnniversaryReminderService(
        IServiceScopeFactory scopeFactory,
        IOptions<NotificationOptions> options,
        ILogger<DeathAnniversaryReminderService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Tính thời điểm chạy kế tiếp: hôm nay lúc giờ hẹn nếu chưa tới, ngược lại là ngày mai.
    /// </summary>
    public static DateTime GetNextRunTime(DateTime now, int runAtHour, int runAtMinute)
    {
        int hour = Math.Clamp(runAtHour, 0, 23);
        int minute = Math.Clamp(runAtMinute, 0, 59);
        DateTime todayRun = now.Date.AddHours(hour).AddMinutes(minute);
        return now < todayRun ? todayRun : todayRun.AddDays(1);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var reminder = _options.Reminder;
        if (!reminder.Enabled)
        {
            _logger.LogInformation("Dịch vụ nhắc lịch giỗ đang tắt (Notifications:Reminder:Enabled = false).");
            return;
        }

        int hour = Math.Clamp(reminder.RunAtHour, 0, 23);
        int minute = Math.Clamp(reminder.RunAtMinute, 0, 59);
        _logger.LogInformation(
            "Dịch vụ nhắc lịch giỗ khởi động: chạy hằng ngày lúc {Hour:00}:{Minute:00}, nhắc trước {Days} ngày.",
            hour, minute, string.Join(", ", reminder.DaysBefore));

        if (reminder.RunOnStartup)
        {
            _logger.LogInformation("Notifications:Reminder:RunOnStartup = true: quét nhắc lịch giỗ ngay khi khởi động.");
            await SafeRunAsync(DateTime.Today, stoppingToken);
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            DateTime now = DateTime.Now;
            DateTime nextRun = GetNextRunTime(now, hour, minute);
            _logger.LogInformation("Lần quét nhắc lịch giỗ tiếp theo: {NextRun:yyyy-MM-dd HH:mm}", nextRun);

            try
            {
                await Task.Delay(nextRun - now, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            await SafeRunAsync(DateTime.Today, stoppingToken);
        }
    }

    private async Task SafeRunAsync(DateTime today, CancellationToken cancellationToken)
    {
        try
        {
            await RunScanAsync(today, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Ứng dụng đang dừng
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi quét nhắc lịch giỗ ngày {Today:dd/MM/yyyy}.", today);
        }
    }

    /// <summary>
    /// Quét các ngày giỗ còn đúng 3 hoặc 7 ngày nữa (theo cấu hình) tính từ <paramref name="today"/>
    /// và gửi thông báo tới Admin, thành viên. Trả về số nhóm mốc nhắc đã xử lý.
    /// </summary>
    public async Task<int> RunScanAsync(DateTime today, CancellationToken cancellationToken = default)
    {
        DateTime reference = today.Date;
        var daysBefore = _options.Reminder.DaysBefore
            .Where(day => day > 0)
            .Distinct()
            .OrderBy(day => day)
            .ToList();

        if (daysBefore.Count == 0)
        {
            _logger.LogWarning("Notifications:Reminder:DaysBefore rỗng - bỏ qua quét nhắc lịch giỗ.");
            return 0;
        }

        using var scope = _scopeFactory.CreateScope();
        var anniversaryService = scope.ServiceProvider.GetRequiredService<IDeathAnniversaryService>();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

        var due = await anniversaryService.GetRemindersDueAsync(reference, daysBefore, cancellationToken);
        if (due.Count == 0)
        {
            _logger.LogInformation(
                "Ngày {Today:dd/MM/yyyy}: không có ngày giỗ nào cách đúng {Days} ngày.",
                reference, string.Join(" hoặc ", daysBefore));
            return 0;
        }

        var emailRecipients = await GetEmailRecipientsAsync(scope.ServiceProvider);
        if (emailRecipients.Count == 0)
        {
            _logger.LogWarning("Không tìm thấy tài khoản Admin/Member nào có email để gửi nhắc lịch giỗ.");
        }

        var telegramChatIds = _options.Telegram.ChatIds
            .Where(chatId => !string.IsNullOrWhiteSpace(chatId))
            .Select(chatId => chatId.Trim())
            .Distinct()
            .ToList();

        int processedGroups = 0;

        foreach (var group in due.GroupBy(item => item.DaysRemaining).OrderBy(g => g.Key))
        {
            int daysRemaining = group.Key;
            var items = group
                .OrderBy(item => item.SolarDate)
                .ThenBy(item => item.Generation)
                .ThenBy(item => item.FullName, StringComparer.CurrentCulture)
                .ToList();

            string subject = BuildSubject(daysRemaining, items.Count);

            if (emailRecipients.Count > 0)
            {
                try
                {
                    await notificationService.SendEmailAsync(
                        emailRecipients,
                        subject,
                        BuildHtmlEmail(items, reference, daysRemaining),
                        BuildPlainText(items, reference, daysRemaining),
                        cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Gửi email nhắc lịch giỗ còn {Days} ngày thất bại.", daysRemaining);
                }
            }

            if (telegramChatIds.Count > 0)
            {
                try
                {
                    await notificationService.SendTelegramAsync(
                        telegramChatIds,
                        BuildTelegramText(items, reference, daysRemaining),
                        cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Gửi Telegram nhắc lịch giỗ còn {Days} ngày thất bại.", daysRemaining);
                }
            }
            else
            {
                _logger.LogInformation(
                    "Chưa cấu hình Notifications:Telegram:ChatIds - bỏ qua kênh Telegram cho nhóm còn {Days} ngày.",
                    daysRemaining);
            }

            processedGroups++;
            _logger.LogInformation(
                "Đã xử lý nhắc lịch giỗ còn {Days} ngày: {People}",
                daysRemaining,
                string.Join("; ", items.Select(i =>
                    $"{i.FullName} ({i.LunarDateText} Âm lịch -> {i.SolarDate:dd/MM/yyyy})")));
        }

        return processedGroups;
    }

    /// <summary>
    /// Lấy email của tất cả tài khoản thuộc vai trò Admin và Member.
    /// </summary>
    private static async Task<List<string>> GetEmailRecipientsAsync(IServiceProvider services)
    {
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
        var emails = new List<string>();

        foreach (string role in RecipientRoles)
        {
            var users = await userManager.GetUsersInRoleAsync(role);
            emails.AddRange(users
                .Where(user => !string.IsNullOrWhiteSpace(user.Email))
                .Select(user => user.Email!));
        }

        return emails
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string BuildSubject(int daysRemaining, int count)
        => count == 1
            ? $"[Gia phả] Nhắc lịch giỗ còn {daysRemaining} ngày"
            : $"[Gia phả] Nhắc lịch giỗ còn {daysRemaining} ngày ({count} ngày giỗ)";

    private static string BuildTodayLunarText(DateTime today)
    {
        var lunar = LunarCalendarHelper.ConvertSolarToLunar(today);
        string leapSuffix = lunar.IsLeap ? " nhuận" : string.Empty;
        return $"{lunar.Day}/{lunar.Month}{leapSuffix} năm {LunarCalendarHelper.GetCanChi(lunar.Year)}";
    }

    private static string BuildPlainText(IReadOnlyList<DeathAnniversaryOccurrenceDto> items, DateTime today, int daysRemaining)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Kính gửi Quý thành viên dòng họ,");
        sb.AppendLine();
        sb.AppendLine($"Hôm nay là {LunarCalendarHelper.GetVietnameseWeekday(today)}, ngày {today:dd/MM/yyyy} (Âm lịch: {BuildTodayLunarText(today)}).");
        sb.AppendLine($"Còn đúng {daysRemaining} ngày nữa là đến các ngày giỗ sau:");
        sb.AppendLine();

        int index = 1;
        foreach (var item in items)
        {
            sb.AppendLine($"{index++}. {item.FullName} (Đời thứ {item.Generation})");
            sb.AppendLine($"   - Ngày giỗ Âm lịch: {item.LunarDateText} Âm lịch");
            sb.AppendLine($"   - Ngày Dương lịch: {item.WeekdayName}, {item.SolarDate:dd/MM/yyyy}");
            if (!string.IsNullOrWhiteSpace(item.BurialPlace))
                sb.AppendLine($"   - Nơi an nghỉ: {item.BurialPlace}");
            if (!string.IsNullOrWhiteSpace(item.LeapMonthNote))
                sb.AppendLine($"   - Ghi chú: {item.LeapMonthNote}");
            sb.AppendLine();
        }

        sb.AppendLine("Kính mong Quý thành viên sắp xếp thời gian để cùng gia đình hương khói, tưởng nhớ tổ tiên.");
        sb.AppendLine();
        sb.AppendLine("Trân trọng,");
        sb.AppendLine("Hệ thống quản lý Gia phả dòng họ");
        return sb.ToString();
    }

    private static string BuildHtmlEmail(IReadOnlyList<DeathAnniversaryOccurrenceDto> items, DateTime today, int daysRemaining)
    {
        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html><html lang=\"vi\"><head><meta charset=\"utf-8\" /></head>");
        sb.Append("<body style=\"margin:0;padding:20px;background:#f7f1e5;font-family:'Segoe UI',Arial,sans-serif;color:#2f241c;\">");
        sb.Append("<div style=\"max-width:640px;margin:0 auto;background:#fffdf8;border:1px solid #d8c7a8;border-top:5px solid #7a1f1f;border-radius:10px;padding:22px 24px;\">");
        sb.Append("<h2 style=\"margin:0 0 6px;color:#5e1616;font-family:Georgia,'Times New Roman',serif;font-size:22px;\">Nhắc lịch giỗ Âm lịch</h2>");
        sb.Append("<p style=\"margin:0 0 16px;color:#6b5a48;font-size:14px;\">");
        sb.Append(Encode($"Hôm nay: {LunarCalendarHelper.GetVietnameseWeekday(today)}, {today:dd/MM/yyyy} · Âm lịch: {BuildTodayLunarText(today)}"));
        sb.Append("</p>");
        sb.Append("<p style=\"margin:0 0 14px;font-size:15px;line-height:1.55;\">Kính gửi Quý thành viên dòng họ, còn đúng <strong>");
        sb.Append(daysRemaining);
        sb.Append(" ngày</strong> nữa là đến các ngày giỗ sau:</p>");

        foreach (var item in items)
        {
            sb.Append("<div style=\"margin:0 0 12px;padding:12px 14px;border:1px solid #e3d5bb;border-left:4px solid #c9a227;border-radius:8px;background:#fbf6ea;\">");
            sb.Append("<div style=\"font-size:16px;font-weight:700;color:#3a1c10;\">");
            sb.Append(Encode(item.FullName));
            sb.Append(" <span style=\"font-weight:400;color:#6b5a48;font-size:13px;\">(Đời thứ ");
            sb.Append(item.Generation);
            sb.Append(")</span></div>");
            sb.Append("<div style=\"margin-top:4px;font-size:14px;\">Ngày giỗ Âm lịch: <strong>");
            sb.Append(Encode(item.LunarDateText + " Âm lịch"));
            sb.Append("</strong> · Dương lịch: <strong>");
            sb.Append(Encode($"{item.WeekdayName}, {item.SolarDate:dd/MM/yyyy}"));
            sb.Append("</strong></div>");
            if (!string.IsNullOrWhiteSpace(item.BurialPlace))
            {
                sb.Append("<div style=\"margin-top:2px;font-size:13px;color:#6b5a48;\">Nơi an nghỉ: ");
                sb.Append(Encode(item.BurialPlace));
                sb.Append("</div>");
            }
            if (!string.IsNullOrWhiteSpace(item.LeapMonthNote))
            {
                sb.Append("<div style=\"margin-top:2px;font-size:13px;color:#8a5a13;\">");
                sb.Append(Encode(item.LeapMonthNote));
                sb.Append("</div>");
            }
            sb.Append("</div>");
        }

        sb.Append("<p style=\"margin:16px 0 0;font-size:13px;color:#6b5a48;line-height:1.5;\">Kính mong Quý thành viên sắp xếp thời gian để cùng gia đình hương khói, tưởng nhớ tổ tiên.<br />Trân trọng,<br />Hệ thống quản lý Gia phả dòng họ</p>");
        sb.Append("</div></body></html>");
        return sb.ToString();
    }

    private static string BuildTelegramText(IReadOnlyList<DeathAnniversaryOccurrenceDto> items, DateTime today, int daysRemaining)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"NHẮC LỊCH GIỖ - CÒN {daysRemaining} NGÀY");
        sb.AppendLine($"Hôm nay {LunarCalendarHelper.GetVietnameseWeekday(today)}, {today:dd/MM/yyyy} (Âm lịch: {BuildTodayLunarText(today)})");
        sb.AppendLine();

        foreach (var item in items)
        {
            sb.Append($"- {item.FullName} (Đời thứ {item.Generation}): giỗ {item.LunarDateText} Âm lịch, tức {item.WeekdayName}, {item.SolarDate:dd/MM/yyyy}");
            if (!string.IsNullOrWhiteSpace(item.BurialPlace))
                sb.Append($" - Nơi an nghỉ: {item.BurialPlace}");
            if (!string.IsNullOrWhiteSpace(item.LeapMonthNote))
                sb.Append($" - {item.LeapMonthNote}");
            sb.AppendLine();
        }

        sb.AppendLine();
        sb.Append("Hệ thống quản lý Gia phả dòng họ");
        return sb.ToString();
    }

    private static string Encode(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
}
