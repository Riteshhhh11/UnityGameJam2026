
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    public class MinorArcanaCardHUD : MonoBehaviour
    {
        [Header("Card UI")]
        [SerializeField] private CanvasGroup cardVisibility;
        [SerializeField] private TMP_Text cardRank;
        [SerializeField] private TMP_Text cardSuit;
        [SerializeField] private Image cardArtwork;

        [Header("Nine Card Sprites - Ace to Nine")]
        [SerializeField] private Sprite[] cardSprites =
            new Sprite[9];

        [Header("Existing Proximity Glow")]
        [SerializeField] private CanvasGroup glowGroup;

        private static readonly string[] RankNames =
        {
            "",
            "ACE",
            "TWO",
            "THREE",
            "FOUR",
            "FIVE",
            "SIX",
            "SEVEN",
            "EIGHT",
            "NINE"
        };

        private void Awake()
        {
            if (cardVisibility == null)
                cardVisibility = GetComponent<CanvasGroup>();

            SetVisible(false);

            if (glowGroup != null)
                glowGroup.alpha = 0f;
        }

        private void OnEnable()
        {
            GameEvents.RunGenerated += OnRunGenerated;
            GameEvents.PhaseChanged += OnPhaseChanged;
        }

        private void OnDisable()
        {
            GameEvents.RunGenerated -= OnRunGenerated;
            GameEvents.PhaseChanged -= OnPhaseChanged;
        }

        private void Start()
        {
            RunState run = GameRunManager.Run;

            if (run == null)
                return;

            if (run.luckyNumber >= 1 &&
                run.luckyNumber <= 9)
            {
                UpdateCard(run);
            }

            OnPhaseChanged(run.Phase);
        }

        private void OnRunGenerated(RunState run)
        {
            if (run == null)
                return;

            UpdateCard(run);

            if (glowGroup != null)
                glowGroup.alpha = 0f;
        }

        private void UpdateCard(RunState run)
        {
            int number = run.luckyNumber;

            if (number < 1 || number > 9)
                return;

            if (cardRank != null)
                cardRank.text = RankNames[number];

            if (cardSuit != null)
            {
                cardSuit.text =
                    "OF " +
                    run.selectedSuit.ToString().ToUpperInvariant();
            }

            // Numbers 1-9 correspond to array indices 0-8.
            int spriteIndex = number - 1;

            if (cardArtwork != null &&
                cardSprites != null &&
                spriteIndex < cardSprites.Length &&
                cardSprites[spriteIndex] != null)
            {
                cardArtwork.sprite = cardSprites[spriteIndex];
                cardArtwork.enabled = true;
            }
            else if (cardArtwork != null)
            {
                // Keep the original card background visible
                // if artwork for this rank is not assigned.
                cardArtwork.enabled = false;
            }

            Debug.Log(
                $"[MINOR HUD] Displaying {RankNames[number]} " +
                $"OF {run.selectedSuit}");
        }

        private void OnPhaseChanged(RunPhase phase)
        {
            bool visible =
                phase == RunPhase.Preparation ||
                phase == RunPhase.Haunting ||
                phase == RunPhase.Exorcism;

            SetVisible(visible);

            if (!visible ||
                phase == RunPhase.Exorcism)
            {
                if (glowGroup != null)
                    glowGroup.alpha = 0f;
            }
        }

        private void SetVisible(bool visible)
        {
            if (cardVisibility == null)
                return;

            cardVisibility.alpha = visible ? 1f : 0f;
            cardVisibility.interactable = false;
            cardVisibility.blocksRaycasts = false;
        }
    }
}
