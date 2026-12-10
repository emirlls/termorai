using System.Collections.Generic;

namespace Termorai.AiServices;

/// <summary>
/// Invented contract texts for tests (no real contract or party). Each page is a list of sections; the fake text
/// extractor turns every section into one chunk.
/// </summary>
public static class SyntheticContracts
{
    public sealed record Section(string Heading, string Text);

    public static IReadOnlyList<IReadOnlyList<Section>> ServiceAgreement { get; } =
    [
        [
            new("1. Taraflar", "Bu Hizmet Sözleşmesi Örnek Yazılım A.Ş. ile Deneme Lojistik Ltd. Şti. arasında imzalanmıştır."),
            new("2. Süre", "Sözleşme 01.01.2026 tarihinde başlar ve 31.12.2026 tarihinde sona erer. Taraflardan biri 15 gün önceden bildirimde bulunmadıkça sözleşme kendiliğinden bir yıl uzar.")
        ],
        [
            new("3. Ödeme", "Hizmet bedeli fatura tarihinden itibaren 90 gün içinde ödenir."),
            new("4. Sorumluluk", "Yüklenici, hizmetten doğan zararlardan sınırsız olarak sorumludur.")
        ]
    ];

    /// <summary>The second version: longer notice, shorter payment term and a data protection clause.</summary>
    public static IReadOnlyList<IReadOnlyList<Section>> ServiceAgreementV2 { get; } =
    [
        [
            new("1. Taraflar", "Bu Hizmet Sözleşmesi Örnek Yazılım A.Ş. ile Deneme Lojistik Ltd. Şti. arasında imzalanmıştır."),
            new("2. Süre", "Sözleşme 01.01.2026 tarihinde başlar ve 31.12.2027 tarihinde sona erer. Taraflardan biri 60 gün önceden bildirimde bulunmadıkça sözleşme kendiliğinden bir yıl uzar.")
        ],
        [
            new("3. Ödeme", "Hizmet bedeli fatura tarihinden itibaren 30 gün içinde ödenir."),
            new("5. Kişisel Veriler", "Kişisel veriler 6698 sayılı KVKK kapsamında işlenir.")
        ]
    ];

    public static IReadOnlyList<IReadOnlyList<Section>> NonDisclosure { get; } =
    [
        [
            new("1. Gizli Bilgi", "Taraflar birbirlerinin ticari sırlarını üçüncü kişilere açıklamaz."),
            new("2. Süre", "Gizlilik yükümlülüğü sözleşme bitiminden sonra iki yıl devam eder.")
        ]
    ];
}
