using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AppEntryPoint : MonoBehaviour
{
    private const string MainSceneName = "MainScene";

    private void Start()
    {
        StartCoroutine(LoadMainScene());
    }

    private IEnumerator LoadMainScene()
    {
        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(MainSceneName, LoadSceneMode.Single);

        while (loadOperation is { isDone: false })
        {
            yield return null;
        }
    }
}
