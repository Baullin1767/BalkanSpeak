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
    }
}
