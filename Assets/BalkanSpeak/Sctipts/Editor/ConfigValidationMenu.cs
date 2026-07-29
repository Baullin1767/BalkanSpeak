using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BalkanSpeak.CompareTranslation;
using BalkanSpeak.MakeSentence;
using BalkanSpeak.Quiz;
using BalkanSpeak.Topics;
using BalkanSpeak.WordCards;
using UnityEditor;
using UnityEngine;

public static class ConfigValidationMenu
{
    private const string MenuPath = "Tools/BalkanSpeak/Validate/Validate Minigame Configs";
    private const string RegistryPath = "Topics/topic_registry";
    private const string PodologyTopicPrefix = "podo-day-";

    private static readonly Regex CyrillicRegex = new Regex(
        @"[\u0400-\u04FF]",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    [MenuItem(MenuPath)]
    private static void ValidateConfigs()
    {
        TopicRegistry registry = Resources.Load<TopicRegistry>(RegistryPath);
        if (registry == null)
        {
            Debug.LogError($"[ConfigValidation] Topic registry not found at '{RegistryPath}'.");
            return;
        }

        List<string> errors = new List<string>();
        HashSet<string> topicIds = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> resourceFolders = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> quizIds = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> puzzleIds = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> pairIds = new HashSet<string>(StringComparer.Ordinal);

        int totalWords = 0;
        int totalQuiz = 0;
        int totalPuzzles = 0;
        int totalPairs = 0;
        int podologyTopics = 0;

        for (int topicIndex = 0; topicIndex < registry.Topics.Count; topicIndex++)
        {
            TopicEntry topic = registry.Topics[topicIndex];
            string context = $"topic[{topicIndex}]";
            if (topic == null)
            {
                errors.Add($"{context}: entry is null.");
                continue;
            }

            ValidateRequiredAndUnique(topic.Id, "topic id", context, topicIds, errors);
            ValidateRequiredAndUnique(topic.ResourceFolder, "resource folder", context, resourceFolders, errors);
            if (string.IsNullOrWhiteSpace(topic.NameRussian))
            {
                errors.Add($"{context}: Russian display name is empty.");
            }

            bool isPodologyTopic = topic.Id.StartsWith(PodologyTopicPrefix, StringComparison.Ordinal);
            if (isPodologyTopic)
            {
                podologyTopics++;
            }

            WordSeedConfig wordConfig = Resources.Load<WordSeedConfig>(topic.ResourceFolder + "/seed_words");
            QuizQuestionConfig quizConfig = Resources.Load<QuizQuestionConfig>(topic.ResourceFolder + "/questions");
            MakeSentencePuzzleConfig puzzleConfig = Resources.Load<MakeSentencePuzzleConfig>(topic.ResourceFolder + "/puzzles");
            CompareTranslationConfig pairConfig = Resources.Load<CompareTranslationConfig>(topic.ResourceFolder + "/pairs");

            if (wordConfig == null || quizConfig == null || puzzleConfig == null || pairConfig == null)
            {
                if (wordConfig == null) errors.Add($"{topic.Id}: missing seed_words.asset.");
                if (quizConfig == null) errors.Add($"{topic.Id}: missing questions.asset.");
                if (puzzleConfig == null) errors.Add($"{topic.Id}: missing puzzles.asset.");
                if (pairConfig == null) errors.Add($"{topic.Id}: missing pairs.asset.");
                continue;
            }

            int wordCount = wordConfig.Words == null ? 0 : wordConfig.Words.Count;
            int quizCount = quizConfig.Questions == null ? 0 : quizConfig.Questions.Count;
            int puzzleCount = puzzleConfig.Puzzles == null ? 0 : puzzleConfig.Puzzles.Count;
            int pairCount = pairConfig.Pairs == null ? 0 : pairConfig.Pairs.Count;

            totalWords += wordCount;
            totalQuiz += quizCount;
            totalPuzzles += puzzleCount;
            totalPairs += pairCount;

            if (isPodologyTopic)
            {
                ValidatePodologyCoverage(topic.Id, wordCount, quizCount, puzzleCount, pairCount, errors);
            }

            ValidateWords(topic.Id, wordConfig, isPodologyTopic, new HashSet<string>(StringComparer.Ordinal), errors);
            ValidateQuiz(topic.Id, quizConfig, isPodologyTopic, quizIds, errors);
            ValidatePuzzles(topic.Id, puzzleConfig, isPodologyTopic, puzzleIds, errors);
            ValidatePairs(topic.Id, pairConfig, isPodologyTopic, pairIds, errors);
        }

        if (podologyTopics != 30)
        {
            errors.Add($"Expected 30 podology topics, found {podologyTopics}.");
        }

        if (errors.Count > 0)
        {
            Debug.LogError(
                $"[ConfigValidation] FAILED with {errors.Count} issue(s):\n- " +
                string.Join("\n- ", errors));
            return;
        }

        Debug.Log(
            $"[ConfigValidation] PASSED. Topics={registry.Topics.Count}, PodologyTopics={podologyTopics}, " +
            $"WordCards={totalWords}, Quiz={totalQuiz}, MakeSentence={totalPuzzles}, " +
            $"CompareTranslation={totalPairs}. IDs are globally unique; all podology Serbian text is Latin.");
    }

    private static void ValidateWords(string topicId, WordSeedConfig config, bool requireLatin, HashSet<string> ids, List<string> errors)
    {
        for (int i = 0; i < config.Words.Count; i++)
        {
            WordRecord record = config.Words[i];
            string context = $"{topicId}/WordCards[{i}]";
            if (record == null || !record.IsValid())
            {
                errors.Add($"{context}: invalid record.");
                continue;
            }

            ValidateRequiredAndUnique(record.Id, "id", context, ids, errors);
            ValidateSerbian(record.Serbian, context, requireLatin, errors);
        }
    }

    private static void ValidateQuiz(string topicId, QuizQuestionConfig config, bool requireLatin, HashSet<string> ids, List<string> errors)
    {
        for (int i = 0; i < config.Questions.Count; i++)
        {
            QuizQuestionRecord record = config.Questions[i];
            string context = $"{topicId}/Quiz[{i}]";
            if (record == null || !record.IsValid())
            {
                errors.Add($"{context}: invalid record.");
                continue;
            }

            ValidateRequiredAndUnique(record.Id, "id", context, ids, errors);
            if (!record.SentenceWithBlank.Contains("____"))
            {
                errors.Add($"{context}: sentence does not contain '____'.");
            }

            HashSet<string> options = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int optionIndex = 0; optionIndex < 4; optionIndex++)
            {
                string option = record.GetOption(optionIndex);
                if (!options.Add(option))
                {
                    errors.Add($"{context}: duplicate answer option '{option}'.");
                }

                ValidateSerbian(option, context + $"/option[{optionIndex}]", requireLatin, errors);
            }

            ValidateSerbian(record.SentenceWithBlank, context + "/sentence", requireLatin, errors);
        }
    }

