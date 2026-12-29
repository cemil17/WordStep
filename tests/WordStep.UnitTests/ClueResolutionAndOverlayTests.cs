using WordStep.Domain.Models;
using WordStep.Domain.Services;
using WordStep.Infrastructure.Services;
using Xunit;

namespace WordStep.UnitTests;

public sealed class ClueResolutionAndOverlayTests
{
    [Fact]
    public void ClueResolver_HidesBridgeTab_WhenTargetEqualsBridgeOrDuplicatesTargetClue()
    {
        WordEntry entry = new(
            Id: "en_a1_001",
            Text: "APPLE",
            NormalizedGridText: "APPLE",
            Level: "A1",
            Category: "Food",
            Phonetic: "/ˈæp.əl/",
            ExampleSentence: "I ate an _____.",
            Meanings: new Dictionary<string, string> { ["tr"] = "Elma", ["en"] = "Apple" },
            Clues: new ClueSet(
                Target: "A crisp fruit",
                Bridge: "A crisp fruit",
                Native: new Dictionary<string, string> { ["tr"] = "Kirmizi veya yesil meyve" }
            )
        );

        ResolvedClues sameLang = ClueResolver.Resolve(entry, targetLang: "en", nativeLang: "tr", bridgeLang: "en");
        Assert.False(sameLang.ShowBridgeTab);
        Assert.Null(sameLang.BridgeClue);
        Assert.True(sameLang.ShowNativeClue);
        Assert.Equal("Elma", sameLang.Meaning);

        ResolvedClues sameAsNative = ClueResolver.Resolve(entry, targetLang: "tr", nativeLang: "tr", bridgeLang: "en");
        Assert.False(sameAsNative.ShowNativeClue);
        Assert.Null(sameAsNative.NativeClue);
    }

    [Fact]
    public void SeedOverlayLoader_MergesSeedAndOverlays_IntoWordEntries()
    {
        string tempRoot = Path.Combine(Path.GetTempPath(), $"wordstep_overlay_{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(tempRoot, "Seeds"));
        Directory.CreateDirectory(Path.Combine(tempRoot, "Overlays"));

        try
        {
            string seedJson = """
                [
                  {
                    "id": "en_a1_001",
                    "text": "APPLE",
                    "normalizedGridText": "APPLE",
                    "level": "A1",
                    "category": "Food",
                    "targetClue": "A crisp fruit",
                    "bridgeClue": "Kirmizi meyve"
                  }
                ]
                """;
            string overlayTrJson = """
                [
                  {
                    "id": "en_a1_001",
                    "meaning": "Elma",
                    "nativeClue": "Tatli bir meyve"
                  }
                ]
                """;

            File.WriteAllText(Path.Combine(tempRoot, "Seeds", "seed_en.json"), seedJson);
            File.WriteAllText(Path.Combine(tempRoot, "Overlays", "overlay_en_tr.json"), overlayTrJson);

            SeedOverlayLoader loader = new();
            IReadOnlyList<WordEntry> entries = loader.Load(tempRoot, targetLang: "en", nativeLang: "tr", bridgeLang: "en");

            WordEntry entry = Assert.Single(entries);
            Assert.Equal("APPLE", entry.Text);
            Assert.Equal("Elma", entry.Meanings["tr"]);
            Assert.Equal("Tatli bir meyve", entry.Clues.Native["tr"]);
        }
        finally
        {
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
public void ClueResolver_ShowsBridgeTab_WhenTargetDiffersFromBridgeAndNotSameLanguage()
{
    WordEntry entry = new(
        Id: "de_a1_001",
        Text: "BAHNHOF",
        NormalizedGridText: "BAHNHOF",
        Level: "A1",
        Category: "Travel",
        Phonetic: "/ˈbaːnhoːf/",
        ExampleSentence: "Der Zug hält am _____.",
        Meanings: new Dictionary<string, string> { ["tr"] = "İstasyon" },
        Clues: new ClueSet(
            Target: "Ort, an dem Züge halten",
            Bridge: "Stopping point for trains",
            Native: new Dictionary<string, string> { ["tr"] = "Trenlerin durduğu yer" }
        )
    );

    ResolvedClues resolved = ClueResolver.Resolve(entry, targetLang: "de", nativeLang: "tr", bridgeLang: "en");

    Assert.True(resolved.ShowBridgeTab);
    Assert.Equal("Stopping point for trains", resolved.BridgeClue);
    Assert.True(resolved.ShowNativeClue);
    Assert.Equal("Trenlerin durduğu yer", resolved.NativeClue);
}

[Fact]
public void ClueResolver_FallsBackToMeaning_WhenNativeClueMissingAndTargetDiffersFromNative()
{
    WordEntry entry = new(
        Id: "en_a2_010",
        Text: "INJURY",
        NormalizedGridText: "INJURY",
        Level: "A2",
        Category: "Health",
        Phonetic: "/ˈɪn.dʒər.i/",
        ExampleSentence: "Stretching prevents muscle _____.",
        Meanings: new Dictionary<string, string> { ["tr"] = "yaralanma" },
        Clues: new ClueSet(
            Target: "Physical harm from a fall or crash",
            Bridge: "Sprain or cut needing care",
            Native: new Dictionary<string, string>()
        )
    );

    ResolvedClues resolved = ClueResolver.Resolve(entry, targetLang: "en", nativeLang: "tr", bridgeLang: "en");

    Assert.Equal("yaralanma", resolved.Meaning);
    Assert.True(resolved.ShowNativeClue);
    Assert.Equal("Sprain or cut needing care", resolved.NativeClue);
}
[Fact]
public void ClueResolver_ShowsBridgeTab_WhenBridgeDiffersFromTarget()
{
    WordEntry entry = new(
        Id: "en_a2_010",
        Text: "INJURY",
        NormalizedGridText: "INJURY",
        Level: "A2",
        Category: "Health",
        Phonetic: "/ˈɪn.dʒər.i/",
        ExampleSentence: "Stretching prevents muscle _____.",
        Meanings: new Dictionary<string, string> { ["tr"] = "yaralanma" },
        Clues: new ClueSet(
            Target: "Physical harm from a fall or crash",
            Bridge: "Sprain or cut needing care",
            Native: new Dictionary<string, string> { ["tr"] = "yaralanma" }
        )
    );

    ResolvedClues resolved = ClueResolver.Resolve(entry, targetLang: "en", nativeLang: "tr", bridgeLang: "en");

    Assert.True(resolved.ShowBridgeTab);
    Assert.Equal("Sprain or cut needing care", resolved.BridgeClue);
    Assert.True(resolved.ShowNativeClue);
    Assert.Equal("yaralanma", resolved.NativeClue);
}

}