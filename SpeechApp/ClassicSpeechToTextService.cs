using System.Speech.Recognition;

namespace SpeechApp
{
    /// <summary>
    /// Klasik (çevrimdışı) motor: serbest konuşmayı (dikte) metne çevirir.
    /// Ortak motor işleri SystemSpeechServiceBase'dedir; bu sınıf sadece DictationGrammar yükler.
    /// Not: Eski SAPI dikte motorunun doğruluğu düşüktür; yüksek doğruluk için Komut modunu kullanın.
    /// </summary>
    public sealed class ClassicSpeechToTextService : SystemSpeechServiceBase
    {
        public override string EngineName => "Klasik (çevrimdışı serbest dikte)";

        protected override void LoadGrammars(SpeechRecognitionEngine engine, RecognizerInfo info)
        {
            try
            {
                engine.LoadGrammar(new DictationGrammar());
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or FormatException or System.Runtime.InteropServices.COMException)
            {
                throw new SpeechServiceException(
                    $"'{info.Culture.DisplayName}' motoru serbest konuşmayı (dikte) desteklemiyor. Başka bir dil seçin.", ex);
            }
        }
    }
}
