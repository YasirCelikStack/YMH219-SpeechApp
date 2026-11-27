namespace SpeechApp
{
    /// <summary>
    /// Mikrofon, konuşma motoru veya ses aygıtı kullanılamadığında fırlatılır.
    /// Mesajı doğrudan kullanıcıya gösterilecek şekilde (anlaşılır Türkçe) yazılır.
    /// </summary>
    public class SpeechServiceException : Exception
    {
        public SpeechServiceException(string message) : base(message) { }
        public SpeechServiceException(string message, Exception inner) : base(message, inner) { }
    }
}
