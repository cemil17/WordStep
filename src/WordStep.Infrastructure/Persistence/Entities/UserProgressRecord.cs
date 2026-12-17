using SQLite;

namespace WordStep.Infrastructure.Persistence.Entities;

[Table("UserProgress")]
internal sealed class UserProgressRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed(Unique = true)]
    public int WordId { get; set; }

    public int SeenCount { get; set; }

    public int CorrectCount { get; set; }

    public int MistakeCount { get; set; }

    public int MasteryLevel { get; set; }

    public long? LastReviewedAtUnixMs { get; set; }

    public long? NextReviewAtUnixMs { get; set; }
}
