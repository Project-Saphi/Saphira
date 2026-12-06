using Discord;
using System.Globalization;
using System.Text.Json;

namespace Saphira.Discord.Messaging.EmoteMapper;

public class TierEmoteMapper
{
    private const string ResourceFileName = "tiers.json";

    private static readonly JsonResourceEmoteMapper<TierData> _mapper = new(ResourceFileName);
    private static readonly Lazy<Dictionary<string, Color>> _colors = new(LoadColors);

    public static string? MapTierToEmote(string tierId)
    {
        return _mapper.MapToEmote(tierId);
    }

    /// <summary>The accent colour of a standard tier, configured as a hex value like <c>#9B59B6</c> in tiers.json.</summary>
    public static Color? MapTierToColor(string tierId)
    {
        return _colors.Value.TryGetValue(tierId, out var color) ? color : null;
    }

    private static Dictionary<string, Color> LoadColors()
    {
        try
        {
            var jsonPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "resources", ResourceFileName);
            var items = JsonSerializer.Deserialize<List<TierData>>(File.ReadAllText(jsonPath), new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            var colors = new Dictionary<string, Color>();

            foreach (var item in items ?? [])
            {
                if (uint.TryParse(item.Color?.TrimStart('#'), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb))
                {
                    colors[item.Name] = new Color(rgb);
                }
            }

            return colors;
        }
        catch
        {
            return [];
        }
    }

    private class TierData : IEmoteData
    {
        public string Name { get; set; } = string.Empty;
        public string Emote { get; set; } = string.Empty;
        public string? Color { get; set; }
    }
}
