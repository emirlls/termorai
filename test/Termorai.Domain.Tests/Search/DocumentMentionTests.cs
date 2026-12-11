using Shouldly;
using Xunit;

namespace Termorai.Search;

public class DocumentMentionTests
{
    [Theory]
    [InlineData("01 hizmet sözleşmesinde ödeme vadesi kaç gün?", "01-hizmet-sozlesmesi-v1")]
    [InlineData("01-hizmet-sozlesmesi-v1 dosyasında fesih süresi nedir?", "01-hizmet-sozlesmesi-v1")]
    [InlineData("T5 Danışmanlık Sözleşmesi'nin süresi ne kadar?", "T5-danismanlik-sozlesmesi")]
    [InlineData("Hizmet sözleşmesi – yenileme dönemi belgesinde ücret nedir?", "Hizmet sözleşmesi – yenileme dönemi")]
    public void A_question_naming_a_title_mentions_it(string question, string title)
    {
        DocumentMention.IsMentioned(question, title).ShouldBeTrue();
    }

    [Theory]
    [InlineData("02 hizmet sözleşmesinde ödeme vadesi kaç gün?", "01-hizmet-sozlesmesi-v1")]
    [InlineData("Hizmet sözleşmesinde ödeme vadesi kaç gün?", "01-hizmet-sozlesmesi-v1")]
    [InlineData("Sözleşme kendiliğinden yenileniyor mu?", "Hizmet sözleşmesi – yenileme dönemi")]
    [InlineData("Sözleşme ne zaman bitiyor?", "Sözleşme")]
    public void A_question_that_does_not_name_the_title_does_not_mention_it(string question, string title)
    {
        DocumentMention.IsMentioned(question, title).ShouldBeFalse();
    }

    [Fact]
    public void Only_the_most_specific_of_the_mentioned_titles_are_kept()
    {
        string[] titles = ["Hizmet Sözleşmesi", "01-hizmet-sozlesmesi-v1", "02-hizmet-sozlesmesi-v2", "T8-gizlilik-sozlesmesi"];

        DocumentMention.Mentioned("01 hizmet sözleşmesinde ödeme vadesi kaç gün?", titles, t => t).ShouldBe(["01-hizmet-sozlesmesi-v1"]);
        DocumentMention.Mentioned("01 ve 02 hizmet sözleşmesi arasındaki fark nedir?", titles, t => t)
            .ShouldBe(["01-hizmet-sozlesmesi-v1", "02-hizmet-sozlesmesi-v2"]);
        DocumentMention.Mentioned("Fesih bildirimi kaç gün önce yapılır?", titles, t => t).ShouldBeEmpty();
    }
}
