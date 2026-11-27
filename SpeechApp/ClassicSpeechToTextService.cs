using System.Speech.Recognition;

namespace SpeechApp
{
    /// <summary>
    /// Klasik (çevrimdışı) motor: System.Speech'in SpeechRecognitionEngine'ini sarar: mikrofondan sürekli dinler, tanınan cümleleri olayla bildirir.
    /// Serbest konuşma için DictationGrammar (dikte dilbilgisi) kullanılır.
    /// Olaylar arka plan iş parçacığından gelir; form bunları arayüz iş parçacığına aktarmalıdır.
    /// </summary>
    public sealed class ClassicSpeechToTextService : ISpeechToTextService
    {
        private SpeechRecognitionEngine? _engine;
        private SpeechRecognitionEngine? _stoppedEngine; // durdurulan motor; bir sonraki başlatmada bırakılır

        public string EngineName => "Klasik (System.Speech, çevrimdışı)";
        public bool IsListening => _engine != null;
        public string CurrentLanguage { get; private set; } = "";

        /// <summary>Bir cümle tanındı: (metin, güven 0..1).</summary>
        public event Action<string, float>? TextRecognized;

        /// <summary>Konuşma sürerken motorun o anki tahmini (henüz kesin değil).</summary>
        public event Action<string>? Hypothesis;

        /// <summary>Bu motor kalite uyarısı vermez; arayüz uyumu için var.</summary>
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
                engine.LoadGrammar(new DictationGrammar());
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or FormatException or System.Runtime.InteropServices.COMException)
            {
                engine.Dispose();
                throw new SpeechServiceException(
                    $"'{option}' motoru serbest konuşmayı (dikte) desteklemiyor. Başka bir dil seçin.", ex);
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

            engine.SpeechRecognized += (s, e) => TextRecognized?.Invoke(e.Result.Text, e.Result.Confidence);
            engine.SpeechHypothesized += (s, e) => Hypothesis?.Invoke(e.Result.Text);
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
