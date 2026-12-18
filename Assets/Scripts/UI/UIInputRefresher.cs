using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Re-enables the UI input module after a scene load. The Input System can
/// leave the shared UI actions disabled when the Event System of the old
/// scene goes away, so buttons stop reacting.
/// </summary>
public class UIInputRefresher : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        GameObject refresherObject = new GameObject("UI Input Refresher");
        DontDestroyOnLoad(refresherObject);
        refresherObject.AddComponent<UIInputRefresher>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += this.OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= this.OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        this.StartCoroutine(this.RefreshInputModule());
    }

    private IEnumerator RefreshInputModule()
    {
        yield return null;

        InputSystemUIInputModule module = FindAnyObjectByType<InputSystemUIInputModule>();

        if (module == null)
        {
            yield break;
        }

        module.enabled = false;
        module.enabled = true;
    }
}
