using System.Text.Json;
using WordStep.Domain.Models;

namespace WordStep.Infrastructure.Services;

public sealed class SeedOverlayLoader : ISeedOverlayLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public IReadOnlyList<WordEntry> Load(
        string dataRoot,
        string targetLang,
        string nativeLang,
        string bridgeLang = "en")
    {
        var t = targetLang.ToLowerInvariant();
        var n = nativeLang.ToLowerInvariant();
        var b = bridgeLang.ToLowerInvariant();

        var seedPath = Path.Combine(dataRoot, "Seeds", $"seed_{t}.json");
        if (!File.Exists(seedPath))
            throw new FileNotFoundException($"Seed file not found: {seedPath}");

        var seedItems = JsonSerializer.Deserialize<List<SeedDto>>(File.ReadAllText(seedPath), JsonOptions) ?? [];

        var overlayMap = LoadOverlay(Path.Combine(dataRoot, "Overlays", $"overlay_{t}_{n}.json"));
        var bridgeOverlayMap = (n != b)
            ? LoadOverlay(Path.Combine(dataRoot, "Overlays", $"overlay_{t}_{b}.json"))
            : new Dictionary<string, OverlayDto>();

        var result = new List<WordEntry>(seedItems.Count);

        foreach (var s in seedItems)
        {
            var meanings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var nativeClues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            if (overlayMap.TryGetValue(s.Id, out var ov))
            {
                if (!string.IsNullOrWhiteSpace(ov.Meaning))
                    meanings[n] = ov.Meaning.Trim();
                if (!string.IsNullOrWhiteSpace(ov.NativeClue))
                    nativeClues[n] = ov.NativeClue.Trim();
            }

            if (bridgeOverlayMap.TryGetValue(s.Id, out var bv))
            {
                if (!string.IsNullOrWhiteSpace(bv.Meaning))
                    meanings[b] = bv.Meaning.Trim();
                if (!string.IsNullOrWhiteSpace(bv.NativeClue))
                    nativeClues[b] = bv.NativeClue.Trim();
            }

            result.Add(new WordEntry(
                Id: s.Id,
                Text: s.Text,
                NormalizedGridText: s.NormalizedGridText,
                Level: s.Level,
                Category: s.Category,
                Phonetic: s.Phonetic,
                ExampleSentence: s.ExampleSentence,
                Meanings: meanings,
                Clues: new ClueSet(
                    Target: s.Clues?.Target ?? string.Empty,
                    Bridge: s.Clues?.Bridge,
                    Native: nativeClues
                )
            ));
        }

        return result;
    }

    private static Dictionary<string, OverlayDto> LoadOverlay(string path)
    {
        if (!File.Exists(path))
            return new Dictionary<string, OverlayDto>(StringComparer.OrdinalIgnoreCase);

        var items = JsonSerializer.Deserialize<List<OverlayDto>>(File.ReadAllText(path), JsonOptions) ?? [];
        var map = new Dictionary<string, OverlayDto>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            if (!string.IsNullOrWhiteSpace(item.Id))
                map[item.Id] = item;
        }
        return map;
    }

    private sealed record SeedDto(
        string Id,
        string Text,
        string NormalizedGridText,
        string Level,
        string Category,
        string Phonetic,
        string ExampleSentence,
        SeedCluesDto? Clues
    );

    private sealed record SeedCluesDto(string? Target, string? Bridge);
    private sealed record OverlayDto(string Id, string? Meaning, string? NativeClue);
}