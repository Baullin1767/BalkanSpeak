using System;
using System.Collections.Generic;

namespace BalkanSpeak.WordCards
{
    public sealed class WordDeckService
    {
        private readonly UserWordStorage userWordStorage;
        private readonly List<WordRecord> seedWords;
        private readonly List<WordRecord> userWords;
        private readonly List<WordRecord> mergedWords;

        public WordDeckService(IList<WordRecord> seedWords, UserWordStorage userWordStorage)
        {
            this.userWordStorage = userWordStorage;
            this.seedWords = seedWords == null ? new List<WordRecord>() : new List<WordRecord>(seedWords);
            this.userWords = userWordStorage == null ? new List<WordRecord>() : userWordStorage.Load();
            mergedWords = new List<WordRecord>();

            RebuildMergedWords();
        }

        public IReadOnlyList<WordRecord> Words => mergedWords;

        public AddWordResult AddUserWord(string serbian, string russian)
        {
            string normalizedSerbian = (serbian ?? string.Empty).Trim();
            string normalizedRussian = (russian ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(normalizedSerbian))
            {
                return AddWordResult.Failed(AddWordStatus.SerbianRequired, "Serbian word is required.");
            }

            if (string.IsNullOrWhiteSpace(normalizedRussian))
            {
                return AddWordResult.Failed(AddWordStatus.RussianRequired, "Russian translation is required.");
            }

            if (ContainsSerbianWord(normalizedSerbian))
            {
                return AddWordResult.Failed(AddWordStatus.DuplicateSerbian, $"Word '{normalizedSerbian}' already exists.");
            }

            WordRecord newWord = new WordRecord(Guid.NewGuid().ToString("N"), normalizedSerbian, normalizedRussian, WordSource.User);
            userWords.Add(newWord);
            mergedWords.Add(newWord);

            if (userWordStorage != null && !userWordStorage.Save(userWords))
            {
                userWords.RemoveAt(userWords.Count - 1);
                mergedWords.RemoveAt(mergedWords.Count - 1);
                return AddWordResult.Failed(AddWordStatus.SaveFailed, "Word was added in memory but could not be saved to disk.");
            }

            return AddWordResult.Succeeded(newWord);
        }

        private void RebuildMergedWords()
        {
            mergedWords.Clear();
            AppendUnique(seedWords);
            AppendUnique(userWords);
        }

        private void AppendUnique(IList<WordRecord> sourceWords)
        {
            if (sourceWords == null)
            {
                return;
            }

            for (int i = 0; i < sourceWords.Count; i++)
            {
                WordRecord sourceWord = sourceWords[i];
                if (sourceWord == null || !sourceWord.IsValid())
                {
                    continue;
                }

                if (ContainsSerbianWord(sourceWord.Serbian))
                {
                    continue;
                }

                mergedWords.Add(sourceWord);
            }
        }

        private bool ContainsSerbianWord(string serbian)
        {
            string normalized = (serbian ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(normalized))
            {
                return false;
            }

            for (int i = 0; i < mergedWords.Count; i++)
            {
                WordRecord existing = mergedWords[i];
                if (existing == null)
                {
                    continue;
                }

                if (string.Equals(existing.Serbian, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
