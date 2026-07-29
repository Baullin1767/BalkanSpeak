namespace BalkanSpeak.WordCards
{
    public sealed class AddWordResult
    {
        private AddWordResult(bool success, AddWordStatus status, string message, WordRecord word)
        {
            Success = success;
            Status = status;
            Message = message;
            Word = word;
        }

        public bool Success { get; }
        public AddWordStatus Status { get; }
        public string Message { get; }
        public WordRecord Word { get; }

        public static AddWordResult Succeeded(WordRecord word)
        {
            return new AddWordResult(true, AddWordStatus.Success, "Слово добавлено.", word);
        }

        public static AddWordResult Failed(AddWordStatus status, string message)
        {
            return new AddWordResult(false, status, message, null);
        }
    }
}
