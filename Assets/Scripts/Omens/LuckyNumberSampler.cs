
using TMPro;
using UnityEngine;

namespace LuckyNumber
{
    public class LuckyNumberSampler : MonoBehaviour
    {
        [Header("Four Number Representations")]
        [SerializeField] private TMP_Text marksText;
        [SerializeField] private TMP_Text tallyText;
        [SerializeField] private TMP_Text pipsText;
        [SerializeField] private TMP_Text romanText;

        [Header("Optional Instruction")]
        [SerializeField] private TMP_Text instructionText;

        private void OnEnable()
        {
            GameEvents.RunGenerated += OnRunGenerated;
        }

        private void OnDisable()
        {
            GameEvents.RunGenerated -= OnRunGenerated;
        }

        private void Start()
        {
            RunState run = GameRunManager.Run;

            if (run != null &&
                run.luckyNumber >= 1 &&
                run.luckyNumber <= 9)
            {
                UpdateSampler(run.luckyNumber);
            }
        }

        private void OnRunGenerated(RunState run)
        {
            if (run == null)
                return;

            UpdateSampler(run.luckyNumber);
        }

        private void UpdateSampler(int luckyNumber)
        {
            if (luckyNumber < 1 || luckyNumber > 9)
                return;

            if (marksText != null)
            {
                marksText.text =
                    OmenMotifFormatter.Format(
                        luckyNumber,
                        CountPresentation.Marks);
            }

            if (tallyText != null)
            {
                tallyText.text =
                    OmenMotifFormatter.Format(
                        luckyNumber,
                        CountPresentation.Tally);
            }

            if (pipsText != null)
            {
                pipsText.text =
                    OmenMotifFormatter.Format(
                        luckyNumber,
                        CountPresentation.Pips);
            }

            if (romanText != null)
            {
                romanText.text =
                    OmenMotifFormatter.Format(
                        luckyNumber,
                        CountPresentation.Roman);
            }

            if (instructionText != null)
            {
                instructionText.text =
                    "Four forms. One number.\n" +
                    "Three omens bear the matching sign.";
            }

            Debug.Log(
                "[SAMPLER] Updated clue representations.");
        }
    }
}
