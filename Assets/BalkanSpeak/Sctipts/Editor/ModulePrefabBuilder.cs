#if UNITY_EDITOR
using BalkanSpeak.CompareTranslation;
using BalkanSpeak.MakeSentence;
using BalkanSpeak.Quiz;
using BalkanSpeak.WordCards;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class ModulePrefabBuilder
{
    private const string MenuPath = "Tools/BalkanSpeak/Build And Save Module Prefabs";
    private const string PrefabFolder = "Assets/BalkanSpeak/Prefabs/UI/Modules";

    [MenuItem(MenuPath)]
    public static void BuildAndSaveModulePrefabs()
    {
        if (!EditorSceneManager.GetActiveScene().IsValid())
        {
            Debug.LogError("[PrefabBuilder] Active scene is not valid.");
            return;
        }

        EnsureFolderExists("Assets/BalkanSpeak/Prefabs/UI", "Modules");

        // Build all module UIs in the scene using existing builders
        AllSectionsUiBuilder.CreateAllBaseUiInActiveScene();

        // Find the module roots created by the builders
        WordCardMiniGame wordCards = Object.FindFirstObjectByType<WordCardMiniGame>();
        QuizMiniGame quiz = Object.FindFirstObjectByType<QuizMiniGame>();
        MakeSentenceMiniGame makeSentence = Object.FindFirstObjectByType<MakeSentenceMiniGame>();
        CompareTranslationMiniGame compareTranslation = Object.FindFirstObjectByType<CompareTranslationMiniGame>();
        MainSceneWindowsManager manager = Object.FindFirstObjectByType<MainSceneWindowsManager>();

        // Save each module as a prefab asset
        WordCardMiniGame wordCardsPrefab = SaveModulePrefab(wordCards?.gameObject, "WordCardsModule.prefab")?.GetComponent<WordCardMiniGame>();
        QuizMiniGame quizPrefab = SaveModulePrefab(quiz?.gameObject, "QuizModule.prefab")?.GetComponent<QuizMiniGame>();
        MakeSentenceMiniGame makeSentencePrefab = SaveModulePrefab(makeSentence?.gameObject, "MakeSentenceModule.prefab")?.GetComponent<MakeSentenceMiniGame>();
        CompareTranslationMiniGame compareTranslationPrefab = SaveModulePrefab(compareTranslation?.gameObject, "CompareTranslationModule.prefab")?.GetComponent<CompareTranslationMiniGame>();

        // Remove module scene instances — manager instantiates from prefabs at runtime
        if (wordCards != null) Object.DestroyImmediate(wordCards.gameObject);
        if (quiz != null) Object.DestroyImmediate(quiz.gameObject);
        if (makeSentence != null) Object.DestroyImmediate(makeSentence.gameObject);
        if (compareTranslation != null) Object.DestroyImmediate(compareTranslation.gameObject);

        // Wire the prefab references onto the manager via SerializedObject
        if (manager != null)
        {
            SerializedObject serializedManager = new SerializedObject(manager);
            serializedManager.FindProperty("wordCardsPrefab").objectReferenceValue = wordCardsPrefab;
            serializedManager.FindProperty("quizPrefab").objectReferenceValue = quizPrefab;
            serializedManager.FindProperty("makeSentencePrefab").objectReferenceValue = makeSentencePrefab;
            serializedManager.FindProperty("compareTranslationPrefab").objectReferenceValue = compareTranslationPrefab;
            serializedManager.ApplyModifiedProperties();
            Debug.Log("[PrefabBuilder] Prefab references assigned to MainSceneWindowsManager.");
        }
        else
        {
            Debug.LogWarning("[PrefabBuilder] MainSceneWindowsManager not found in scene. Prefab references were NOT assigned.");
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[PrefabBuilder] Done. Module prefabs saved to: " + PrefabFolder);
    }

    private static GameObject SaveModulePrefab(GameObject source, string fileName)
    {
        if (source == null)
        {
            Debug.LogWarning($"[PrefabBuilder] Cannot save '{fileName}': source GameObject is null.");
            return null;
        }

        string prefabPath = $"{PrefabFolder}/{fileName}";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(source, prefabPath, out bool success);
        if (!success)
        {
            Debug.LogError($"[PrefabBuilder] Failed to save prefab: {prefabPath}");
            return null;
        }

        Debug.Log($"[PrefabBuilder] Saved prefab: {prefabPath}");
        return prefab;
    }

    private static void EnsureFolderExists(string parentFolder, string folderName)
    {
        string fullPath = $"{parentFolder}/{folderName}";
        if (!AssetDatabase.IsValidFolder(fullPath))
        {
            AssetDatabase.CreateFolder(parentFolder, folderName);
        }
    }
}
#endif
