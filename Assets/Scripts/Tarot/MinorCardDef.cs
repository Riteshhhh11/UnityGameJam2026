using UnityEngine;

namespace LuckyNumber
{        
    [CreateAssetMenu(fileName = "MinorCard",  menuName = "Lucky Number/Tarot/ Minor Card")]
    
    public class MinorCardDef : ScriptableObject
    {
        [Range(1, 9)] [SerializeField] private int value = 1;
        
        [Header("Card Artwork")]
        [SerializeField] private Sprite cupsArt;
        [SerializeField] private Sprite wandsArt;
        [SerializeField] private Sprite swordsArt;
        [SerializeField] private Sprite pentaclesArt;
        
        public int Value => value;

        public string RankName => value switch
        {
            1 => "Ace",
            2 => "Two",
            3 => "Three",
            4 => "Four",
            5 => "Five",
            6 => "Six",
            7 => "Seven",
            8 => "Eight",
            9 => "Nine",
            _ => "Unknown",
        };

        public Sprite GetArtwork(MinorSuit suit)
        {
            return suit switch
            {
                MinorSuit.Cups => cupsArt,
                MinorSuit.Wands => wandsArt,
                MinorSuit.Swords => swordsArt,
                MinorSuit.Pentacles => pentaclesArt,
                _ => null
            };
        }
    }
}

