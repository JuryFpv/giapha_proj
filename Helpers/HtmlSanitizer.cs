using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace GiaPhaWeb.Helpers;

/// <summary>
/// Làm sạch HTML do trình soạn thảo văn bản (Rich Text Editor) tạo ra trước khi lưu / hiển thị:
/// - Chỉ cho phép danh sách thẻ định dạng văn bản an toàn (đoạn, tiêu đề, đậm/nghiêng, danh sách, trích dẫn, liên kết...).
/// - Loại bỏ hoàn toàn script, style, iframe, form, thuộc tính sự kiện (onclick...), liên kết javascript:/data:.
/// - Chỉ giữ thuộc tính class (chữ/số/gạch) và style căn lề đơn giản (text-align).
/// </summary>
public static class HtmlSanitizer
{
    /// <summary>Độ dài tối đa của HTML đầu vào (ký tự) để tránh xử lý chuỗi quá lớn.</summary>
    public const int MaxInputLength = 100_000;

    private static readonly HashSet<string> AllowedTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "p", "br", "hr", "div", "span",
        "h1", "h2", "h3", "h4",
        "strong", "b", "em", "i", "u", "s", "sub", "sup",
        "blockquote", "ul", "ol", "li", "a"
    };

    private static readonly Regex DangerousBlockRegex = new(
        @"<\s*(script|style|iframe|object|embed|form|input|button|select|textarea|meta|link|base|svg|math|template|noscript)\b[^>]*>[\s\S]*?<\s*/\s*\1\s*>",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex DangerousSingleTagRegex = new(
        @"<\s*/?\s*(script|style|iframe|object|embed|form|input|button|select|textarea|meta|link|base|svg|math|template|noscript)\b[^>]*>",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex HtmlCommentRegex = new(@"<!--[\s\S]*?-->", RegexOptions.Compiled);

    private static readonly Regex TagRegex = new(
        @"<\s*(/?)\s*([a-zA-Z][a-zA-Z0-9]*)((?:\s+[^<>]*?)?)\s*(/?)\s*>",
        RegexOptions.Compiled);

    private static readonly Regex AttributeRegex = new(
        @"([a-zA-Z_:][-a-zA-Z0-9_:.]*)\s*(?:=\s*(?:""([^""]*)""|'([^']*)'|([^\s""'=<>`]+)))?",
        RegexOptions.Compiled);

    private static readonly Regex AlignStyleRegex = new(
        @"^\s*text-align\s*:\s*(left|right|center|justify)\s*;?\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex SafeClassRegex = new(@"^[a-zA-Z0-9_\-\s]+$", RegexOptions.Compiled);

    private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

    /// <summary>
    /// Trả về HTML đã được làm sạch (chuỗi rỗng nếu đầu vào null/rỗng).
    /// </summary>
    public static string Sanitize(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return string.Empty;

        string value = html;
        if (value.Length > MaxInputLength)
            value = value[..MaxInputLength];

        value = value.Replace("\0", string.Empty);
        value = HtmlCommentRegex.Replace(value, string.Empty);

        // Loại bỏ các khối nguy hiểm (kể cả trường hợp lồng nhau vài lớp)
        for (int i = 0; i < 3; i++)
        {
            string next = DangerousBlockRegex.Replace(value, string.Empty);
            if (next == value)
                break;
            value = next;
        }
        value = DangerousSingleTagRegex.Replace(value, string.Empty);

        var output = new StringBuilder(value.Length + 16);
        int lastIndex = 0;

        foreach (Match match in TagRegex.Matches(value))
        {
            // Phần văn bản nằm giữa thẻ trước và thẻ này
            if (match.Index > lastIndex)
                output.Append(EscapeText(value.AsSpan(lastIndex, match.Index - lastIndex)));

            lastIndex = match.Index + match.Length;

            bool isClosing = match.Groups[1].Value == "/";
            string tag = match.Groups[2].Value.ToLowerInvariant();
            string attributes = match.Groups[3].Value;

            if (!AllowedTags.Contains(tag))
                continue; // bỏ thẻ không nằm trong danh sách cho phép, giữ lại phần chữ bên trong

            if (isClosing)
            {
                if (tag is "br" or "hr")
                    continue;
                output.Append("</").Append(tag).Append('>');
                continue;
            }

            if (tag is "br" or "hr")
            {
                output.Append('<').Append(tag).Append(" />");
                continue;
            }

            var safeAttributes = new List<string>();
            if (tag == "a")
            {
                string? href = null;
                string? title = null;

                foreach (Match attr in AttributeRegex.Matches(attributes))
                {
                    string name = attr.Groups[1].Value.ToLowerInvariant();
                    string attrValue = DecodeAttributeValue(attr);
                    if (name == "href") href = attrValue;
                    else if (name == "title") title = attrValue;
                }

                if (!string.IsNullOrWhiteSpace(href) && IsSafeUrl(href))
                {
                    safeAttributes.Add($"href=\"{WebUtility.HtmlEncode(href.Trim())}\"");
                    safeAttributes.Add("target=\"_blank\"");
                    safeAttributes.Add("rel=\"noopener noreferrer\"");
                }

                if (!string.IsNullOrWhiteSpace(title))
                    safeAttributes.Add($"title=\"{WebUtility.HtmlEncode(title.Trim())}\"");
            }
            else
            {
                foreach (Match attr in AttributeRegex.Matches(attributes))
                {
                    string name = attr.Groups[1].Value.ToLowerInvariant();
                    string attrValue = DecodeAttributeValue(attr);

                    if (name == "class" && !string.IsNullOrWhiteSpace(attrValue) && attrValue.Length <= 120 && SafeClassRegex.IsMatch(attrValue))
                    {
                        string normalizedClass = WhitespaceRegex.Replace(attrValue.Trim(), " ");
                        safeAttributes.Add($"class=\"{WebUtility.HtmlEncode(normalizedClass)}\"");
                    }
                    else if (name == "style")
                    {
                        var styleMatch = AlignStyleRegex.Match(attrValue);
                        if (styleMatch.Success)
                            safeAttributes.Add($"style=\"text-align: {styleMatch.Groups[1].Value.ToLowerInvariant()}\"");
                    }
                }
            }

            output.Append('<').Append(tag);
            foreach (string attrText in safeAttributes)
                output.Append(' ').Append(attrText);
            output.Append('>');
        }

        if (lastIndex < value.Length)
            output.Append(EscapeText(value.AsSpan(lastIndex)));

        return output.ToString().Trim();
    }

    private static string DecodeAttributeValue(Match attr)
    {
        string raw = attr.Groups[2].Success
            ? attr.Groups[2].Value
            : attr.Groups[3].Success
                ? attr.Groups[3].Value
                : attr.Groups[4].Value;
        return WebUtility.HtmlDecode(raw ?? string.Empty);
    }

    private static bool IsSafeUrl(string url)
    {
        url = url.Trim();
        if (url.Length == 0)
            return false;

        // Liên kết tương đối trong cùng website hoặc neo (#mục lục)
        if (url.StartsWith('/') || url.StartsWith('#'))
            return true;

        return url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
               || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
               || url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)
               || url.StartsWith("tel:", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Chuẩn hóa phần văn bản thuần: giải mã thực thể HTML rồi mã hóa lại để không bị nhân đôi
    /// (VD: "&amp;" không trở thành "&amp;amp;") và mọi ký tự &lt; &gt; &amp; đều được thoát an toàn.
    /// </summary>
    private static string EscapeText(ReadOnlySpan<char> text)
    {
        if (text.IsEmpty)
            return string.Empty;
        string decoded = WebUtility.HtmlDecode(text.ToString());
        return WebUtility.HtmlEncode(decoded);
    }
}
