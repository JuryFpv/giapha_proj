namespace GiaPhaWeb.Options;

public class GoogleMapsOptions
{
    public string ApiKey { get; set; } = "";
    public string MapId { get; set; } = "";
    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey) && !string.IsNullOrWhiteSpace(MapId);
}
