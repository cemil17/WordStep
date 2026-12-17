namespace WordStep.Domain.Entities;

/// <summary>
/// Tracks Spaced Repetition System (SRS) metrics and error history for a vocabulary word.
/// </summary>
public sealed class UserProgress
{
    public int Id { get; set; }

    public int WordId { get; set; }

    public int SeenCount { get; set; }

    public int CorrectCount { get; set; }

    public int MistakeCount { get; set; }

    /// <summary>
    /// Mastery tier from 0 (unseen/weak) to 5 (mastered).
    /// </summary>
    public int MasteryLevel { get; set; }

    public DateTimeOffset? LastReviewedAtUtc { get; set; }

    public DateTimeOffset? NextReviewAtUtc { get; set; }
}
