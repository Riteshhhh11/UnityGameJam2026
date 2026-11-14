
using System.Collections;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LuckyNumber
{
    public class GameResultsController : MonoBehaviour
    {
        [Header("Player")]
        [SerializeField] private GameObject playerCapsule;

        [Header("Results UI")]
        [SerializeField] private GameObject resultsPanel;
        [SerializeField] private TMP_Text endingTitle;
        [SerializeField] private TMP_Text endingSubtitle;
        [SerializeField] private TMP_Text runStatistics;

        [Header("Death Sequence")]
        [SerializeField] private GameObject deathSplash;
        [SerializeField] private float deathSplashSeconds = 1.5f;

        [Header("Optional Main Menu")]
        [Tooltip("Leave blank to return to tarot selection.")]
        [SerializeField] private string mainMenuSceneName = "";

        [Header("Title Colours")]
        [SerializeField] private Color exorcismColor =
            new Color(0.88f, 0.74f, 0.46f);

        [SerializeField] private Color escapeColor =
            new Color(0.72f, 0.84f, 0.70f);

        [SerializeField] private Color deathColor =
            new Color(0.82f, 0.27f, 0.27f);

        private bool _endingStarted;

        private void Awake()
        {
            if (resultsPanel != null)
                resultsPanel.SetActive(false);

            if (deathSplash != null)
                deathSplash.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.RunEnded += OnRunEnded;
            GameEvents.RunGenerated += OnRunGenerated;
        }

        private void OnDisable()
        {
            GameEvents.RunEnded -= OnRunEnded;
            GameEvents.RunGenerated -= OnRunGenerated;
        }

        private void OnRunGenerated(RunState run)
        {
            _endingStarted = false;

            if (resultsPanel != null)
                resultsPanel.SetActive(false);

            if (deathSplash != null)
                deathSplash.SetActive(false);
        }

        private void OnRunEnded(RunEnding ending)
        {
            if (_endingStarted || ending == RunEnding.None)
                return;

            _endingStarted = true;

            RunState run = GameRunManager.Run;

            if (run == null)
            {
                Debug.LogError(
                    "[RESULTS] RunState is missing.");
                return;
            }

            DisableGameplayControls();

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (ending == RunEnding.Death &&
                deathSplash != null)
            {
                StartCoroutine(ShowDeathSequence(run));
            }
            else
            {
                ShowResults(run, ending);
            }
        }

        private IEnumerator ShowDeathSequence(RunState run)
        {
            deathSplash.transform.SetAsLastSibling();
            deathSplash.SetActive(true);

            Debug.Log("[RESULTS] Death splash started.");

            yield return new WaitForSecondsRealtime(
                deathSplashSeconds);

            deathSplash.SetActive(false);

            ShowResults(run, RunEnding.Death);
        }

        private void ShowResults(RunState run, RunEnding ending)
        {
            if (resultsPanel == null)
            {
                Debug.LogError(
                    "[RESULTS] ResultsPanel is not assigned.");
                return;
            }

            string title;
            string subtitle;
            Color titleColor;

            switch (ending)
            {
                case RunEnding.Exorcism:
                    title = "EXORCISM COMPLETE";
                    subtitle =
                        "The house is finally silent.\n" +
                        "You have banished the ghost.";
                    titleColor = exorcismColor;
                    break;

                case RunEnding.Escape:
                    title = "YOU ESCAPED";
                    subtitle =
                        "You survived the night.\n" +
                        "But the ghost remains in the house.";
                    titleColor = escapeColor;
                    break;

                case RunEnding.Death:
                    title = "YOU WERE TAKEN";
                    subtitle =
                        "The house has claimed another soul.";
                    titleColor = deathColor;
                    break;

                default:
                    return;
            }

            if (endingTitle != null)
            {
                endingTitle.text = title;
                endingTitle.color = titleColor;
            }

            if (endingSubtitle != null)
                endingSubtitle.text = subtitle;

            if (runStatistics != null)
                runStatistics.text = BuildRunStatistics(run);

            resultsPanel.transform.SetAsLastSibling();
            resultsPanel.SetActive(true);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            Debug.Log(
                $"[RESULTS] Displayed ending: {ending}");
        }

        private string BuildRunStatistics(RunState run)
        {
            string correctOmens = "Unknown";

            if (run.validOmenIds != null &&
                run.validOmenIds.Length > 0)
            {
                correctOmens = string.Join(
                    ", ", run.validOmenIds);
            }

            string fate = run.majorOutcome ==
                          FateOutcome.Unrolled
                ? "Not Invoked"
                : run.majorOutcome.ToString();

            return
                $"TIME SURVIVED       {run.FormattedTime}\n\n" +
                $"LUCKY NUMBER        {run.luckyNumber}\n\n" +
                $"WRONG OFFERINGS     {run.uniqueWrongOfferings}\n\n" +
                $"MAJOR ARCANA EFFECT    {fate}";
        }

        private void DisableGameplayControls()
        {
            if (playerCapsule == null)
            {
                Debug.LogWarning(
                    "[RESULTS] PlayerCapsule not assigned.");
                return;
            }
            
            DisablePlayerComponent<FirstPersonController>();

            DisablePlayerComponent<OmenPlayerInteractor>();
            DisablePlayerComponent<PlayerHidingController>();
            DisablePlayerComponent<PlayerStamina>();
            DisablePlayerComponent<PlayerNoiseEmitter>();

            StarterAssetsInputs inputs =
                playerCapsule
                    .GetComponentInChildren<StarterAssetsInputs>(true);

            if (inputs != null)
            {
                inputs.cursorLocked = false;
                inputs.cursorInputForLook = false;
                inputs.enabled = false;
            }

            Debug.Log("[RESULTS] Player controls stopped.");
        }

        private void DisablePlayerComponent<T>()
            where T : MonoBehaviour
        {
            T component =
                playerCapsule.GetComponentInChildren<T>(true);

            if (component != null)
                component.enabled = false;
        }

        public void PlayAgain()
        {
            Time.timeScale = 1f;

            int sceneIndex =
                SceneManager.GetActiveScene().buildIndex;

            if (sceneIndex < 0)
            {
                Debug.LogError(
                    "[RESULTS] Add this scene to " +
                    "Build Settings / Build Profiles first.");
                return;
            }

            SceneManager.LoadScene(sceneIndex);
        }

        public void ReturnToStart()
        {
            Time.timeScale = 1f;

            if (string.IsNullOrWhiteSpace(mainMenuSceneName))
            {
                PlayAgain();
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(
                mainMenuSceneName))
            {
                Debug.LogWarning(
                    $"[RESULTS] Menu scene '{mainMenuSceneName}' " +
                    "is not in the build. Returning to start.");

                PlayAgain();
                return;
            }

            SceneManager.LoadScene(mainMenuSceneName);
        }

        /// <summary>
        /// Hook this to the results screen's "Main Menu" button (OnClick).
        /// Loads the scene named in Main Menu Scene Name; if that is blank,
        /// loads build index 0 (put the main menu first in Build Settings).
        /// </summary>
        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            StopAllCoroutines();

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (!string.IsNullOrWhiteSpace(mainMenuSceneName))
            {
                if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
                {
                    SceneManager.LoadScene(mainMenuSceneName);
                    return;
                }

                Debug.LogWarning(
                    $"[RESULTS] Menu scene '{mainMenuSceneName}' is not in " +
                    "Build Settings. Falling back to build index 0.");
            }

            if (SceneManager.sceneCountInBuildSettings == 0)
            {
                Debug.LogError(
                    "[RESULTS] No scenes in Build Settings. " +
                    "Add the main menu scene first.");
                return;
            }

            if (SceneManager.GetActiveScene().buildIndex == 0)
            {
                Debug.LogWarning(
                    "[RESULTS] Build index 0 is this game scene, not the menu. " +
                    "Set Main Menu Scene Name or move the menu to index 0.");
            }

            SceneManager.LoadScene(0);
        }
    }
}
