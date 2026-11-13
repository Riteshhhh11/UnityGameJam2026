
using UnityEngine;

namespace LuckyNumber
{
    [RequireComponent(typeof(AudioSource))]
    public class HauntingAmbienceController : MonoBehaviour
    {
        [Header("Player")]
        [SerializeField] private Transform player;

        [Header("Random Supernatural Sounds")]
        [SerializeField] private AudioClip[] runningFootsteps;
        [SerializeField] private AudioClip[] whispers;
        [SerializeField] private AudioClip[] breakingSounds;

        [Header("Sound Frequency")]
        [SerializeField, Min(0.1f)]
        private float minimumDelay = 15f;

        [SerializeField, Min(0.1f)]
        private float maximumDelay = 30f;

        [SerializeField, Min(0f)]
        private float firstSoundDelay = 6f;

        [Header("Sound Position")]
        [SerializeField, Min(0.5f)]
        private float minimumDistance = 3f;

        [SerializeField, Min(1f)]
        private float maximumDistance = 9f;

        [Header("Sound Variation")]
        [SerializeField, Range(0f, 1f)]
        private float soundVolume = 0.65f;

        [SerializeField]
        private Vector2 pitchRange =
            new Vector2(0.96f, 1.04f);

        private AudioSource _source;
        private bool _hauntingActive;
        private float _nextSoundTime;
        private int _lastCategory = -1;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();

            _source.playOnAwake = false;
            _source.loop = false;
            _source.spatialBlend = 1f;
            _source.dopplerLevel = 0f;
        }

        private void Update()
        {
            RunState run = GameRunManager.Run;

            bool haunting =
                run != null &&
                (run.Phase == RunPhase.Haunting ||
                 run.Phase == RunPhase.Exorcism);

            if (!haunting || player == null)
            {
                StopHauntingAudio();
                return;
            }

            if (!_hauntingActive)
            {
                _hauntingActive = true;

                _nextSoundTime =
                    Time.time + firstSoundDelay;

                Debug.Log(
                    "[AMBIENCE] Supernatural activity started.");

                return;
            }

            if (Time.time < _nextSoundTime)
                return;

            if (_source.isPlaying)
                return;

            PlayRandomSound();
        }

        private void PlayRandomSound()
        {
            int category;
            AudioClip clip = ChooseClip(out category);

            if (clip == null)
            {
                _nextSoundTime = Time.time + 5f;
                return;
            }

            PositionSoundNearPlayer(category);

            _source.Stop();
            _source.clip = clip;

            _source.volume = soundVolume;

            _source.pitch = Random.Range(
                Mathf.Min(pitchRange.x, pitchRange.y),
                Mathf.Max(pitchRange.x, pitchRange.y));

            _source.Play();

            float clipDuration =
                clip.length /
                Mathf.Max(0.01f, _source.pitch);

            float delay = Random.Range(
                Mathf.Min(minimumDelay, maximumDelay),
                Mathf.Max(minimumDelay, maximumDelay));

            _nextSoundTime =
                Time.time + clipDuration + delay;

            _lastCategory = category;

            Debug.Log(
                $"[AMBIENCE] Played {clip.name} " +
                $"near player. Category: {category}");
        }

        private AudioClip ChooseClip(out int chosenCategory)
        {
            // Mostly footsteps or whispers.
            // Breaking sounds happen less often.
            int roll = Random.Range(0, 100);

            int firstCategory =
                roll < 40 ? 0 :
                roll < 85 ? 1 : 2;

            // Prefer a different type from the last cue.
            if (firstCategory == _lastCategory)
            {
                firstCategory = (firstCategory + 1) % 3;
            }

            // Find a category that has clips assigned.
            for (int attempt = 0; attempt < 3; attempt++)
            {
                int category = (firstCategory + attempt) % 3;

                AudioClip[] clips =
                    category == 0 ? runningFootsteps :
                    category == 1 ? whispers :
                                    breakingSounds;

                if (clips == null || clips.Length == 0)
                    continue;

                int start = Random.Range(0, clips.Length);

                for (int i = 0; i < clips.Length; i++)
                {
                    AudioClip clip =
                        clips[(start + i) % clips.Length];

                    if (clip != null)
                    {
                        chosenCategory = category;
                        return clip;
                    }
                }
            }

            chosenCategory = -1;
            return null;
        }

        private void PositionSoundNearPlayer(int category)
        {
            float angle = Random.Range(0f, 360f);

            Vector3 direction =
                Quaternion.Euler(0f, angle, 0f) *
                Vector3.forward;

            float distance = Random.Range(
                Mathf.Min(minimumDistance, maximumDistance),
                Mathf.Max(minimumDistance, maximumDistance));

            Vector3 position =
                player.position + direction * distance;

            // Footsteps near the floor, whispers at
            // head height, breaking sounds slightly above.
            float height =
                category == 0 ? 0.15f :
                category == 1 ? 1.45f : 1.0f;

            position.y = player.position.y + height;

            transform.position = position;
        }

        private void StopHauntingAudio()
        {
            if (_hauntingActive)
            {
                _source.Stop();
                _source.clip = null;

                _hauntingActive = false;
                _nextSoundTime = 0f;
                _lastCategory = -1;
            }
        }

        private void OnDisable()
        {
            if (_source != null)
            {
                _source.Stop();
                _source.clip = null;
            }

            _hauntingActive = false;
        }
    }
}
