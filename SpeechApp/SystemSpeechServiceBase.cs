using System.Speech.Recognition;

namespace SpeechApp
{
    /// <summary>
    /// System.Speech (çevrimdışı SAPI) tabanlı konuşma tanıma motorlarının ortak atası.
    /// Motoru oluşturma, mikrofona bağlama, olayları yayınlama ve durdurma işleri burada bir kez yazılır.
    /// Alt sınıflar sadece hangi dilbilgisinin (grammar) yükleneceğini belirler (Template Method deseni):
    ///  - ClassicSpeechToTextService → serbest konuşma (DictationGrammar)
    ///  - CommandSpeechToTextService → sınırlı komut listesi (Choices)
    /// Olaylar arka plan iş parçacığından gelir; form bunları arayüz iş parçacığına aktarmalıdır.
    /// </summary>
    public abstract class SystemSpeechServiceBase : ISpeechToTextService
    {
        private SpeechRecognitionEngine? _engine;
        private SpeechRecognitionEngine? _stoppedEngine; // durdurulan motor; bir sonraki başlatmada bırakılır

        public abstract string EngineName { get; }
        public bool IsListening => _engine != null;
        public string CurrentLanguage { get; private set; } = "";

        /// <summary>Bir cümle tanındı: (metin, güven 0..1).</summary>
        public event Action<string, float>? TextRecognized;

        /// <summary>Konuşma sürerken motorun o anki tahmini (henüz kesin değil).</summary>
        public event Action<string>? Hypothesis;

        /// <summary>Bu motorlar ses kalitesi uyarısı vermez; arayüz uyumu için var.</summary>
        public event Action<string>? QualityWarning { add { } remove { } }

        /// <summary>Mikrofon ses seviyesi (0..100).</summary>
        public event Action<int>? AudioLevelChanged;

        /// <summary>Dinleme sırasında hata oluştu (ör. mikrofon çıkarıldı).</summary>
        public event Action<string>? ErrorOccurred;

        /// <summary>Dinleme durdu.</summary>
        public event Action? ListeningStopped;

        /// <summary>Bilgisayarda yüklü konuşma tanıma motorları. Hiç yoksa boş liste döner.</summary>
        public List<RecognizerOption> GetLanguages()
        {
            try
            {
                return SpeechRecognitionEngine.InstalledRecognizers()
                    .Select(r => new RecognizerOption(r.Id, r.Culture.Name, r.Culture.DisplayName))
                    .ToList();
            }
            catch (Exception ex) when (ex is InvalidOperationException or PlatformNotSupportedException or System.Runtime.InteropServices.COMException)
            {
                return new List<RecognizerOption>();
            }
        }

        /// <summary>Alt sınıf: motora kendi dilbilgisini yükler. Sorun varsa SpeechServiceException fırlatmalı.</summary>
        protected abstract void LoadGrammars(SpeechRecognitionEngine engine, RecognizerInfo info);

        /// <summary>
        /// Alt sınıf: tanınan sonucu nasıl yayınlayacağına karar verir.
        /// Varsayılan: her sonucu olduğu gibi TextRecognized ile bildir.
        /// </summary>
        protected virtual void OnRecognized(string text, float confidence) => RaiseTextRecognized(text, confidence);

        /// <summary>Alt sınıf: motor sonucu reddettiğinde (anlaşılmadı) ne yapılacağı. Varsayılan: hiçbir şey.</summary>
        protected virtual void OnRejected(string bestGuess) { }

        protected void RaiseTextRecognized(string text, float confidence) => TextRecognized?.Invoke(text, confidence);
        protected void RaiseHypothesis(string text) => Hypothesis?.Invoke(text);

        /// <summary>Seçilen motorla mikrofonu dinlemeye başlar. Sorun varsa SpeechServiceException fırlatır.</summary>
        public Task StartAsync(RecognizerOption option)
        {
            if (IsListening) return Task.CompletedTask;

            _stoppedEngine?.Dispose();
            _stoppedEngine = null;

            RecognizerInfo info = SpeechRecognitionEngine.InstalledRecognizers().FirstOrDefault(r => r.Id == option.Id)
                ?? throw new SpeechServiceException("Seçilen konuşma tanıma motoru artık bulunamıyor.");

            var engine = new SpeechRecognitionEngine(info);

            try
            {
                LoadGrammars(engine, info); // ← alt sınıfın işi
            }
            catch (SpeechServiceException)
            {
                engine.Dispose();
                throw;
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or FormatException or System.Runtime.InteropServices.COMException)
            {
                engine.Dispose();
                throw new SpeechServiceException($"'{option}' motoru bu modu desteklemiyor. Başka bir dil seçin.", ex);
            }

            try
            {
                engine.SetInputToDefaultAudioDevice();
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
            {
                engine.Dispose();
                throw new SpeechServiceException(
                    "Mikrofon bulunamadı veya erişilemiyor.\n" +
                    "Mikrofonun takılı olduğunu ve Ayarlar > Gizlilik > Mikrofon bölümünde masaüstü uygulamalarına izin verildiğini kontrol edin.", ex);
            }

            engine.SpeechRecognized += (s, e) => OnRecognized(e.Result.Text, e.Result.Confidence);
            engine.SpeechHypothesized += (s, e) => Hypothesis?.Invoke(e.Result.Text);
            engine.SpeechRecognitionRejected += (s, e) => OnRejected(e.Result?.Text ?? "");
            engine.AudioLevelUpdated += (s, e) => AudioLevelChanged?.Invoke(e.AudioLevel);
            engine.RecognizeCompleted += Engine_RecognizeCompleted;

            engine.RecognizeAsync(RecognizeMode.Multiple); // Multiple: tek cümleden sonra durma, dinlemeye devam et

            _engine = engine;
            CurrentLanguage = option.ToString();
            return Task.CompletedTask;
        }

        public Task StopAsync()
        {
            if (_engine == null) return Task.CompletedTask;

            SpeechRecognitionEngine engine = _engine;
            _engine = null;

            try
            {
                engine.RecognizeAsyncCancel();
            }
            catch (InvalidOperationException)
            {
                // zaten durmuş
            }

            _stoppedEngine = engine;
            ListeningStopped?.Invoke();
            return Task.CompletedTask;
        }

        private void Engine_RecognizeCompleted(object? sender, RecognizeCompletedEventArgs e)
        {
            if (e.Error != null)
            {
                ErrorOccurred?.Invoke($"Konuşma tanıma hatası: {e.Error.Message}");
            }

            // Motor kendiliğinden durduysa (hata, mikrofon çıkarıldı vb.) durumu güncelle
            if (sender == _engine)
            {
                _stoppedEngine = _engine;
                _engine = null;
                ListeningStopped?.Invoke();
            }
        }

        public void Dispose()
        {
            StopAsync();
            _stoppedEngine?.Dispose();
            _stoppedEngine = null;
        }
    }
}
