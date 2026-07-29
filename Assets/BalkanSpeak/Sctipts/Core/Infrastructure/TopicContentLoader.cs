using System;
using System.Collections.Generic;
using UnityEngine;
using BalkanSpeak.WordCards;
using BalkanSpeak.Quiz;
using BalkanSpeak.MakeSentence;
using BalkanSpeak.CompareTranslation;
using BalkanSpeak.Topics;

namespace BalkanSpeak.Topics
{
    public static class TopicContentLoader
    {
        public static List<WordRecord> LoadWordCards()
        {
            List<WordRecord> merged = new List<WordRecord>();
            if (!TopicSelectionState.HasSelection)
            {
                return merged;
            }

            foreach (TopicEntry topic in TopicSelectionState.SelectedTopics)
            {
                if (!TopicProgressService.IsUnlocked(topic))
                {
                    continue;
                }

                string path = topic.ResourceFolder + "/seed_words";
                WordSeedConfig config = Resources.Load<WordSeedConfig>(path);
                if (config == null)
                {
                    Debug.LogWarning($"[TopicContentLoader] WordSeedConfig not found at '{path}'.");
                    continue;
                }

                merged.AddRange(SeedWordConfigLoader.Normalize(config.Words, WordSource.Seed));
            }

            return merged;
        }

        public static List<QuizQuestionRecord> LoadQuizQuestions()
        {
            List<QuizQuestionRecord> merged = new List<QuizQuestionRecord>();
            if (!TopicSelectionState.HasSelection)
            {
                return merged;
            }

            foreach (TopicEntry topic in TopicSelectionState.SelectedTopics)
            {
                if (!TopicProgressService.IsUnlocked(topic))
                {
                    continue;
                }

                string path = topic.ResourceFolder + "/questions";
                QuizQuestionConfig config = Resources.Load<QuizQuestionConfig>(path);
                if (config == null)
                {
                    Debug.LogWarning($"[TopicContentLoader] QuizQuestionConfig not found at '{path}'.");
                    continue;
                }

                merged.AddRange(QuizQuestionConfigLoader.Normalize(config.Questions));
            }

            return merged;
        }

        public static List<MakeSentencePuzzleRecord> LoadMakeSentencePuzzles()
        {
            List<MakeSentencePuzzleRecord> merged = new List<MakeSentencePuzzleRecord>();
            if (!TopicSelectionState.HasSelection)
            {
                return merged;
            }

            foreach (TopicEntry topic in TopicSelectionState.SelectedTopics)
            {
                if (!TopicProgressService.IsUnlocked(topic))
                {
                    continue;
                }

                string path = topic.ResourceFolder + "/puzzles";
                MakeSentencePuzzleConfig config = Resources.Load<MakeSentencePuzzleConfig>(path);
                if (config == null)
                {
                    Debug.LogWarning($"[TopicContentLoader] MakeSentencePuzzleConfig not found at '{path}'.");
                    continue;
                }

                merged.AddRange(MakeSentencePuzzleConfigLoader.Normalize(config.Puzzles));
            }

            return merged;
        }

        public static List<CompareTranslationPairRecord> LoadCompareTranslationPairs()
        {
            List<CompareTranslationPairRecord> merged = new List<CompareTranslationPairRecord>();
            if (!TopicSelectionState.HasSelection)
            {
                return merged;
            }

            foreach (TopicEntry topic in TopicSelectionState.SelectedTopics)
            {
                if (!TopicProgressService.IsUnlocked(topic))
                {
                    continue;
                }

                string path = topic.ResourceFolder + "/pairs";
                CompareTranslationConfig config = Resources.Load<CompareTranslationConfig>(path);
                if (config == null)
                {
                    Debug.LogWarning($"[TopicContentLoader] CompareTranslationConfig not found at '{path}'.");
                    continue;
                }

                merged.AddRange(CompareTranslationConfigLoader.Normalize(config.Pairs));
            }

            return merged;
        }

        public static bool TryResolveSelectedActivityItem(
            TopicActivity activity,
            string itemId,
            out TopicEntry owner,
            out int itemCount)
        {
            owner = null;
            itemCount = 0;
            if (string.IsNullOrWhiteSpace(itemId) || !TopicSelectionState.HasSelection)
            {
                return false;
            }

            foreach (TopicEntry topic in TopicSelectionState.SelectedTopics)
            {
                if (!TopicProgressService.IsUnlocked(topic))
                {
                    continue;
                }

                int count = GetActivityItemCountAndMatch(topic, activity, itemId, out bool containsItem);
                if (!containsItem)
                {
                    continue;
                }

                owner = topic;
                itemCount = count;
                return true;
            }

            return false;
        }

        private static int GetActivityItemCountAndMatch(
            TopicEntry topic,
            TopicActivity activity,
            string itemId,
            out bool containsItem)
        {
            containsItem = false;
            switch (activity)
            {
                case TopicActivity.WordCards:
                {
                    WordSeedConfig config = Resources.Load<WordSeedConfig>(topic.ResourceFolder + "/seed_words");
                    List<WordRecord> records = SeedWordConfigLoader.Normalize(
                        config == null ? null : config.Words,
                        WordSource.Seed);
                    containsItem = ContainsId(records, itemId, item => item.Id);
                    return records.Count;
                }
                case TopicActivity.Quiz:
                {
                    QuizQuestionConfig config = Resources.Load<QuizQuestionConfig>(topic.ResourceFolder + "/questions");
                    List<QuizQuestionRecord> records = QuizQuestionConfigLoader.Normalize(
                        config == null ? null : config.Questions);
                    containsItem = ContainsId(records, itemId, item => item.Id);
                    return records.Count;
                }
                case TopicActivity.MakeSentence:
                {
                    MakeSentencePuzzleConfig config = Resources.Load<MakeSentencePuzzleConfig>(topic.ResourceFolder + "/puzzles");
                    List<MakeSentencePuzzleRecord> records = MakeSentencePuzzleConfigLoader.Normalize(
                        config == null ? null : config.Puzzles);
                    containsItem = ContainsId(records, itemId, item => item.Id);
                    return records.Count;
                }
                case TopicActivity.CompareTranslation:
                {
                    CompareTranslationConfig config = Resources.Load<CompareTranslationConfig>(topic.ResourceFolder + "/pairs");
                    List<CompareTranslationPairRecord> records = CompareTranslationConfigLoader.Normalize(
                        config == null ? null : config.Pairs);
                    containsItem = ContainsId(records, itemId, item => item.Id);
                    return records.Count;
                }
                default:
                    return 0;
            }
        }

        private static bool ContainsId<T>(
            IReadOnlyList<T> records,
            string itemId,
            Func<T, string> idSelector)
            where T : class
        {
            for (int i = 0; i < records.Count; i++)
            {
                T record = records[i];
                if (record != null
                    && string.Equals(idSelector(record), itemId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
