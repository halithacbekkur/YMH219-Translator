using System.Globalization;
using System.Net;
using System.Text.Json;

namespace YMH219_Translator;

/// <summary>
/// MyMemory Translation API üzerinden asenkron çeviri yapan servis sınıfı.
/// HttpClient çağrısını ve System.Text.Json yanıt çözümlemesini kapsüller.
/// </summary>
public sealed class CeviriServisi : IDisposable
{
    public const int MaxKarakter = 500;
    public const string VarsayilanApiAdresi = "https://api.mymemory.translated.net/get";

    private readonly HttpClient _http;
    private readonly bool _hariciHttpClient;
    private readonly string _apiAdresi;

    public CeviriServisi(string? apiAdresi = null)
    {
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("YMH219-Translator/1.0");
        _hariciHttpClient = false;
        _apiAdresi = string.IsNullOrWhiteSpace(apiAdresi) ? VarsayilanApiAdresi : apiAdresi.TrimEnd('/');
    }

    public CeviriServisi(HttpClient httpClient, string? apiAdresi = null)
    {
        _http = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _hariciHttpClient = true;
        _apiAdresi = string.IsNullOrWhiteSpace(apiAdresi) ? VarsayilanApiAdresi : apiAdresi.TrimEnd('/');
    }

    /// <summary>
    /// Verilen metni kaynak dilden hedef dile asenkron olarak çevirir.
    /// </summary>
    public async Task<CeviriSonucu> CevirAsync(
        string metin,
        DilSecenegi kaynakDil,
        DilSecenegi hedefDil,
        CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(kaynakDil);
        ArgumentNullException.ThrowIfNull(hedefDil);

        var temizMetin = (metin ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(temizMetin))
            throw new CeviriHatasi("Çevrilecek metin boş olamaz. Lütfen bir kelime veya cümle girin.");

        if (temizMetin.Length > MaxKarakter)
            throw new CeviriHatasi($"Metin en fazla {MaxKarakter} karakter olabilir (girilen: {temizMetin.Length}).");

        if (string.Equals(kaynakDil.Kod, hedefDil.Kod, StringComparison.OrdinalIgnoreCase))
            throw new CeviriHatasi("Kaynak dil ve hedef dil aynı olamaz. Lütfen farklı bir hedef dil seçin.");

        var url = $"{_apiAdresi}?q={Uri.EscapeDataString(temizMetin)}&langpair={kaynakDil.Kod}|{hedefDil.Kod}";

        HttpResponseMessage yanit;
        try
        {
            yanit = await _http.GetAsync(url, iptal);
        }
        catch (TaskCanceledException ex) when (!iptal.IsCancellationRequested)
        {
            throw new CeviriHatasi("İstek zaman aşımına uğradı. İnternet bağlantınızı kontrol edip tekrar deneyin.", agHatasiMi: true, ex);
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException ex)
        {
            throw new CeviriHatasi("Çeviri servisine bağlanılamadı. İnternet bağlantınız kesilmiş veya çevrimdışı olabilirsiniz.", agHatasiMi: true, ex);
        }

        using (yanit)
        {
            string icerik;
            try
            {
                icerik = await yanit.Content.ReadAsStringAsync(iptal);
            }
            catch (TaskCanceledException ex) when (!iptal.IsCancellationRequested)
            {
                throw new CeviriHatasi("Yanıt okunurken zaman aşımı oluştu.", agHatasiMi: true, ex);
            }
            catch (HttpRequestException ex)
            {
                throw new CeviriHatasi("Sunucudan yanıt alınırken ağ hatası oluştu.", agHatasiMi: true, ex);
            }

            if (string.IsNullOrWhiteSpace(icerik))
                throw new CeviriHatasi($"Çeviri servisi boş yanıt döndürdü (HTTP {(int)yanit.StatusCode}).");

            return YanitiCozumle(icerik, yanit, temizMetin, kaynakDil, hedefDil);
        }
    }

