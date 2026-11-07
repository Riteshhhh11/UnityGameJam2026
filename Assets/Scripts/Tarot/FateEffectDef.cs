using UnityEngine;

namespace LuckyNumber
{
    public enum FateEffectId
    {
        WheelUpright,
        WheelReversed
    }
    
    [CreateAssetMenu(fileName = "FateEffect", menuName = "Lucky Number/Tarot/Fate Effect")]

    public class FateEffectDef : ScriptableObject
    {
        [SerializeField] private FateEffectId effectId;

        [Min(0f)] 
        [SerializeField] private float ghostDurationSeconds;

        [Min(0f)]
        [SerializeField] private float houseDurationSeconds;

        [SerializeField] private int threatDelta;

        [TextArea] [SerializeField] private string description;

        public FateEffectId EffectId => effectId;
        public float GhostDuration => ghostDurationSeconds;
        public float HouseDuration => houseDurationSeconds;
        public int ThreatDelta => threatDelta;
        public string Description => description;
    }
}

