using System.Net;
using System.Net.Mail;
using System.Text;
using GiaPhaWeb.Options;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace GiaPhaWeb.Services.Implementations;

/// <summary>
/// Mẫu gửi thông báo qua Email (SMTP) và Telegram Bot API.
/// - Email: dùng <see cref="SmtpClient"/> với cấu hình Notifications:Email.
/// - Telegram: gọi POST https://api.telegram.org/bot&lt;token&gt;/sendMessage với cấu hình Notifications:Telegram.
/// Nếu kênh chưa được bật, nội dung sẽ được ghi ra log (chế độ mẫu) để kiểm thử.
/// </summary>
public class NotificationService : INotificationService
{
    private readonly NotificationOptions _options;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        IOptions<NotificationOptions> options,
        IHttpClientFactory httpClientFactory,
        ILogger<NotificationService> logger)
    {
        _options = options.Value;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task SendEmailAsync(
        IEnumerable<string> toEmails,
        string subject,
        string htmlBody,
        string? plainTextBody = null,
        CancellationToken cancellationToken = default)
    {
        var recipients = (toEmails ?? Enumerable.Empty<string>())
            .Where(email => !string.IsNullOrWhiteSpace(email))
            .Select(email => email.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (recipients.Count == 0)
        {
            _logger.LogWarning("Không có người nhận email cho thông báo '{Subject}'.", subject);
            return;
        }

        var emailOptions = _options.Email;

        // Chế độ mẫu: chưa bật SMTP -> ghi log để kiểm tra nội dung
        if (!emailOptions.Enabled
            || string.IsNullOrWhiteSpace(emailOptions.Host)
            || string.IsNullOrWhiteSpace(emailOptions.FromAddress))
        {
            _logger.LogInformation(
                "[Email mẫu - chưa cấu hình SMTP] Gửi tới: {Recipients} | Tiêu đề: {Subject}\n{Nội dung}",
                string.Join(", ", recipients),
                subject,
                plainTextBody ?? htmlBody);
            return;
        }

        using var message = new MailMessage
        {
            From = new MailAddress(emailOptions.FromAddress, emailOptions.FromName),
            Subject = subject,
            SubjectEncoding = Encoding.UTF8,
            Body = htmlBody,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = true
        };

        foreach (var recipient in recipients)
            message.To.Add(recipient);

        using var client = new SmtpClient(emailOptions.Host, emailOptions.Port)
        {
            EnableSsl = emailOptions.UseStartTls,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Credentials = string.IsNullOrWhiteSpace(emailOptions.UserName)
                ? CredentialCache.DefaultNetworkCredentials
                : new NetworkCredential(emailOptions.UserName, emailOptions.Password)
        };

        await client.SendMailAsync(message, cancellationToken);

        _logger.LogInformation(
            "Đã gửi email '{Subject}' tới {Count} người nhận: {Recipients}",
            subject, recipients.Count, string.Join(", ", recipients));
    }

    public async Task SendTelegramAsync(
        IEnumerable<string> chatIds,
        string text,
        CancellationToken cancellationToken = default)
    {
        var targets = (chatIds ?? Enumerable.Empty<string>())
            .Where(chatId => !string.IsNullOrWhiteSpace(chatId))
            .Select(chatId => chatId.Trim())
            .Distinct()
            .ToList();

        if (targets.Count == 0)
        {
            _logger.LogWarning("Chưa cấu hình Chat ID Telegram để gửi thông báo.");
            return;
        }

        var telegramOptions = _options.Telegram;

        // Chế độ mẫu: chưa bật Bot -> ghi log để kiểm tra nội dung
        if (!telegramOptions.Enabled || string.IsNullOrWhiteSpace(telegramOptions.BotToken))
        {
            _logger.LogInformation(
                "[Telegram mẫu - chưa cấu hình Bot] Gửi tới chat: {ChatIds}\n{Nội dung}",
                string.Join(", ", targets),
                text);
            return;
        }

        // Không ghi URL vì có chứa BotToken
        string requestUrl = $"https://api.telegram.org/bot{telegramOptions.BotToken}/sendMessage";
        var httpClient = _httpClientFactory.CreateClient();

        foreach (var chatId in targets)
        {
            using var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["chat_id"] = chatId,
                ["text"] = text,
                ["disable_web_page_preview"] = "true"
            });

            using var response = await httpClient.PostAsync(requestUrl, content, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                string responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError(
                    "Telegram Bot API trả về mã {StatusCode} cho chat {ChatId}: {ResponseBody}",
                    (int)response.StatusCode, chatId, responseBody);
                continue;
            }

            _logger.LogInformation("Đã gửi thông báo Telegram tới chat {ChatId}.", chatId);
        }
    }
}
