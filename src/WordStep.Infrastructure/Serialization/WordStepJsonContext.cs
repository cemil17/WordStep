using System.Text.Json.Serialization;
using WordStep.Domain.Entities;

namespace WordStep.Infrastructure.Serialization;

/// <summary>
/// Source-generated System.Text.Json context for NativeAOT and Trimming compatibility.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(List<Word>))]
[JsonSerializable(typeof(Word))]
[JsonSerializable(typeof(SavedPuzzleState))]
public sealed partial class WordStepJsonContext : JsonSerializerContext;
