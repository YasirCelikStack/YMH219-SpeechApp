namespace SpeechApp
{
    /// <summary>Kullanıcıya listede gösterilecek konuşma tanıma dili.</summary>
    public record RecognizerOption(string Id, string CultureName, string DisplayName)
    {
        public override string ToString() => $"{DisplayName} ({CultureName})";
    }

    /// <summary>
    /// Konuşma tanıma motorlarının ortak arayüzü.
    /// Form sadece bu arayüzü bilir; hangi motorun kullanıldığı çalışma anında seçilir (polymorphism).
    ///  - ModernSpeechToTextService : Windows 10/11 çevrimiçi dikte (daha doğru, internet ister)
    ///  - ClassicSpeechToTextService: System.Speech çevrimdışı serbest dikte (internet istemez, doğruluğu düşük)
    ///  - CommandSpeechToTextService: System.Speech çevrimdışı komut modu (sınırlı cümle, doğruluğu yüksek)
    /// </summary>
    public interface ISpeechToTextService : IDisposable
    {
        /// <summary>Listede gösterilecek motor adı.</summary>
        string EngineName { get; }

        bool IsListening { get; }
        string CurrentLanguage { get; }

        /// <summary>Bu motorun desteklediği diller. Hiç yoksa boş liste.</summary>
        List<RecognizerOption> GetLanguages();

        /// <summary>Dinlemeye başlar. Sorun varsa SpeechServiceException fırlatır.</summary>
        Task StartAsync(RecognizerOption option);

        Task StopAsync();

        /// <summary>Bir cümle tanındı: (metin, güven 0..1).</summary>
        event Action<string, float>? TextRecognized;

        /// <summary>Konuşma sürerken anlık tahmin.</summary>
        event Action<string>? Hypothesis;

        /// <summary>Ses kalitesi uyarısı (sadece modern motor).</summary>
        event Action<string>? QualityWarning;

        /// <summary>Mikrofon ses seviyesi 0..100 (sadece System.Speech motorları).</summary>
        event Action<int>? AudioLevelChanged;

        event Action<string>? ErrorOccurred;
        event Action? ListeningStopped;
    }
}