    private static CeviriSonucu YanitiCozumle(
        string json,
        HttpResponseMessage yanit,
        string kaynakMetin,
        DilSecenegi kaynakDil,
        DilSecenegi hedefDil)
    {
        try
        {
            using var belge = JsonDocument.Parse(json);
            var kok = belge.RootElement;

            if (kok.TryGetProperty("quotaFinished", out var kotaElem) &&
                kotaElem.ValueKind == JsonValueKind.True)
            {
                throw new CeviriHatasi("MyMemory API günlük ücretsiz kullanım kotası doldu. Daha sonra tekrar deneyin.");
            }

            int durumKodu = kok.TryGetProperty("responseStatus", out var durumElem)
                ? GuvenliIntOku(durumElem, (int)yanit.StatusCode)
                : (int)yanit.StatusCode;

            string detay = kok.TryGetProperty("responseDetails", out var detayElem) && detayElem.ValueKind == JsonValueKind.String
                ? detayElem.GetString() ?? string.Empty
                : string.Empty;

            if (!yanit.IsSuccessStatusCode || durumKodu != 200)
            {
                string sebep = string.IsNullOrWhiteSpace(detay) ? $"HTTP {(int)yanit.StatusCode}" : detay;
                throw new CeviriHatasi($"Çeviri servisi hata döndürdü ({durumKodu}): {sebep}");
            }

            if (!kok.TryGetProperty("responseData", out var veriElem) || veriElem.ValueKind != JsonValueKind.Object)
                throw new CeviriHatasi("Çeviri servisinden beklenen veri alanı alınamadı.");

            string hamCeviri = veriElem.TryGetProperty("translatedText", out var ceviriElem) && ceviriElem.ValueKind == JsonValueKind.String
                ? ceviriElem.GetString() ?? string.Empty
                : string.Empty;

            string cevrilenMetin = WebUtility.HtmlDecode(hamCeviri).Trim();
            if (string.IsNullOrWhiteSpace(cevrilenMetin))
                throw new CeviriHatasi("Çeviri servisi bu metin için sonuç döndüremedi.");

            double eslesmeOrani = veriElem.TryGetProperty("match", out var eslesmeElem)
                ? GuvenliDoubleOku(eslesmeElem, 0.0)
                : 0.0;

            var alternatifler = AlternatifleriCikar(kok);

            return new CeviriSonucu(
                kaynakMetin,
                cevrilenMetin,
                kaynakDil,
                hedefDil,
                Math.Clamp(eslesmeOrani, 0.0, 1.0),
                alternatifler,
                DateTime.Now);
        }
        catch (CeviriHatasi)
        {
            throw;
        }
        catch (JsonException ex)
        {
            throw new CeviriHatasi("Çeviri servisinden beklenmeyen bir JSON yanıtı alındı.", agHatasiMi: false, ex);
        }
    }

    private static IReadOnlyList<AlternatifEslesme> AlternatifleriCikar(JsonElement kok)
    {
        if (!kok.TryGetProperty("matches", out var listeElem) || listeElem.ValueKind != JsonValueKind.Array)
            return Array.Empty<AlternatifEslesme>();

        var benzersiz = new Dictionary<string, AlternatifEslesme>(StringComparer.OrdinalIgnoreCase);

        foreach (var oge in listeElem.EnumerateArray())
        {
            if (oge.ValueKind != JsonValueKind.Object) continue;

            string ceviri = oge.TryGetProperty("translation", out var cElem) && cElem.ValueKind == JsonValueKind.String
                ? WebUtility.HtmlDecode(cElem.GetString() ?? string.Empty).Trim()
                : string.Empty;

            if (string.IsNullOrWhiteSpace(ceviri)) continue;

            string kaynak = oge.TryGetProperty("segment", out var sElem) && sElem.ValueKind == JsonValueKind.String
                ? WebUtility.HtmlDecode(sElem.GetString() ?? string.Empty).Trim()
                : string.Empty;

            double oran = oge.TryGetProperty("match", out var mElem)
                ? GuvenliDoubleOku(mElem, 0.0)
                : 0.0;

            string saglayici = oge.TryGetProperty("created-by", out var kElem) && kElem.ValueKind == JsonValueKind.String
                ? kElem.GetString() ?? "MyMemory"
                : "MyMemory";

            if (string.IsNullOrWhiteSpace(saglayici))
                saglayici = "MyMemory";

            var aday = new AlternatifEslesme(kaynak, ceviri, Math.Clamp(oran, 0.0, 1.0), saglayici);
            if (!benzersiz.TryGetValue(ceviri, out var mevcut) || aday.EslesmeOrani > mevcut.EslesmeOrani)
                benzersiz[ceviri] = aday;
        }

        return benzersiz.Values
            .OrderByDescending(a => a.EslesmeOrani)
            .Take(6)
            .ToList();
    }

    private static int GuvenliIntOku(JsonElement elem, int varsayilan) => elem.ValueKind switch
    {
        JsonValueKind.Number when elem.TryGetInt32(out int v) => v,
        JsonValueKind.Number when elem.TryGetDouble(out double d) => (int)d,
        JsonValueKind.String when int.TryParse(elem.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) => v,
        _ => varsayilan
    };

    private static double GuvenliDoubleOku(JsonElement elem, double varsayilan) => elem.ValueKind switch
    {
        JsonValueKind.Number when elem.TryGetDouble(out double d) => d,
        JsonValueKind.String when double.TryParse(elem.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double d) => d,
        _ => varsayilan
    };

    public void Dispose()
    {
        if (!_hariciHttpClient)
            _http.Dispose();
    }
}
