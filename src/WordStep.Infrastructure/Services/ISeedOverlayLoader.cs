using WordStep.Domain.Models;

namespace WordStep.Infrastructure.Services;

public interface ISeedOverlayLoader
{
    IReadOnlyList<WordEntry> Load(
        string dataRoot,
        string targetLang,
        string nativeLang,
        string bridgeLang = "en");
}