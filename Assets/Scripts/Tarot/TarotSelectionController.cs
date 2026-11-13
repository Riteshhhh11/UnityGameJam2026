using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using TMPro;
using StarterAssets;

namespace LuckyNumber
{
    public class TarotSelectionController : MonoBehaviour
    {
        [SerializeField] private StarterAssetsInputs starterAssetsInputs;
        
        [Header("Run")]
        [SerializeField] private GameRunManager runManager;

        [Header("Scene References")] 
        [SerializeField] private GameObject selectionPanel;
        
        [Header("FPS Controller Reference")]
        [SerializeField] private MonoBehaviour fpsController;

        [Header("Minor Deck")] [SerializeField]
        private MinorCardDef[] minorDeck = new MinorCardDef[9]; 
        
        [SerializeField] private Button[] minorButtons = new Button[9];
        [SerializeField] private TMP_Text[] minorLabels = new TMP_Text[9];
        
        [Header("Major Deck")] 
        [SerializeField] private MajorCardDef majorCard;
        [SerializeField] private Button majorButton;
        [SerializeField] private TMP_Text majorLabel;

        [Header("Feedback")] 
        [SerializeField] private TMP_Text statusLabel;

        private readonly MinorCardDef[] _shuffleDeck = new MinorCardDef[9];
        private readonly UnityAction[] _minorHandlers = new UnityAction[9];
        
        [Header("Selection Card Artwork")]
        [SerializeField] private Sprite faceDownSprite;

        [SerializeField] private Sprite[] minorFaceSprites =
            new Sprite[9];
        [SerializeField] private Sprite wheelOfFortuneSprite;
        
        private System.Random _rng;

        private MinorCardDef _selectedMinor;
        private MinorSuit _selectedSuit;

        private bool _majorChosen;
        private bool _selectionCommitted;
        private bool _fpsWasEnabled;

