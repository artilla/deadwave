using UnityEngine;
using System.Collections;

namespace PlayfulSystems.LoadingScreen {
    public class LoadingScreenTrigger : MonoBehaviour {

        public enum SceneReference { Number, Name };

        public bool loadOnStart = true;
        public SceneReference loadSceneFrom;
        public int sceneNumber;
        public string sceneName;

        public float fadeDuration = 0f;
        public Color fadeColor = Color.black;

        void Start() {
            if (loadOnStart)
                TriggerLoadScene();
        }

        public void LoadScene(int number) {
            sceneNumber = number;
            loadSceneFrom = SceneReference.Number;
            TriggerLoadScene();
        }

        public void LoadScene(string name) {
            sceneName = name;
            loadSceneFrom = SceneReference.Name;
            TriggerLoadScene();
        }

        public void TriggerLoadScene() {
            if (fadeDuration > 0f) {
                var fade = gameObject.AddComponent<CameraFade>();
                fade.Init();
                fade.StartFadeTo(fadeColor, fadeDuration, DoSceneLoad);
            }
            else {
                DoSceneLoad();
            }
        }

        void DoSceneLoad() {
            if (loadSceneFrom == SceneReference.Number)
                LoadingScreenPro.LoadScene(sceneNumber);
            else
                LoadingScreenPro.LoadScene(sceneName);
        }
    }
}