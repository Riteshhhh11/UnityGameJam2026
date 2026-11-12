using UnityEngine;

namespace LuckyNumber
{
    [DisallowMultipleComponent]
    public class EscapeSearchable : MonoBehaviour
    {
        [Header("Container Data")]
        [SerializeField] private int containerId = -1;
        [SerializeField] private string displayName = "Drawer";

        [Header("Optional Audio")]
        [SerializeField] private AudioSource searchSound;
        [SerializeField] private AudioSource keyFoundSound;

        public int ContainerId => containerId;

        public string DisplayName =>
            string.IsNullOrWhiteSpace(displayName)
                ? gameObject.name
                : displayName;

        public bool Searched { get; private set; }

        public void ResetForRun()
        {
            Searched = false;
        }

        public void CompleteSearch(bool foundKey)
        {
            StopSearchAudio();
            if (Searched)
                return;

            Searched = true;
            
            if (foundKey && keyFoundSound != null)
                keyFoundSound.Play();
        }
        
        public void StartSearchAudio()
        {
            if (searchSound != null && !searchSound.isPlaying)
            {
                searchSound.Play();
            }
        }

        public void StopSearchAudio()
        {
            if (searchSound != null && searchSound.isPlaying)
            {
                searchSound.Stop();
            }
        }

    }
}