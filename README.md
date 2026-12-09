# YMH219 - Çok Dilli Sözlük ve Çeviri Uygulaması (API)

**Halid Hacbekkur — 250541608**  
YMH219 Nesne Tabanlı Programlama Dersi — Ek Uygulama Ödevi

---

## 📋 Proje Açıklaması

Dış bir web çeviri servisine (API) asenkron olarak bağlanarak kullanıcının girdiği kelime veya cümleleri seçilen hedef dile çeviren bir Windows Forms masaüstü uygulamasıdır.
`HttpClient` ve `async/await` kullanılarak istekler arayüz iş parçacığını (UI thread) bloklamadan yürütülür; servisten dönen JSON yanıtı `System.Text.Json` ile çözümlenir ve hem ana çeviri hem de sözlük/alternatif eşleşmeler kullanıcıya sunulur.

---

## 🛠 Kullanılan Teknolojiler ve API Seçimi

- **Platform / Dil:** C# / .NET 10 (`net10.0-windows`) — Windows Forms
- **Ağ ve JSON:** `System.Net.Http.HttpClient`, `System.Text.Json` (.NET 10 yerleşik)
- **IDE / Araçlar:** Visual Studio / `dotnet` CLI

### NuGet Paketleri

| Paket | Versiyon | Görevi |
|-------|----------|--------|
| System.Speech | 11.0.0 | Kaynak ve çevrilen metni sesli okuma (`SpeechSynthesizer`) |

