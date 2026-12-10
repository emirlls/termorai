using System;
using System.Linq;
using Termorai.Entities.Conversations;
using Termorai.Enums;
using Termorai.Models.Conversations;
using Shouldly;
using Xunit;

namespace Termorai.Conversations;

public class ConversationMessageTests
{
    private static readonly DateTime Now = new(2026, 3, 1, 9, 0, 0, DateTimeKind.Utc);

    private static readonly CitationSource[] Sources =
    [
        new("S1", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 3, "Süre", "Sözleşme 12 ay sürer."),
        new("S2", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 5, "Ödeme", "Ödeme 30 gün içinde yapılır.")
    ];

    private static ConversationMessage StartedAnswer()
    {
        var answer = ConversationMessage.CreatePendingAnswer(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now);
        answer.Start(Now, Now.AddMinutes(-20));
        return answer;
    }

    [Fact]
    public void Only_citations_of_offered_sources_are_kept_with_their_pages()
    {
        var answer = StartedAnswer();

        answer.Complete("Süre 12 aydır [S1].", false, ["S1", "S9"], Sources, "model", "prompt-v1", Guid.NewGuid, Now);

        answer.Status.ShouldBe(AnswerStatus.Completed);
        answer.InsufficientEvidence.ShouldBeFalse();
        answer.Citations.Single().Label.ShouldBe("S1");
        answer.Citations.Single().PageNumber.ShouldBe(3);
    }

    [Fact]
    public void An_answer_without_a_valid_citation_is_reported_as_insufficient_evidence()
    {
        var answer = StartedAnswer();

        answer.Complete("Muhtemelen 24 aydır.", false, ["S7"], Sources, "model", "prompt-v1", Guid.NewGuid, Now);

        answer.InsufficientEvidence.ShouldBeTrue();
        answer.Citations.ShouldBeEmpty();
    }

    [Fact]
    public void Without_retrieved_evidence_the_answer_completes_without_citations()
    {
        var answer = StartedAnswer();

        answer.CompleteWithoutEvidence("none", "retrieval-only", Now);

        answer.Status.ShouldBe(AnswerStatus.Completed);
        answer.InsufficientEvidence.ShouldBeTrue();
        answer.Citations.ShouldBeEmpty();
    }
}
