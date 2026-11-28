namespace SpeechApp
{
    /// <summary>Sesli komutla yapılabilecek işlemler.</summary>
    public enum VoiceAction
    {
        ReadText,
        StopReading,
        PauseReading,
        ClearText,
        Hello,
        WhatTime,
        Faster,
        Slower,
        Louder,
        Quieter,
        ShowReader,
        ShowListener,
        StopListening
    }

    /// <summary>Tek bir sesli komut: söylenecek cümle, yapılacak iş ve kullanıcıya gösterilecek açıklama.</summary>
    public sealed record VoiceCommand(string Phrase, VoiceAction Action, string Description)
    {
        public override string ToString() => $"\"{Phrase}\"  →  {Description}";
    }

    /// <summary>
    /// Dile göre komut listeleri. Konuşma tanıma motoru (SAPI) hangi dilde yüklüyse o dilin cümleleri kullanılır:
    /// Türkçe motor varsa Türkçe komutlar, yoksa İngilizce komutlar. Yeni komut eklemek için listeye bir satır yazmak yeterli.
    /// </summary>
    public static class VoiceCommandSet
    {
        private static readonly VoiceCommand[] English =
        {
            new("read text", VoiceAction.ReadText, "Metni sesli okur"),
            new("stop reading", VoiceAction.StopReading, "Okumayı durdurur"),
            new("pause reading", VoiceAction.PauseReading, "Okumayı duraklatır / devam ettirir"),
            new("clear text", VoiceAction.ClearText, "Okunacak metni temizler"),
            new("hello computer", VoiceAction.Hello, "Bilgisayar size cevap verir"),
            new("what time is it", VoiceAction.WhatTime, "Saati sesli söyler"),
            new("faster", VoiceAction.Faster, "Okuma hızını artırır"),
            new("slower", VoiceAction.Slower, "Okuma hızını azaltır"),
            new("louder", VoiceAction.Louder, "Sesi açar"),
            new("quieter", VoiceAction.Quieter, "Sesi kısar"),
            new("show reader", VoiceAction.ShowReader, "Metinden Sese bölümüne geçer"),
            new("show listener", VoiceAction.ShowListener, "Sesten Metne bölümüne geçer"),
            new("stop listening", VoiceAction.StopListening, "Dinlemeyi durdurur")
        };

        private static readonly VoiceCommand[] Turkish =
        {
            new("metni oku", VoiceAction.ReadText, "Metni sesli okur"),
            new("okumayı durdur", VoiceAction.StopReading, "Okumayı durdurur"),
            new("okumayı duraklat", VoiceAction.PauseReading, "Okumayı duraklatır / devam ettirir"),
            new("metni temizle", VoiceAction.ClearText, "Okunacak metni temizler"),
            new("merhaba bilgisayar", VoiceAction.Hello, "Bilgisayar size cevap verir"),
            new("saat kaç", VoiceAction.WhatTime, "Saati sesli söyler"),
            new("daha hızlı", VoiceAction.Faster, "Okuma hızını artırır"),
            new("daha yavaş", VoiceAction.Slower, "Okuma hızını azaltır"),
            new("sesi aç", VoiceAction.Louder, "Sesi açar"),
            new("sesi kıs", VoiceAction.Quieter, "Sesi kısar"),
            new("okuma bölümü", VoiceAction.ShowReader, "Metinden Sese bölümüne geçer"),
            new("dinleme bölümü", VoiceAction.ShowListener, "Sesten Metne bölümüne geçer"),
            new("dinlemeyi durdur", VoiceAction.StopListening, "Dinlemeyi durdurur")
        };

        /// <param name="cultureName">Ör. "tr-TR", "en-US".</param>
        public static IReadOnlyList<VoiceCommand> For(string cultureName) =>
            cultureName.StartsWith("tr", StringComparison.OrdinalIgnoreCase) ? Turkish : English;

        public static bool IsTurkish(string cultureName) => cultureName.StartsWith("tr", StringComparison.OrdinalIgnoreCase);
    }
}
