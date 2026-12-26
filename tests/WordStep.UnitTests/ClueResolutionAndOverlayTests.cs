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
}