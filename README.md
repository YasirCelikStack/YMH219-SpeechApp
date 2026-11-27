# Speech-to-Text ve Text-to-Speech Uygulaması

Nesne Tabanlı Programlama (YMH 219) dersi ek uygulama ödevi.
Windows Speech API (`System.Speech`) ile ses ve metin arasında çift yönlü dönüşüm yapan bir Windows Forms uygulaması:
yazılan metni sesli okur, mikrofondan alınan konuşmayı metne çevirir.

## Kullanılan Teknolojiler
- C# / .NET 10, Windows Forms
- NuGet: `System.Speech` (10.0.0)
  - `SpeechSynthesizer` → metin okuma (TTS)
  - `SpeechRecognitionEngine` + `DictationGrammar` → konuşma tanıma (STT)

## Özellikler
**Metinden Sese (TTS) sekmesi**
- Metin kutusundaki yazıyı okuma: **Oku**, **Duraklat / Devam Et**, **Durdur**, **Temizle**
- Okunan kelime metin içinde **sarı renkle işaretlenir**
- **Ses seçimi** (bilgisayarda yüklü sesler), **hız** (-10…+10) ve **ses düzeyi** (%0…100) ayarı *(isteğe bağlı)*
- Metni **.wav ses dosyası** olarak kaydetme

**Sesten Metne (STT) sekmesi**
- Konuşma tanıma dili/motoru seçimi (Türkçe yüklüyse otomatik seçilir, yoksa English (US))
- **Dinlemeyi Başlat / Durdur**, **Temizle**
- Mikrofondan alınan konuşma metin alanına aktarılır; konuşurken anlık tahmin ("Duyulan: ...") gösterilir
- Mikrofon **ses seviyesi göstergesi**
- Tanınan cümleler **zaman damgası ve güven yüzdesiyle** listelenir *(isteğe bağlı)*
- Dönüştürülen metni **.txt dosyasına kaydetme** *(isteğe bağlı)*

**Ortak**
- Alttaki durum çubuğu **hangi işlemin aktif olduğunu** gösterir (okuma / duraklatıldı / dinleme)
- Mikrofon, ses aygıtı veya konuşma tanıma motoru yoksa uygulama çökmez, **anlaşılır hata mesajı** verir

## Sınıf Yapısı
| Sınıf | Görevi |
|---|---|
| `TextToSpeechService` | `SpeechSynthesizer`'ı sarar: oku, duraklat, devam, durdur, ses/hız/düzey, WAV kaydı; durum ve kelime olayları |
| `TtsState` | Okuma durumu: `Ready`, `Speaking`, `Paused` |
| `SpeechToTextService` | `SpeechRecognitionEngine`'i sarar: motor listesi, dinle/durdur; tanıma, tahmin, ses seviyesi, hata olayları |
| `RecognizerOption` | Listede gösterilen tanıma motoru (dil) |
| `TranscriptEntry` | Tanınan tek cümle: zaman, metin, güven |
| `SpeechServiceException` | Mikrofon/motor sorunlarında kullanıcıya gösterilecek anlaşılır hata |
| `MainForm` | İki sekmeli arayüz ve olayların bağlanması |

## Kurulum ve Çalıştırma
1. Depoyu klonlayın:
   ```
   git clone https://github.com/YasirCelikStack/YMH219-SpeechApp.git
   ```
2. `YMH219-SpeechApp.slnx` dosyasını Visual Studio 2026 ile açın (.NET 10 SDK gerekir).
3. `F5` ile çalıştırın.

### Konuşma tanıma için gereksinim
`System.Speech` Windows'un klasik konuşma tanıma motorlarını kullanır. Bu motorlar **Türkçe'yi desteklemez**;
İngilizce gibi desteklenen bir dil yüklü olmalıdır:
- **Ayarlar → Saat ve dil → Dil ve bölge → Dil ekle → English (United States)** → "Konuşma tanıma" seçeneğiyle yükleyin.
- **Ayarlar → Gizlilik ve güvenlik → Mikrofon** bölümünde masaüstü uygulamalarının mikrofona erişimine izin verin.

Hiç motor yüklü değilse uygulama STT sekmesinde bunu belirtir ve dinlemeyi başlatmaz.

## Ekran Görüntüleri
![Metinden Sese](screenshots/tts.png)
![Sesten Metne](screenshots/stt.png)

## Bilinen Sınırlamalar / Geliştirme Notları
- Klasik Windows konuşma tanıma motorları Türkçe'yi desteklemediği için STT İngilizce çalışır.
- TTS'de görünen sesler bilgisayarda yüklü SAPI seslerine bağlıdır; Türkçe ses yoksa Türkçe metin İngilizce aksanla okunur.
- Okuma ve dinleme aynı anda açılırsa mikrofon hoparlörden gelen sesi de algılayabilir.
- Uygulama yalnızca Windows'ta çalışır.

## Geliştiren
- Ad Soyad: Muhammet Yasir Çelik
- Öğrenci No: 250542010
