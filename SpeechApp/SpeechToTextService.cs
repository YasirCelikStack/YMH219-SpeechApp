using Windows.Globalization;
using Windows.Media.SpeechRecognition;

namespace SpeechApp
{
    /// <summary>Kullanıcıya listede gösterilecek konuşma tanıma dili.</summary>
    public record RecognizerOption(string Id, string CultureName, string DisplayName)
    {
        public override string ToString() => $"{DisplayName} ({CultureName})";
    }

    /// <summary>
    /// Windows 10/11'in modern konuşma tanıma API'sini (Windows.Media.SpeechRecognition) sarar.
    /// Sürekli dikte (ContinuousRecognitionSession + Dictation konusu) kullanır.
    /// Bu motor eski System.Speech motoruna göre çok daha doğru sonuç verir;
    /// ancak Windows ayarlarında "Çevrimiçi konuşma tanıma" açık ve internet bağlantısı olmalıdır.
    /// Olaylar arka plan iş parçacığından gelir; form bunları arayüz iş parçacığına aktarmalıdır.
    /// </summary>
    public sealed class SpeechToTextService : IDisposable
    {
        // Windows'un bu durumlar için verdiği hata kodları
        private const int PrivacyPolicyNotAccepted = unchecked((int)0x80045509);
        private const int AccessDenied = unchecked((int)0x80070005);

        private SpeechRecognizer? _recognizer;
        private SpeechRecognizer? _stoppedRecognizer; // durdurulan motor; bir sonraki başlatmada bırakılır

        public bool IsListening => _recognizer != null;
        public string CurrentLanguage { get; private set; } = "";

        /// <summary>Bir cümle tanındı: (metin, güven 0..1).</summary>
        public event Action<string, float>? TextRecognized;

        /// <summary>Konuşma sürerken motorun o anki tahmini (henüz kesin değil).</summary>
        public event Action<string>? Hypothesis;

        /// <summary>Ses kalitesi uyarısı (çok gürültülü, çok sessiz vb.).</summary>
        public event Action<string>? QualityWarning;

        /// <summary>Dinleme sırasında hata oluştu (ör. internet koptu, mikrofon çıkarıldı).</summary>
        public event Action<string>? ErrorOccurred;

        /// <summary>Dinleme durdu.</summary>
        public event Action? ListeningStopped;

        /// <summary>Serbest dikte destekleyen diller. Hiç yoksa boş liste döner.</summary>
        public static List<RecognizerOption> GetRecognizers()
        {
            try
            {
                return SpeechRecognizer.SupportedTopicLanguages
                    .Select(l => new RecognizerOption(l.LanguageTag, l.LanguageTag, l.DisplayName))
                    .ToList();
            }
            catch (Exception)
            {
                return new List<RecognizerOption>();
            }
        }

        /// <summary>Seçilen dille mikrofonu dinlemeye başlar. Sorun varsa SpeechServiceException fırlatır.</summary>
        public async Task StartAsync(RecognizerOption option)
        {
            if (IsListening) return;

            _stoppedRecognizer?.Dispose();
            _stoppedRecognizer = null;

            SpeechRecognizer recognizer;
            try
            {
                recognizer = new SpeechRecognizer(new Language(option.Id));
            }
            catch (Exception ex)
            {
                throw new SpeechServiceException($"'{option}' dili için konuşma tanıma başlatılamadı.\n{ex.Message}", ex);
            }

            try
            {
                // Serbest konuşma (dikte) için hazır "konu" kısıtı
                recognizer.Constraints.Add(new SpeechRecognitionTopicConstraint(SpeechRecognitionScenario.Dictation, "dikte"));

                SpeechRecognitionCompilationResult compilation = await recognizer.CompileConstraintsAsync();
                if (compilation.Status != SpeechRecognitionResultStatus.Success)
                {
                    throw new SpeechServiceException($"Konuşma tanıma hazırlanamadı: {DescribeStatus(compilation.Status)}");
                }

                // Uzun sessizlikte kendiliğinden durmasın
                recognizer.ContinuousRecognitionSession.AutoStopSilenceTimeout = TimeSpan.FromMinutes(5);

                recognizer.ContinuousRecognitionSession.ResultGenerated += (s, e) =>
                {
                    if (e.Result.Status == SpeechRecognitionResultStatus.Success && e.Result.Text.Length > 0)
                    {
                        TextRecognized?.Invoke(e.Result.Text, (float)e.Result.RawConfidence);
                    }
                };
                recognizer.HypothesisGenerated += (s, e) => Hypothesis?.Invoke(e.Hypothesis.Text);
                recognizer.RecognitionQualityDegrading += (s, e) => QualityWarning?.Invoke(DescribeProblem(e.Problem));
                recognizer.ContinuousRecognitionSession.Completed += (s, e) => OnSessionCompleted(recognizer, e.Status);

                await recognizer.ContinuousRecognitionSession.StartAsync();
            }
            catch (SpeechServiceException)
            {
                recognizer.Dispose();
                throw;
            }
            catch (Exception ex)
            {
                recognizer.Dispose();
                throw Translate(ex);
            }

            _recognizer = recognizer;
            CurrentLanguage = option.ToString();
        }

