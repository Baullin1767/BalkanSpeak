using BalkanSpeak.MakeSentence;
using BalkanSpeak.CompareTranslation;
using BalkanSpeak.Quiz;
using BalkanSpeak.WordCards;
using UnityEditor;
using UnityEngine;

public static class ConfigValidationMenu
{
    private const string MenuPath = "Tools/BalkanSpeak/Validate/Validate Minigame Configs";

    [MenuItem(MenuPath)]
    private static void ValidateConfigs()
    {
        WordSeedConfig wordConfig = Resources.Load<WordSeedConfig>("WordCards/seed_words");
        QuizQuestionConfig quizConfig = Resources.Load<QuizQuestionConfig>("Quiz/questions");
        MakeSentencePuzzleConfig makeSentenceConfig = Resources.Load<MakeSentencePuzzleConfig>("MakeSentence/puzzles");
        CompareTranslationConfig compareConfig = Resources.Load<CompareTranslationConfig>("CompareTranslation/pairs");

        int wordCount = wordConfig == null || wordConfig.Words == null ? 0 : wordConfig.Words.Count;
        int quizCount = quizConfig == null || quizConfig.Questions == null ? 0 : quizConfig.Questions.Count;
        int puzzleCount = makeSentenceConfig == null || makeSentenceConfig.Puzzles == null ? 0 : makeSentenceConfig.Puzzles.Count;
        int compareCount = compareConfig == null || compareConfig.Pairs == null ? 0 : compareConfig.Pairs.Count;

        Debug.Log(
            $"[ConfigValidation] WordCards={wordCount}, Quiz={quizCount}, MakeSentence={puzzleCount}, CompareTranslation={compareCount}. " +
            $"FoundAssets: WordCards={(wordConfig != null)}, Quiz={(quizConfig != null)}, MakeSentence={(makeSentenceConfig != null)}, CompareTranslation={(compareConfig != null)}");
    }
}
