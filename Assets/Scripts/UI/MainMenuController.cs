<<<<<<< HEAD
﻿using UnityEngine;
using UnityEngine.SceneManagement;

namespace LuckyNumber
{
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private string gameSceneName = "MainGame";

        [Tooltip("Hidden in WebGL builds: browsers can't quit, so the button would do nothing.")]
        [SerializeField] private GameObject quitButton;

        private void Awake()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

#if UNITY_WEBGL && !UNITY_EDITOR
            if (quitButton != null)
                quitButton.SetActive(false);
#endif
        }

        public void PlayGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameSceneName);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
            // Browsers can't close the tab from a game; do nothing.
#else
            Application.Quit();
#endif
        }
    }
}
=======
﻿namespace LuckyNumber
{
    public class MainMenuController
    {
        
    }
}
>>>>>>> a89e44b590122cfd5632e3bccd2d1337f210a0d7
