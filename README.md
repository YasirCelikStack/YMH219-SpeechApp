# Speech-to-Text ve Text-to-Speech Uygulaması

Nesne Tabanlı Programlama (YMH 219) dersi ek uygulama ödevi.
Windows'un konuşma API'leriyle ses ve metin arasında çift yönlü dönüşüm yapan bir Windows Forms uygulaması:
yazılan metni sesli okur, mikrofondan alınan konuşmayı metne çevirir.

## Kullanılan Teknolojiler
- C# / .NET 10, Windows Forms (hedef: `net10.0-windows10.0.19041.0`)
- **Metin okuma (TTS):** NuGet `System.Speech` (10.0.0) → `SpeechSynthesizer`
- **Konuşma tanıma (STT):** Windows 10/11 modern konuşma API'si `Windows.Media.SpeechRecognition`
  → `SpeechRecognizer`, `ContinuousRecognitionSession`, dikte (`SpeechRecognitionTopicConstraint`)

> İlk sürümde STT için `System.Speech`'in eski `SpeechRecognitionEngine` motoru kullanılmıştı; serbest konuşmada
> doğruluğu çok düşük olduğu için modern Windows motoruna geçildi.

## Özellikler
**Metinden Sese (TTS) sekmesi**
- Metin kutusundaki yazıyı okuma: **Oku**, **Duraklat / Devam Et**, **Durdur**, **Temizle**
- Okunan kelime metin içinde **sarı renkle işaretlenir**
- **Ses seçimi** (bilgisayarda yüklü sesler), **hız** (-10…+10) ve **ses düzeyi** (%0…100) ayarı *(isteğe bağlı)*
- Metni **.wav ses dosyası** olarak kaydetme

**Sesten Metne (STT) sekmesi**
- Konuşma tanıma dili seçimi (Türkçe destekleniyorsa otomatik seçilir, yoksa English (US))
- **Dinlemeyi Başlat / Durdur**, **Temizle**
- Mikrofondan alınan konuşma metin alanına aktarılır; konuşurken anlık tahmin ("Duyulan: ...") gösterilir
- Dinleme göstergesi ve ses kalitesi uyarıları (ör. "Ortam çok gürültülü", "Ses çok kısık")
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
| `SpeechToTextService` | `Windows.Media.SpeechRecognition.SpeechRecognizer`'ı sarar: dil listesi, async dinle/durdur; tanıma, tahmin, kalite uyarısı, hata olayları; Windows hata kodlarını anlaşılır mesajlara çevirir |
| `RecognizerOption` | Listede gösterilen tanıma dili |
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

### Konuşma tanıma için gereksinimler
1. **Konuşma tanıma destekli bir dil:** Ayarlar → Saat ve dil → Dil ve bölge → Dil ekle → **English (United States)** (konuşma tanıma ile).
2. **Çevrimiçi konuşma tanıma açık olmalı:** Ayarlar → Gizlilik ve güvenlik → **Konuşma** → "Çevrimiçi konuşma tanıma" → **Açık**.
3. **Mikrofon izni:** Ayarlar → Gizlilik ve güvenlik → **Mikrofon** → "Masaüstü uygulamalarının mikrofona erişmesine izin ver" → **Açık**.
4. **İnternet bağlantısı** (dikte Windows'un çevrimiçi servisiyle yapılır).

Bunlardan biri eksikse uygulama çökmez; hangi ayarın açılması gerektiğini mesajla söyler.
Uygulama sesi Windows'un **varsayılan mikrofonundan** alır (Ayarlar → Sistem → Ses → Giriş).

## Ekran Görüntüleri
![Metinden Sese](screenshots/tts.png)
![Sesten Metne](screenshots/stt.png)

## Bilinen Sınırlamalar / Geliştirme Notları
- Windows'un dikte servisi Türkçe'yi desteklemiyorsa STT İngilizce çalışır.
- Konuşma tanıma internet bağlantısı gerektirir; ses Microsoft'un çevrimiçi servisine gönderilir.
- TTS'de görünen sesler bilgisayarda yüklü SAPI seslerine bağlıdır; Türkçe ses yoksa Türkçe metin İngilizce aksanla okunur.
- Okuma ve dinleme aynı anda açılırsa mikrofon hoparlörden gelen sesi de algılayabilir.
- Uygulama yalnızca Windows'ta çalışır.

## Geliştiren
- Ad Soyad: Muhammet Yasir Çelik
- Öğrenci No: 250542010
