using System.Speech.Recognition;

namespace SpeechApp
{
    /// <summary>
    /// Komut modu: motor serbest konuşma yerine sadece önceden tanımlı cümleleri dinler.
    /// Olası cümle sayısı az olduğu için tanıma doğruluğu çok yüksektir (dikteye göre),
    /// internet gerekmez ve uygulamayı sesle yönetmek için idealdir.
    /// Ortak motor işleri SystemSpeechServiceBase'dedir; bu sınıf Choices dilbilgisi yükler.
    /// </summary>
    public sealed class CommandSpeechToTextService : SystemSpeechServiceBase
    {
        /// <summary>Bu değerin altındaki güvenle tanınan komutlar yok sayılır (yanlışlıkla tetiklenmesin).</summary>
        public const float MinimumConfidence = 0.55f;

        public override string EngineName => "Komut modu (çevrimdışı, yüksek doğruluk)";

        /// <summary>Şu anda dinlenen komutlar (motorun diline göre seçilir).</summary>
        public IReadOnlyList<VoiceCommand> Commands { get; private set; } = VoiceCommandSet.For("en-US");

        /// <summary>Komutlar Türkçe mi? (Komuta sesli cevap verirken hangi dilin kullanılacağını belirler.)</summary>
        public bool IsTurkish { get; private set; }

        /// <summary>Bir komut tanındı: (komut, güven 0..1).</summary>
        public event Action<VoiceCommand, float>? CommandRecognized;

        /// <summary>Seçilecek dile göre komut listesini önceden hazırlar (arayüzde göstermek için).</summary>
        public void PrepareCommands(string cultureName)
        {
            Commands = VoiceCommandSet.For(cultureName);
            IsTurkish = VoiceCommandSet.IsTurkish(cultureName);
        }

        protected override void LoadGrammars(SpeechRecognitionEngine engine, RecognizerInfo info)
        {
            PrepareCommands(info.Culture.Name);

            // Choices: "bunlardan biri" demek. GrammarBuilder'ın dili motorun diliyle aynı olmalı.
            var choices = new Choices(Commands.Select(c => c.Phrase).ToArray());
            var builder = new GrammarBuilder(choices) { Culture = info.Culture };
            engine.LoadGrammar(new Grammar(builder) { Name = "Komutlar" });
        }

        protected override void OnRecognized(string text, float confidence)
        {
            VoiceCommand? command = Commands.FirstOrDefault(c => string.Equals(c.Phrase, text, StringComparison.OrdinalIgnoreCase));

            if (command == null || confidence < MinimumConfidence)
            {
                RaiseHypothesis($"\"{text}\" duyuldu ama emin olunamadı (güven %{confidence * 100:0}). Tekrar söyleyin.");
                return;
            }

            RaiseTextRecognized(text, confidence); // tanıma listesinde de görünsün
            CommandRecognized?.Invoke(command, confidence);
        }

        protected override void OnRejected(string bestGuess)
        {
            RaiseHypothesis("Komut anlaşılamadı. Listedeki cümlelerden birini net söyleyin.");
        }
    }
}
