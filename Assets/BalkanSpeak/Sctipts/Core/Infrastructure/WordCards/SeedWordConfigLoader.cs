using System;
using System.Collections.Generic;
using UnityEngine;
using BalkanSpeak.Archive;

namespace BalkanSpeak.WordCards
{
    public sealed class SeedWordConfigLoader
    {
        private readonly string resourcePath;

        public SeedWordConfigLoader(string resourcePath)
        {
            this.resourcePath = string.IsNullOrWhiteSpace(resourcePath) ? "WordCards/seed_words" : resourcePath;
        }

        public List<WordRecord> Load()
        {
            WordSeedConfig configAsset = Resources.Load<WordSeedConfig>(resourcePath);
            if (configAsset == null)
            {
                Debug.LogWarning($"[WordCards] Seed config not found in Resources at path '{resourcePath}'.");
                return new List<WordRecord>();
            }

            return Normalize(configAsset.Words, WordSource.Seed);
        }

        public static List<WordRecord> Normalize(IList<WordRecord> sourceWords, WordSource source)
        {
            List<WordRecord> normalized = new List<WordRecord>();
            if (sourceWords == null)
            {
                return normalized;
            }

            for (int i = 0; i < sourceWords.Count; i++)
            {
                WordRecord sourceWord = sourceWords[i];
                if (sourceWord == null)
                {
                    continue;
                }

                string serbian = (sourceWord.Serbian ?? string.Empty).Trim();
                string russian = (sourceWord.Russian ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(serbian) || string.IsNullOrWhiteSpace(russian))
                {
                    continue;
                }

                string id = sourceWord.Id;
                if (string.IsNullOrWhiteSpace(id))
                {
                    id = ReviewItemKey.StableContentId("word", serbian, russian);
                }

                normalized.Add(new WordRecord(id, serbian, russian, source));
            }

            return normalized;
        }
    }
}
