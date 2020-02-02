using UnityEngine;
using PlayfulSystems.LoadingScreen;

public class LoadSceneButton : MonoBehaviour {

    [Tooltip("The name of the scene that is loaded when \"LoadScene\" is executed.")]
    public string targetSceneName = "TestScene_0";
    
    public float fadeDuration = 1f;
    public Color fadeColor = Color.black;

    public void SetLoadingScene(string sceneName) {
        LoadingScreenConfig.loadingSceneName = sceneName;
        LoadScene();
    }

    public void LoadSceneByName(string name) {
        targetSceneName = name;
        LoadScene();
    }

    public void LoadScene() {
        if (fadeDuration > 0f) { 
            var fade = gameObject.AddComponent<CameraFade>();
            fade.Init();

            fade.StartFadeTo(fadeColor, fadeDuration, LoadTargetScene);
        }
        else {
            LoadTargetScene();
        }
    }

    void LoadTargetScene() {
        LoadingScreenPro.LoadScene(targetSceneName);
    }

}
