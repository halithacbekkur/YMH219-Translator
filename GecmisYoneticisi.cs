using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace YMH219_Translator;

/// <summary>
/// Çeviri geçmişini bellekte yönetir ve CSV, TXT veya JSON olarak dosyaya aktarır.
/// </summary>
public sealed class GecmisYoneticisi
{
    private readonly List<CeviriSonucu> _kayitlar = new();

    public IReadOnlyList<CeviriSonucu> Kayitlar => _kayitlar;

    public void Ekle(CeviriSonucu sonuc) => _kayitlar.Add(sonuc);

    public void Temizle() => _kayitlar.Clear();

    public void CsvKaydet(string yol)
    {
        GecmisBosMuKontrolEt();

        var tr = CultureInfo.GetCultureInfo("tr-TR");
        var sb = new StringBuilder();
        sb.AppendLine("Zaman;KaynakDil;HedefDil;KaynakMetin;Ceviri;Eslesme");

        foreach (var k in _kayitlar)
        {
            sb.AppendLine(string.Join(";", new[]
            {
                k.Zaman.ToString("yyyy-MM-dd HH:mm:ss"),
                k.KaynakDil.Ad,
                k.HedefDil.Ad,
                k.KaynakMetin,
                k.CevrilenMetin,
                k.EslesmeOrani.ToString("0.00", tr)
            }.Select(CsvKacis)));
        }

        DosyayaYaz(yol, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    public void TxtKaydet(string yol)
    {
        GecmisBosMuKontrolEt();

        var sb = new StringBuilder();
        sb.AppendLine("YMH219 Çok Dilli Sözlük ve Çeviri Geçmişi");
        sb.AppendLine($"Oluşturma: {DateTime.Now:dd.MM.yyyy HH:mm:ss} | Toplam Kayıt: {_kayitlar.Count}");
        sb.AppendLine(new string('=', 60));

        for (int i = 0; i < _kayitlar.Count; i++)
        {
            var k = _kayitlar[i];
            sb.AppendLine($"#{i + 1} [{k.Zaman:dd.MM.yyyy HH:mm:ss}] {k.KaynakDil} → {k.HedefDil} (Eşleşme: %{k.EslesmeOrani * 100:0})");
            sb.AppendLine($"Kaynak : {k.KaynakMetin}");
            sb.AppendLine($"Çeviri : {k.CevrilenMetin}");
            sb.AppendLine(new string('-', 60));
        }

        DosyayaYaz(yol, sb.ToString(), Encoding.UTF8);
    }

    public void JsonKaydet(string yol)
    {
        GecmisBosMuKontrolEt();

        var duzKayitlar = _kayitlar.Select(k => new
        {
            Zaman = k.Zaman.ToString("yyyy-MM-dd HH:mm:ss"),
            KaynakDil = k.KaynakDil.Kod,
            HedefDil = k.HedefDil.Kod,
            k.KaynakMetin,
            k.CevrilenMetin,
            EslesmeOrani = Math.Round(k.EslesmeOrani, 3)
        }).ToList();

        var json = JsonSerializer.Serialize(duzKayitlar, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });

        DosyayaYaz(yol, json, Encoding.UTF8);
    }

    private void GecmisBosMuKontrolEt()
    {
        if (_kayitlar.Count == 0)
            throw new CeviriHatasi("Kaydedilecek çeviri geçmişi bulunmuyor.");
    }

    private static void DosyayaYaz(string yol, string icerik, Encoding kodlama)
    {
        try
        {
            File.WriteAllText(yol, icerik, kodlama);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new CeviriHatasi($"Dosya kaydedilemedi (dosya açık veya yazma izni yok):\n{yol}", agHatasiMi: false, ex);
        }
    }

    private static string CsvKacis(string alan) =>
        alan.IndexOfAny([';', '"', '\n', '\r']) >= 0
            ? $"\"{alan.Replace("\"", "\"\"")}\""
            : alan;
}