        public async Task StopAsync()
        {
            if (_recognizer == null) return;

            SpeechRecognizer recognizer = _recognizer;
            _recognizer = null;

            try
            {
                await recognizer.ContinuousRecognitionSession.StopAsync();
            }
            catch (Exception)
            {
                // oturum zaten durmuş olabilir
            }

            _stoppedRecognizer = recognizer;
            ListeningStopped?.Invoke();
        }

        /// <summary>Oturum kendiliğinden bittiğinde (internet koptu, uzun sessizlik vb.) çağrılır.</summary>
        private void OnSessionCompleted(SpeechRecognizer recognizer, SpeechRecognitionResultStatus status)
        {
            if (recognizer != _recognizer) return; // kullanıcı zaten durdurdu

            if (status != SpeechRecognitionResultStatus.Success && status != SpeechRecognitionResultStatus.UserCanceled)
            {
                ErrorOccurred?.Invoke($"Dinleme durdu: {DescribeStatus(status)}");
            }

            _stoppedRecognizer = _recognizer;
            _recognizer = null;
            ListeningStopped?.Invoke();
        }

        /// <summary>Windows'un teknik hatalarını kullanıcının anlayacağı mesajlara çevirir.</summary>
        private static SpeechServiceException Translate(Exception ex)
        {
            if (ex.HResult == PrivacyPolicyNotAccepted)
            {
                return new SpeechServiceException(
                    "Çevrimiçi konuşma tanıma kapalı.\n\n" +
                    "Ayarlar > Gizlilik ve güvenlik > Konuşma > \"Çevrimiçi konuşma tanıma\" seçeneğini açın.", ex);
            }

            if (ex is UnauthorizedAccessException || ex.HResult == AccessDenied)
            {
                return new SpeechServiceException(
                    "Mikrofona erişim izni yok.\n\n" +
                    "Ayarlar > Gizlilik ve güvenlik > Mikrofon bölümünde \"Masaüstü uygulamalarının mikrofona erişmesine izin ver\" seçeneğini açın.", ex);
            }

            return new SpeechServiceException(
                "Konuşma tanıma başlatılamadı. Mikrofonun takılı olduğunu, internet bağlantısını ve " +
                "\"Çevrimiçi konuşma tanıma\" ayarını kontrol edin.\n\n" + ex.Message, ex);
        }

        private static string DescribeStatus(SpeechRecognitionResultStatus status) => status switch
        {
            SpeechRecognitionResultStatus.TimeoutExceeded => "uzun süre konuşma algılanmadı.",
            SpeechRecognitionResultStatus.AudioQualityFailure => "ses kalitesi çok düşük.",
            SpeechRecognitionResultStatus.MicrophoneUnavailable => "mikrofon kullanılamıyor.",
            SpeechRecognitionResultStatus.NetworkFailure => "internet bağlantısı yok (çevrimiçi tanıma için gerekli).",
            SpeechRecognitionResultStatus.TopicLanguageNotSupported => "bu dil serbest dikteyi desteklemiyor.",
            SpeechRecognitionResultStatus.PauseLimitExceeded => "duraklatma süresi aşıldı.",
            _ => status.ToString()
        };

        private static string DescribeProblem(SpeechRecognitionAudioProblem problem) => problem switch
        {
            SpeechRecognitionAudioProblem.TooNoisy => "Ortam çok gürültülü.",
            SpeechRecognitionAudioProblem.NoSignal => "Mikrofondan ses gelmiyor.",
            SpeechRecognitionAudioProblem.TooLoud => "Çok yüksek sesle konuşuyorsunuz.",
            SpeechRecognitionAudioProblem.TooQuiet => "Ses çok kısık, mikrofona yaklaşın.",
            SpeechRecognitionAudioProblem.TooFast => "Çok hızlı konuşuyorsunuz.",
            SpeechRecognitionAudioProblem.TooSlow => "Çok yavaş konuşuyorsunuz.",
            _ => ""
        };

        public void Dispose()
        {
            _recognizer?.Dispose();
            _recognizer = null;
            _stoppedRecognizer?.Dispose();
            _stoppedRecognizer = null;
        }
    }
}
