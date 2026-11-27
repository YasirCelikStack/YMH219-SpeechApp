namespace SpeechApp
{
    /// <summary>Tanınan tek bir cümle: ne zaman, ne söylendi, motor ne kadar emin.</summary>
    public record TranscriptEntry(DateTime Time, string Text, float Confidence)
    {
        public override string ToString() => $"[{Time:HH:mm:ss}] {Text}  (%{Confidence * 100:0})";
    }
}
