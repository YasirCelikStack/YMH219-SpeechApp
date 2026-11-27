using System.Speech.Synthesis;

namespace SpeechApp
{
    /// <summary>Metin okuma (Text-to-Speech) servisinin durumu.</summary>
    public enum TtsState
    {
        Ready,     // hazır, okumuyor
        Speaking,  // okuyor
        Paused     // duraklatıldı
    }

    /// <summary>
    /// SpeechSynthesizer'ı sarar: oku, duraklat/devam, durdur, ses/hız seçimi, WAV'a kaydet.
    /// Form, SAPI ayrıntılarını bilmeden bu sınıfı kullanır.
    /// </summary>
    public sealed class TextToSpeechService : IDisposable
    {
        private readonly SpeechSynthesizer _synthesizer = new();

        public TtsState State { get; private set; } = TtsState.Ready;

        /// <summary>Okuma durumu değişti (başladı, duraklatıldı, bitti...).</summary>
        public event Action<TtsState>? StateChanged;

        /// <summary>Şu an okunan kelime: (metindeki başlangıç konumu, uzunluk).</summary>
        public event Action<int, int>? WordSpoken;

        public TextToSpeechService()
        {
            _synthesizer.SetOutputToDefaultAudioDevice();

            _synthesizer.StateChanged += (s, e) =>
            {
                State = e.State switch
                {
                    SynthesizerState.Speaking => TtsState.Speaking,
                    SynthesizerState.Paused => TtsState.Paused,
                    _ => TtsState.Ready
                };
                StateChanged?.Invoke(State);
            };

            _synthesizer.SpeakProgress += (s, e) => WordSpoken?.Invoke(e.CharacterPosition, e.CharacterCount);
        }

        /// <summary>Bilgisayarda yüklü ve etkin seslerin adları.</summary>
        public List<string> GetVoiceNames()
        {
            return _synthesizer.GetInstalledVoices()
                               .Where(v => v.Enabled)
                               .Select(v => v.VoiceInfo.Name)
                               .ToList();
        }

        public string CurrentVoiceName => _synthesizer.Voice.Name;

        public void SelectVoice(string voiceName) => _synthesizer.SelectVoice(voiceName);

        /// <summary>Okuma hızı: -10 (en yavaş) ile 10 (en hızlı) arası.</summary>
        public int Rate
        {
            get => _synthesizer.Rate;
            set => _synthesizer.Rate = Math.Clamp(value, -10, 10);
        }

        /// <summary>Ses düzeyi: 0 ile 100 arası.</summary>
        public int Volume
        {
            get => _synthesizer.Volume;
            set => _synthesizer.Volume = Math.Clamp(value, 0, 100);
        }

        /// <summary>Metni arka planda (asenkron) okumaya başlar. Önceki okuma varsa iptal edilir.</summary>
        public void Speak(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("Okunacak metin boş.");
            }

            Stop();
            _synthesizer.SpeakAsync(text);
        }

        public void Pause()
        {
            if (State == TtsState.Speaking) _synthesizer.Pause();
        }

        public void Resume()
        {
            if (State == TtsState.Paused) _synthesizer.Resume();
        }

        public void Stop()
        {
            // Duraklatılmış okuma iptal edilmeden önce devam ettirilmeli, yoksa takılı kalabilir.
            if (State == TtsState.Paused) _synthesizer.Resume();
            _synthesizer.SpeakAsyncCancelAll();
        }

        /// <summary>Metni hoparlör yerine bir .wav dosyasına okur (isteğe bağlı özellik).</summary>
        public void SaveToWave(string text, string filePath)
        {
            if (State != TtsState.Ready)
            {
                throw new InvalidOperationException("Okuma devam ederken dosyaya kaydedilemez. Önce durdurun.");
            }

            _synthesizer.SetOutputToWaveFile(filePath);
            try
            {
                _synthesizer.Speak(text); // dosyaya yazarken senkron (beklemeli) okuma
            }
            finally
            {
                _synthesizer.SetOutputToDefaultAudioDevice(); // çıkışı tekrar hoparlöre al
            }
        }

        public void Dispose()
        {
            try { Stop(); } catch (InvalidOperationException) { }
            _synthesizer.Dispose();
        }
    }
}
