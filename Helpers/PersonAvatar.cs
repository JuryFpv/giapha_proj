namespace GiaPhaWeb.Helpers;

public static class PersonAvatar
{
    public const string DefaultUrl = "/images/avatar-default.svg";
    public static string Url(string? value) => !string.IsNullOrWhiteSpace(value)
        && value.StartsWith('/') && !value.StartsWith("//") && !value.Contains('\\') && !value.Any(char.IsControl)
        ? value : DefaultUrl;
}
