namespace Termorai.Constants;

public static class HolidayConstants
{
    public const int NameMaxLength = 100;
    public const int MaxCount = 500;
    public const int MinYear = 2000;
    public const int MaxYear = 2100;

    /// <summary>Turkey's public holidays on fixed dates (month, day, name); religious holidays move every year and are added by hand.</summary>
    public static readonly (int Month, int Day, string Name)[] TurkishFixedHolidays =
    [
        (1, 1, "Yılbaşı"),
        (4, 23, "Ulusal Egemenlik ve Çocuk Bayramı"),
        (5, 1, "Emek ve Dayanışma Günü"),
        (5, 19, "Atatürk'ü Anma, Gençlik ve Spor Bayramı"),
        (7, 15, "Demokrasi ve Milli Birlik Günü"),
        (8, 30, "Zafer Bayramı"),
        (10, 29, "Cumhuriyet Bayramı")
    ];
}
