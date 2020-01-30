using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Core
{

    public class SceneLoader : MonoBehaviour
    {
        internal static Stack<int> loadedLevels = new Stack<int>();

        public static void Load(string sceneName, LoadSceneMode mode = LoadSceneMode.Single)
        {
            loadedLevels.Push(SceneManager.GetActiveScene().buildIndex);
            SceneManager.LoadScene(sceneName, mode);
        }

        public static void LoadPrevious()
        {
            if (loadedLevels.Count > 0)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(loadedLevels.Pop());
            }
        }

        /// <summary>
        /// Name of the scene to load
        /// </summary>
        public string sceneToLoadName = "LevelSelect";

        /// <summary>
        /// Loads the scene from <see cref="sceneToLoadName" />
        /// if a scene with that name exists
        /// </summary>
        //public void LoadScene()
        //{
        //    SceneManager.LoadScene(sceneToLoadName);
        //}

        /// <summary>
        /// Restarts the current scene
        /// </summary>
        public void RestartCurrentScene()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(activeScene.name);
        }

        internal static AsyncOperation LoadSceneAsync(string level)
        {
            return SceneManager.LoadSceneAsync(level);
        }
    }
}
