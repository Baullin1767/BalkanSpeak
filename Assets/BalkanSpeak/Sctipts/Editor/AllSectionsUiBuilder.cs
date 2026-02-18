#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class AllSectionsUiBuilder
{
    private const string MenuPath = "Tools/BalkanSpeak/Create Base UI/All Sections";

    [MenuItem(MenuPath)]
    public static void CreateAllBaseUiInActiveScene()
    {
        MainMenuUiBuilder.CreateBaseMenuUiInActiveScene();
        WordCardsUiBuilder.CreateBaseUiInActiveScene();
        QuizUiBuilder.CreateBaseQuizUiInActiveScene();
        MakeSentenceUiBuilder.CreateBaseMakeSentenceUiInActiveScene();
        CompareTranslationUiBuilder.CreateBaseUiInActiveScene();

        Debug.Log("[BalkanSpeak] Created base UI for all sections in active scene.");
    }
}
#endif
