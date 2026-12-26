using WordStep.Domain.Models;
using WordStep.Domain.Services;

namespace WordStep.Application.Services;

public interface IWordClueProvider
{
    ResolvedClues ResolveForEntry(
        WordEntry entry,
        string targetLang,
        string nativeLang,
        string bridgeLang = "en");
}

public sealed class WordClueProvider : IWordClueProvider
{
    public ResolvedClues ResolveForEntry(
        WordEntry entry,
        string targetLang,
        string nativeLang,
        string bridgeLang = "en")
        => ClueResolver.Resolve(entry, targetLang, nativeLang, bridgeLang);
}