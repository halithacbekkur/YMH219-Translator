using System.Globalization;
using System.Speech.Synthesis;

namespace YMH219_Translator;

/// <summary>
/// System.Speech kullanarak metinleri sesli okur.
/// Ses donanımı veya ilgili dil paketi yoksa uygulamanın çökmesini önler.
/// </summary>
public sealed class SesliOkuyucu : IDisposable
{
    private SpeechSynthesizer? _sentezleyici;
    private readonly string? _baslatmaHatasi;

    public bool OkuyorMu => _sentezleyici?.State == SynthesizerState.Speaking;

    public event EventHandler? OkumaTamamlandi;

    public SesliOkuyucu()
    {
        try
        {
            _sentezleyici = new SpeechSynthesizer();
            _sentezleyici.SetOutputToDefaultAudioDevice();
            _sentezleyici.SpeakCompleted += (_, _) => OkumaTamamlandi?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _baslatmaHatasi = ex.Message;
            _sentezleyici?.Dispose();
            _sentezleyici = null;
        }
    }

    /// <summary>
    /// Verilen metni seçilen kültür koduna uygun sesle okur.
    /// İlgili dil sesi Windows'ta kurulu değilse varsayılan sese geçip bilgi notu döndürür.
    /// </summary>
    public string Oku(string metin, string kulturKodu)
    {
        if (string.IsNullOrWhiteSpace(metin))
            throw new CeviriHatasi("Sesli okunacak metin bulunamadı.");

        if (_sentezleyici is null)
            throw new CeviriHatasi($"Ses sentezleyici başlatılamadı: {_baslatmaHatasi ?? "Ses aygıtı bulunamadı."}");

        try
        {
            _sentezleyici.SpeakAsyncCancelAll();

            var sesler = _sentezleyici.GetInstalledVoices()
                .Where(v => v.Enabled && v.VoiceInfo?.Culture != null && !string.IsNullOrEmpty(v.VoiceInfo.Name))
                .Select(v => v.VoiceInfo!)
                .ToList();

            if (sesler.Count == 0)
                throw new CeviriHatasi("Sistemde kullanılabilir bir TTS (metin okuma) sesi bulunamadı.");

            string ikiHarf = kulturKodu.Split('-')[0];
            var uygunSes = sesler.FirstOrDefault(v => string.Equals(v.Culture!.Name, kulturKodu, StringComparison.OrdinalIgnoreCase))
                        ?? sesler.FirstOrDefault(v => string.Equals(v.Culture!.TwoLetterISOLanguageName, ikiHarf, StringComparison.OrdinalIgnoreCase));

            string bilgiNotu;
            if (uygunSes != null)
            {
                _sentezleyici.SelectVoice(uygunSes.Name!);
                bilgiNotu = $"Sesli okunuyor ({uygunSes.Culture!.DisplayName})…";
            }
            else
            {
                _sentezleyici.SelectVoice(sesler[0].Name!);
                bilgiNotu = $"'{kulturKodu}' sesi kurulu değil; varsayılan ses ({sesler[0].Culture!.Name}) ile okunuyor.";
            }

            _sentezleyici.SpeakAsync(metin);
            return bilgiNotu;
        }
        catch (CeviriHatasi)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new CeviriHatasi($"Sesli okuma başlatılamadı: {ex.Message}", agHatasiMi: false, ex);
        }
    }

    public void Durdur()
    {
        try
        {
            _sentezleyici?.SpeakAsyncCancelAll();
        }
        catch
        {
            // Durdurma sırasında oluşabilecek aygıt hataları yok sayılır.
        }
    }

    public void Dispose()
    {
        if (_sentezleyici is null) return;
        try { _sentezleyici.SpeakAsyncCancelAll(); } catch { }
        _sentezleyici.Dispose();
        _sentezleyici = null;
    }
}
