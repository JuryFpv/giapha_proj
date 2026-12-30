namespace GiaPhaWeb.Services.Interfaces;

/// <summary>
/// Dịch vụ gửi thông báo ra bên ngoài qua Email (SMTP) và Telegram Bot.
/// Khi kênh tương ứng chưa được bật/cấu hình trong appsettings.json, phần mẫu sẽ ghi nội dung ra log
/// để có thể kiểm thử mà không gửi thật.
/// </summary>
public interface INotificationService
{
    /// <summary>
    /// Gửi email HTML tới danh sách người nhận.
    /// </summary>
    Task SendEmailAsync(
        IEnumerable<string> toEmails,
        string subject,
        string htmlBody,
        string? plainTextBody = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gửi tin nhắn Telegram tới danh sách Chat ID thông qua Telegram Bot API (sendMessage).
    /// </summary>
    Task SendTelegramAsync(
        IEnumerable<string> chatIds,
        string text,
        CancellationToken cancellationToken = default);
}
