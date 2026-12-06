namespace Saphira.Core.Twitch;

public class Twitch
{
    public static string GetStreamThumbnailUrl(string accountName)
    {
        if (string.IsNullOrEmpty(accountName))
        {
            return string.Empty;
        }

        return $"https://static-cdn.jtvnw.net/previews-ttv/live_user_{accountName}-1920x1080.jpg";
    }

    /// <summary>The account in a link like <c>https://twitch.tv/name</c>; null for anything that is no absolute link.</summary>
    public static string? ExtractAccountNameFromStreamUrl(string? streamUrl)
    {
        if (!Uri.TryCreate(streamUrl, UriKind.Absolute, out var uri))
        {
            return null;
        }

        var pathSegments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

        return pathSegments.Length > 0 ? pathSegments[0] : null;
    }
}
