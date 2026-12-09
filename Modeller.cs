namespace YMH219_Translator;

/// <summary>
/// Çeviri kaynak veya hedef dil seçeneğini temsil eder.
/// </summary>
public sealed record DilSecenegi(string Kod, string Ad, string KulturKodu)
{
    public override string ToString() => $"{Ad} ({Kod.ToUpperInvariant()})";
}

/// <summary>
/// Hazır dil kataloğu ve hızlı seçim çiftleri.
/// </summary>
public static class DilListesi
{
    public static IReadOnlyList<DilSecenegi> TumDiller { get; } = new DilSecenegi[]
    {
        new("tr", "Türkçe", "tr-TR"),
        new("en", "İngilizce", "en-US"),
        new("de", "Almanca", "de-DE"),
        new("fr", "Fransızca", "fr-FR"),
        new("es", "İspanyolca", "es-ES"),
        new("it", "İtalyanca", "it-IT"),
        new("ar", "Arapça", "ar-SA"),
        new("ru", "Rusça", "ru-RU"),
        new("ja", "Japonca", "ja-JP"),
        new("ko", "Korece", "ko-KR"),
        new("pt", "Portekizce", "pt-PT"),
        new("zh", "Çince", "zh-CN")
    };

    public static IReadOnlyList<(string KaynakKod, string HedefKod, string Etiket)> HazirCiftler { get; } =
    [
        ("tr", "en", "Türkçe → İngilizce"),
        ("en", "tr", "İngilizce → Türkçe"),
        ("tr", "de", "Türkçe → Almanca"),
        ("tr", "fr", "Türkçe → Fransızca"),
        ("tr", "es", "Türkçe → İspanyolca"),
        ("tr", "ar", "Türkçe → Arapça"),
        ("en", "de", "İngilizce → Almanca"),
        ("en", "ja", "İngilizce → Japonca")
    ];

    /// <summary>Verilen dil koduna göre dil seçeneğini bulur; bulunamazsa ilk dili döndürür.</summary>
    public static DilSecenegi Bul(string kod) =>
        TumDiller.FirstOrDefault(d => string.Equals(d.Kod, kod, StringComparison.OrdinalIgnoreCase))
        ?? TumDiller[0];
}

/// <summary>
/// API'den dönen sözlük / alternatif çeviri eşleşmesi.
/// </summary>
public sealed record AlternatifEslesme(
    string KaynakMetin,
    string Ceviri,
    double EslesmeOrani,
    string Saglayici);

/// <summary>
/// Tek bir çeviri isteğinin sonucunu ve meta verilerini taşır.
/// </summary>
public sealed record CeviriSonucu(
    string KaynakMetin,
    string CevrilenMetin,
    DilSecenegi KaynakDil,
    DilSecenegi HedefDil,
    double EslesmeOrani,
    IReadOnlyList<AlternatifEslesme> Alternatifler,
    DateTime Zaman);

/// <summary>
/// Çeviri, ağ, JSON ayrıştırma veya girdi doğrulama hatalarında fırlatılan özel hata sınıfı.
/// </summary>
public class CeviriHatasi : Exception
{
    public bool AgHatasiMi { get; }

    public CeviriHatasi(string mesaj, bool agHatasiMi = false, Exception? ic = null)
        : base(mesaj, ic)
    {
        AgHatasiMi = agHatasiMi;
    }
}