    private static void ValidatePuzzles(string topicId, MakeSentencePuzzleConfig config, bool requireLatin, HashSet<string> ids, List<string> errors)
    {
        for (int i = 0; i < config.Puzzles.Count; i++)
        {
            MakeSentencePuzzleRecord record = config.Puzzles[i];
            string context = $"{topicId}/MakeSentence[{i}]";
            if (record == null || !record.IsValid() || string.IsNullOrWhiteSpace(record.Prompt))
            {
                errors.Add($"{context}: invalid record or empty Russian prompt.");
                continue;
            }

            ValidateRequiredAndUnique(record.Id, "id", context, ids, errors);
            for (int wordIndex = 0; wordIndex < record.Words.Length; wordIndex++)
            {
                ValidateSerbian(record.Words[wordIndex], context + $"/word[{wordIndex}]", requireLatin, errors);
            }
        }
    }

    private static void ValidatePairs(string topicId, CompareTranslationConfig config, bool requireLatin, HashSet<string> ids, List<string> errors)
    {
        HashSet<string> serbianValues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < config.Pairs.Count; i++)
        {
            CompareTranslationPairRecord record = config.Pairs[i];
            string context = $"{topicId}/CompareTranslation[{i}]";
            if (record == null || !record.IsValid())
            {
                errors.Add($"{context}: invalid record.");
                continue;
            }

            ValidateRequiredAndUnique(record.Id, "id", context, ids, errors);
            ValidateSerbian(record.Serbian, context, requireLatin, errors);
            if (!serbianValues.Add(record.Serbian))
            {
                errors.Add($"{context}: duplicate Serbian value '{record.Serbian}' within topic.");
            }
        }
    }

    private static void ValidatePodologyCoverage(string topicId, int words, int quiz, int puzzles, int pairs, List<string> errors)
    {
        if (words < 12) errors.Add($"{topicId}: WordCards coverage is {words}, expected at least 12.");
        if (quiz < 4) errors.Add($"{topicId}: Quiz coverage is {quiz}, expected at least 4.");
        if (puzzles < 4) errors.Add($"{topicId}: MakeSentence coverage is {puzzles}, expected at least 4.");
        if (pairs < 8) errors.Add($"{topicId}: CompareTranslation coverage is {pairs}, expected at least 8.");
    }

    private static void ValidateRequiredAndUnique(string value, string label, string context, HashSet<string> values, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add($"{context}: {label} is empty.");
        }
        else if (!values.Add(value))
        {
            errors.Add($"{context}: duplicate {label} '{value}'.");
        }
    }

    private static void ValidateSerbian(string text, string context, bool requireLatin, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            errors.Add($"{context}: Serbian text is empty.");
            return;
        }

        if (requireLatin && CyrillicRegex.IsMatch(text))
        {
            errors.Add($"{context}: Serbian text contains Cyrillic characters: '{text}'.");
        }
    }
}