### API Seçimi: MyMemory Translation API
- **Servis:** [MyMemory Translation API](https://api.mymemory.translated.net/get) (`https://api.mymemory.translated.net/get?q=...&langpair=tr|en`)
- **Neden tercih edildi?** Tamamen **ücretsizdir ve API anahtarı gerektirmez**; bu sayede kaynak kod içine gizli anahtar gömme riski olmadan doğrudan çalıştırılabilir. Ayrıca yalnızca ana çeviriyi (`responseData.translatedText`) değil, eşleşme oranını (`match`) ve alternatif sözlük/çeviri kayıtlarını (`matches[]`) da JSON olarak döndürür.

---

## ✨ Uygulamanın Temel Özellikleri

### Asgari Gereksinimler
- 🌐 **Çok Dilli Çeviri (12 Dil)** — Türkçe, İngilizce, Almanca, Fransızca, İspanyolca, İtalyanca, Arapça, Rusça, Japonca, Korece, Portekizce ve Çince arasında çeviri
- ⚡ **Asenkron API İsteği (`async/await`)** — İstek sürerken arayüz donmaz, ilerleme çubuğu çalışır ve istenirse **İptal** (`CancellationToken`) edilebilir
- 🧱 **Kapsüllenmiş Servis Katmanı (`CeviriServisi`)** — Tüm HTTP çağrıları, zaman aşımı, girdi doğrulama ve JSON çözümleme ayrı bir sınıfta toplanmıştır
- 🛡 **Ağ ve Servis Hata Yönetimi** — Çevrimdışı kalındığında, zaman aşımında veya geçersiz JSON/HTTP cevabında uygulama kapanmaz; üstte satır içi uyarı şeridi ve durum çubuğunda anlaşılır hata mesajı gösterilir

### İsteğe Bağlı Geliştirmeler
- 📖 **Sözlük / Alternatif Eşleşmeler** — API'nin `matches` dizisindeki alternatif çeviriler, uyum yüzdeleri ve kaynakları listelenir; bir satıra tıklanınca çeviri kutusuna aktarılır
- 🕘 **Çeviri Geçmişi** — Yapılan tüm çeviriler listelenir; geçmiş satırına tıklanınca ilgili dil çifti, metin ve alternatifler geri yüklenir
- 💾 **Geçmişi Dosyaya Kaydetme** — Geçmiş kayıtları **CSV** (Türkçe Excel uyumlu UTF-8 BOM + `;`), **TXT** veya **JSON** formatında dışa aktarılabilir
- 🧭 **Hazır Dil Menüsü (`Hızlı Diller`) ve Dil Değiştirme (`⇄`)** — Sık kullanılan dil çiftleri (`TR → EN`, `EN → TR`, `TR → DE`, `TR → FR` vb.) üst menüden tek tıkla seçilir
- 🔊 **Sesli Okutma (`SesliOkuyucu`)** — Kaynak veya çevrilen metin Windows `SpeechSynthesizer` ile sesli okunur (ilgili dil sesi kurulu değilse varsayılan sese güvenli geçiş yapılır)

---

## 📸 Ekran Görüntüleri

### Ana Ekran ve Çeviri Sonucu (TR → EN)
![Ana Ekran ve Çeviri](screenshots/01_ana_ekran_ceviri.png)

### Çoklu Dil Çevirileri ve Çeviri Geçmişi
![Çoklu Dil ve Geçmiş](screenshots/02_gecmis_ve_coklu_dil.png)

### Çevrimdışı / Ağ Hatası Yönetimi
![Çevrimdışı Hata Mesajı](screenshots/03_cevrimdisi_hata.png)

---

## 🔧 Kurulum ve Çalıştırma

### Gereksinimler
- .NET 10 SDK (`net10.0-windows`, x64)
- Windows 10 / 11
- Aktif internet bağlantısı (çevrimdışı durumda uygulama açılır ve hata yönetimi devreye girer)

### Komut Satırı ile Derleme ve Çalıştırma
```bash
git clone https://github.com/halithacbekkur/YMH219-Translator.git
cd YMH219-Translator
dotnet restore
dotnet build -c Release
dotnet run -c Release
```
Visual Studio ile: `YMH219-Translator.csproj` dosyasını açıp **F5** ile çalıştırabilirsiniz.

---

## 🏗 Mimari

| Dosya | Açıklama |
|-------|----------|
| `Program.cs` | Uygulama giriş noktası ve genel yakalanmamış hata yakalayıcı (`Application.ThreadException`) |
| `Form1.cs` | Ana Windows Form arayüzü, menü, asenkron olay akışı, satır içi hata banner'ı |
| `Form1.Designer.cs` | Form partial sınıfı (kaynak ve token temizliği) |
| `CeviriServisi.cs` | `HttpClient` ve `System.Text.Json` tabanlı MyMemory API istemcisi |
| `Modeller.cs` | `DilSecenegi`, `DilListesi`, `AlternatifEslesme`, `CeviriSonucu`, `CeviriHatasi` |
| `GecmisYoneticisi.cs` | Çeviri geçmişi yönetimi ve CSV / TXT / JSON dışa aktarımı |
| `SesliOkuyucu.cs` | `System.Speech` tabanlı sesli okuma sarmalayıcısı |

### Sınıf Diyagramı

```
Form1 (Windows Form)
 ├── CeviriServisi      →  HttpClient + System.Text.Json (MyMemory API)
 │      └── Modeller    →  DilSecenegi, DilListesi, CeviriSonucu, CeviriHatasi
 ├── GecmisYoneticisi   →  CSV / TXT / JSON dışa aktarım
 └── SesliOkuyucu       →  System.Speech.Synthesis.SpeechSynthesizer
```

### Hata Yönetimi

| Durum | Davranış |
|-------|----------|
| Boş metin, 500 karakter aşımı veya aynı dil çifti | API isteği atılmadan `CeviriHatasi` üretilir ve kullanıcı uyarılır |
| İnternet bağlantısı yok (`HttpRequestException`) | Uygulama kapanmaz; üstte kırmızı uyarı şeridinde çevrimdışı mesajı gösterilir |
| Bağlantı zaman aşımı (`TaskCanceledException`) | 15 saniye sonunda ağ zaman aşımı mesajı verilir |
| Kullanıcı iptali (`CancellationToken`) | `İptal` butonuyla devam eden istek durdurulur, durum çubuğu güncellenir |
| HTTP / JSON / Kota hatası | `responseStatus`, `quotaFinished` ve `responseDetails` okunup anlaşılır Türkçe mesaja çevrilir |
| Eksik TTS dil paketi veya ses aygıtı hatası | Çökme olmadan varsayılan sese düşülür veya uyarı gösterilir |

---

## ⚠ Bilinen Sınırlamalar / Geliştirme Notları

- MyMemory API tek istekte en fazla **500 karakter** kabul eder ve anonim kullanımda günlük ücretsiz istek kotası uygular (`appsettings.local.json` ile ileride isteğe bağlı API anahtarı veya e-posta parametresi eklenebilir).
- Uygulama çevrimiçi çeviri yaptığı için aktif internet bağlantısı gerektirir.
- Sesli okuma (`System.Speech`) yalnızca Windows üzerinde o dilin TTS ses paketi kuruluysa ilgili aksanla okur; kurulu değilse sistemdeki varsayılan sese geri düşer ve bilgi notu gösterir.
- İleride geçmişin uygulama açılışında otomatik yüklenmesi veya alternatif çeviri API'leri (LibreTranslate / DeepL) arasında seçim yapılabilmesi eklenebilir.

---

## 👤 Öğrenci Bilgileri

| | |
|---|---|
| **Ad Soyad** | Halid Hacbekkur |
| **Öğrenci No** | 250541608 |
| **Ders** | YMH219 — Nesne Tabanlı Programlama |
