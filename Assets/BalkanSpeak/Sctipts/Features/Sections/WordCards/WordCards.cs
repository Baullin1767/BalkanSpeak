using BalkanSpeak.WordCards;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class WordCardsBootstrap
{
    private const string TargetSceneName = "MainScene";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AttachWordCardsInMainScene()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.name != TargetSceneName)
        {
            return;
        }

        if (Object.FindFirstObjectByType<WordCardMiniGame>() != null)
        {
            return;
        }

        GameObject wordCardsRoot = new GameObject("WordCardsModule");
        wordCardsRoot.AddComponent<WordCardMiniGame>();
    }
}