        private void Awake()
        {
            if (starterAssetsInputs != null)
            {
                starterAssetsInputs.cursorLocked = false;
                starterAssetsInputs.cursorInputForLook = false;
            }
            
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            
            if (!ValidConfiguration())
            {
                enabled = false;
                return; 
            }
            _rng = new System.Random();
            if (fpsController != null)
            {
                _fpsWasEnabled = fpsController.enabled;
                fpsController.enabled = false;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnEnable()
        {
            GameEvents.PhaseChanged += OnPhaseChanged;
        }

        private void Start()
        {
            if (GameRunManager.Run == null || GameRunManager.Run.Phase != RunPhase.CardSelect)
            {
                Debug.LogError("[TAROT] Run manager is not in CardSelect.");
                return;
            }

            PrepareDeck();
            SetupButtons();
        }
        private void LateUpdate()
        {
            if (GameRunManager.Run == null)
                return;

            if (GameRunManager.Run.Phase == RunPhase.CardSelect)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private bool ValidConfiguration()
        {
            if(runManager == null || selectionPanel == null ||
               majorCard == null || majorButton == null ||
               majorLabel == null || statusLabel == null)
            {
                Debug.LogError("[TAROT] Invalid configuration: Missing references.");
                return false;
            }

            if (fpsController == this)
            {
                Debug.LogError("[TAROT] FPS Controller cannot reference this script.");
                return false;
            }
            
            if(minorDeck == null || minorDeck.Length != 9 ||
               minorButtons == null || minorButtons.Length != 9 ||
               minorLabels == null || minorLabels.Length != 9)
            {
                Debug.LogError("[TAROT] Invalid configuration: Minor deck, buttons, or labels are not properly set.");
                return false;
            }

            HashSet<int> values = new HashSet<int>();

            for (int i = 0; i < 9; i++)
            {
                if (minorDeck[i] == null ||
                    minorButtons[i] == null ||
                    minorLabels[i] == null)
                {
                    Debug.LogError($"[TAROT] Missing reference at index {i}.");
                    return false;
                }
                if(!values.Add(minorDeck[i].Value))
                {
                    Debug.LogError($"[TAROT] Duplicate minor card value: {minorDeck[i].Value}.");
                    return false;
                }
            }
            
            for (int number = 1; number <= 9; number++)
            {
                if (!values.Contains(number))
                {
                    Debug.LogError($"[TAROT] Missing minor card value: {number}.");
                    return false;
                }
            }

            if (majorCard.CardId != "WheelOfFortune")
            {
                Debug.LogError("[TAROT] MVP requires Wheel of Fortune.");
                return false;
            }
            
            if(majorCard.UprightEffect == null || majorCard.ReversedEffect == null)
            {
                Debug.LogError("[TAROT] Major card must have both upright and reversed effects.");
                return false;
            }

            return true;
        }

        private void PrepareDeck()
        {
            Array.Copy(minorDeck, _shuffleDeck, 9);

            for (int i = _shuffleDeck.Length - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);

                MinorCardDef temp = _shuffleDeck[i];
                _shuffleDeck[i] = _shuffleDeck[j];
                _shuffleDeck[j] = temp;
            }
            Debug.Log("[TAROT] Minor deck shuffled.");
        }

        private void SetupButtons()
        {
            for (int i = 0; i < 9; i++)
            {
                int index = i;

                if (minorButtons[i].image != null)
                {
                    minorButtons[i].image.sprite = faceDownSprite;
                    minorButtons[i].image.color = Color.white;
                    minorButtons[i].image.preserveAspect = true;
                }

                minorLabels[i].text = "?";
                
                minorButtons[i].interactable = true;

                _minorHandlers[i] = () => SelectMinor(index);
                minorButtons[i].onClick.AddListener(_minorHandlers[i]);
            }

            majorLabel.text = "?";
            majorButton.interactable = false;
            
            if (majorButton.image != null)
            {
                majorButton.image.sprite = faceDownSprite;
                majorButton.image.color =
                    new Color(0.55f, 0.55f, 0.6f, 1f);
                majorButton.image.preserveAspect = true;
            }

            majorButton.onClick.AddListener(SelectMajor);

            statusLabel.text = "Choose one Minor Arcana card";
        }

        private void SelectMinor(int index)
        {
            if (_selectedMinor != null || _selectionCommitted ||
                GameRunManager.Run == null || GameRunManager.Run.Phase != RunPhase.CardSelect)
            {
                return;
            }
            _selectedMinor = _shuffleDeck[index];
            
            
            int spriteIndex = _selectedMinor.Value - 1;

            if (minorFaceSprites != null &&
                spriteIndex >= 0 &&
                spriteIndex < minorFaceSprites.Length &&
                minorFaceSprites[spriteIndex] != null &&
                minorButtons[index].image != null)
            {
                minorButtons[index].image.sprite =
                    minorFaceSprites[spriteIndex];
            }

            _selectedSuit = (MinorSuit)_rng.Next(1, 5);
            
            
            minorLabels[index].text =
                $"<size=24><b>{_selectedMinor.Value}</b></size>\n" +
                $"<size=15>{_selectedMinor.RankName.ToUpperInvariant()}</size>\n" +
                $"<size=13>{_selectedSuit.ToString().ToUpperInvariant()}</size>";


            for (int i = 0; i < minorButtons.Length; i++)
            {
                minorButtons[i].interactable = false;
            }
            
            majorButton.interactable = true;
            
            if (majorButton.image != null)
                majorButton.image.color = Color.white;
            statusLabel.text = "Choose the Major Arcana card";
            
            Debug.Log(
                $"[TAROT] Minor chosen: " +
                $"{_selectedMinor.RankName} of {_selectedSuit}. " +
                $"Lucky Number: {_selectedMinor.Value}"
            );
        }

        private void SelectMajor()
        {
            if (_selectedMinor == null || _majorChosen ||
                _selectionCommitted || GameRunManager.Run == null ||
                GameRunManager.Run.Phase != RunPhase.CardSelect)
            {
                return;
            }

            _majorChosen = true;
            
            if (majorButton.image != null &&
                wheelOfFortuneSprite != null)
            {
                majorButton.image.sprite = wheelOfFortuneSprite;
                majorButton.image.color = Color.white;
            }


            majorLabel.text = majorCard.DisplayName;
            majorButton.interactable = false;
            Debug.Log($"[TAROT] Major chosen: {majorCard.DisplayName}");
            
            StartCoroutine(CompleteSelection());
        }

        private IEnumerator CompleteSelection()
        {
            _selectionCommitted = true;
            
            statusLabel.text =
                $"Lucky Number: {_selectedMinor.Value}\n" +
                $"{_selectedMinor.RankName} of {_selectedSuit}\n" +
                $"{majorCard.DisplayName}";
            
            //Both cards are revealed for 2 seconds
            yield return new WaitForSecondsRealtime(2f);

            bool success = runManager.CompleteCardSelection(_selectedMinor.Value, _selectedSuit, majorCard.CardId);

            if (!success)
            {
                Debug.LogError("[TAROT] Could not complete card selection.");

                _selectionCommitted = false;    
                yield break;
            }
            selectionPanel.SetActive(false);
        }

        private void OnPhaseChanged(RunPhase phase)
        {
            if (phase != RunPhase.Preparation)
                return;

            // Restore FPS controller
            if (fpsController != null && _fpsWasEnabled)
            {
                fpsController.enabled = true;
            }

            // Restore mouse input
            if (starterAssetsInputs != null)
            {
                starterAssetsInputs.cursorLocked = true;
                starterAssetsInputs.cursorInputForLook = true;
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            Debug.Log("[TAROT] FPS controls restored.");
        }

        private void OnDisable()
        {
            GameEvents.PhaseChanged -= OnPhaseChanged;
            
            for (int i = 0; i < _minorHandlers.Length; i++)
            {
                if (_minorHandlers[i] != null &&
                    minorButtons != null &&
                    i < minorButtons.Length &&
                    minorButtons[i] != null)
                {
                    minorButtons[i].onClick.RemoveListener(
                        _minorHandlers[i]
                    );
                }
            }

            if (majorButton != null)
            {
                majorButton.onClick.RemoveListener(SelectMajor);
            }
        }
    }
}

