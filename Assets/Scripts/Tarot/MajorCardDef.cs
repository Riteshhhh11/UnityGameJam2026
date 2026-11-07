using UnityEngine;

namespace LuckyNumber
{
    [CreateAssetMenu(fileName =  "MajorCard", menuName = "Lucky Number/Tarot/Major Card")]
    public class MajorCardDef : ScriptableObject 
    {
        [SerializeField] private string cardId = "WheelOfFortune";
        [SerializeField] private string displayName = "Wheel of Fortune";
        [SerializeField] private Sprite artwork;
        
        [Header("Fate Outcomes")]
        [SerializeField] private FateEffectDef uprightEffect;

        [SerializeField] private FateEffectDef reversedEffect; 
        
        public string CardId => cardId;  
        public string DisplayName => displayName;
        public Sprite Artwork => artwork;
        
        public FateEffectDef UprightEffect => uprightEffect;
        public FateEffectDef ReversedEffect => reversedEffect;
    }

}
