using Shouldly;
using Xunit;

namespace Termorai.Search;

public class KeywordQueryTests
{
    [Fact]
    public void A_question_keeps_its_meaningful_words_as_stems()
    {
        KeywordQuery.Terms("01 hizmet sözleşmesinde ödeme vadesi kaç gün ve sözleşme kendiliğinden yenileniyor mu?")
            .ShouldBe(["01", "hizme", "sözleşmesi", "ödeme", "vades", "gün", "sözle", "kendiliğin", "yenileni"]);
    }

    [Fact]
    public void Stop_words_alone_give_no_terms()
    {
        KeywordQuery.Terms("ve mi ne kaç nedir?").ShouldBeEmpty();
        KeywordQuery.ToTsQuery("ve mi ne kaç nedir?").ShouldBeNull();
    }

    [Fact]
    public void The_full_text_query_matches_any_term_and_words_by_their_beginning()
    {
        KeywordQuery.ToTsQuery("Fesih bildirimi 30 gün mü?").ShouldBe("fesih:* | bildir:* | 30 | gün:*");
    }

    [Theory]
    [InlineData("Hizmet bedeli fatura tarihinden itibaren 90 gün içinde ödenir.", "ödeme vadesi kaç gün")]
    [InlineData("Taraflardan biri bildirimde bulunmadıkça sözleşme kendiliğinden bir yıl uzar.", "sözleşmesi kendiliğinden yenileniyor mu")]
    public void A_clause_scores_for_a_question_worded_differently(string clause, string question)
    {
        KeywordQuery.Score(clause, KeywordQuery.Terms(question)).ShouldBeGreaterThan(0);
    }
}
