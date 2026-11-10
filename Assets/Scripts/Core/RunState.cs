//Stores the information belonging to a single game run
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace LuckyNumber
{
    public enum RunPhase
    {
        CardSelect,
        Generate,
        Preparation,
        Haunting,
        Exorcism,
        Ending
    }

    public enum RunEnding
    {
        None,
        Exorcism,
        Escape,
        Death
    }

    public enum MinorSuit
    {
        None,
        Cups,
        Wands,
        Swords,
        Pentacles
    }

    public enum CountPresentation
    {
        Marks,
        Tally,
        Pips,
        Roman
    }

    public enum FateOutcome
    {
        Unrolled,
        Upright,
        Reversed
    }
    
    [Serializable]
    public class RunState
    {
        //Lifecycle
        public RunPhase Phase = RunPhase.CardSelect;
        public RunEnding Ending = RunEnding.None;
        public float ElapsedSeconds;

        //Run Config
        public int seed;
        public int luckyNumber;
        public MinorSuit selectedSuit;
        public string majorCardID = "";

        public int[] validOmenIds = new int[0];
        public int[] itemCounts = new int[0];
        public CountPresentation[] itemPresentation = new CountPresentation[0];
        public int[] echoOmenIds = new int[0];
        public int keyContainerID = -1;
        public FateOutcome majorOutcome = FateOutcome.Unrolled;
        public List<int> collectedOmenIds = new List<int>();

        //Game Progression
        [FormerlySerializedAs("OfferingSubmitted")]
        public int offeringsSubmitted;
        public int ritualProgress;
        public int omensInspected;
        public int uniqueWrongOfferings;
        public bool hasKey;

        public string FormattedTime
        {
            get {
                int seconds = Mathf.FloorToInt(ElapsedSeconds);
                return $"{seconds/ 60:00}:{seconds % 60:00}";
            }
        }
    }

}

