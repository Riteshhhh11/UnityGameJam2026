using UnityEngine;
using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;

namespace LuckyNumber
{
    public class GeneratedOmenLayout
    {
        public int seed;
        public int luckyNumber;

        public int[] validOmenIds;
        public int[] itemCounts;
        public CountPresentation[] itemPresentation;
        public int[] echoOmenIds;

        public int keyContainerID;
    }

    public static class SeedValidator
    {
        public static bool Check(GeneratedOmenLayout layout, OmenArchetype[] omensById,
            KeyContainerSet keySet, string ritualHallRoomId, out string error, Func<int, bool> canReachAltar = null)
        {
            error = "";
            if (layout == null || omensById == null ||
                omensById.Length != 9 || keySet == null)
            {
                error = "Missing data for validation.";
                return false;
            }
            
            int n = layout.luckyNumber;

            if (n < 1 || n > 9)
            {
                error = "luckyNumber must be between 1 and 9.";
                return false;
            }
            
            if(layout. validOmenIds == null ||
               layout.validOmenIds.Length != 3 ||
               layout.itemCounts == null ||
               layout.itemCounts.Length != 9 ||
               layout.itemPresentation == null ||
               layout.itemPresentation.Length != 9 ||
               layout.echoOmenIds == null ||
               layout.echoOmenIds.Length != 3)
            {
                error = "validOmenIds must be an array of length 9.";
                return false;
            }
            var validIds = new HashSet<int>();
            
            foreach(int id in layout.validOmenIds)
            {
                if (id < 0 || id >= 9 || !validIds.Add(id))
                {
                    error = $"validOmenIds contains invalid id {id}.";
                    return false;
                }
            }
            
            int validCount = 0;
            int nearMissCount = 0;
            
            int[] decoyFrequency = new int[10];

            for (int id = 0; id < 9; id++)
            {
                int count = layout.itemCounts[id];
                if(omensById[id] == null || count < 1 || count > 9)
                {
                    error = $"itemCounts contains invalid count {count} for id {id}.";
                    return false;
                }
                if (!omensById[id].Allows(
                        layout.itemPresentation[id], count))
                {
                    error = $"Invalid count presentation at omen {id}.";
                    return false;
                }

                bool matchesNumber = count == n;
                bool markedValid = validIds.Contains(id);

                if (matchesNumber != markedValid)
                {
                    error = $"Omen {id} count {count} does not match validOmenIds.";
                    return false;
                }

                if (matchesNumber)
                {
                    validCount++;
                    
                    if(canReachAltar != null && !canReachAltar(id))
                    {
                        error = $"Omen {id} is valid but cannot reach the altar.";
                        return false;
                    }
                }
                else
                {
                    decoyFrequency[count]++;
                    
                    if(decoyFrequency[count] > 2)
                    {
                        error = $"Decoy count {count} appears more than once.";
                        return false;
                    }
                    
                    if(Math.Abs(count - n) == 1)
                    {
                        nearMissCount++;
                    }
                }
            }
            if(validCount != 3 || nearMissCount < 2)
            {
                error = "Validity or near-miss rule failed.";
                return false;
            }

            var echoes = new HashSet<int>();
            
            foreach (int id in layout.echoOmenIds)
            {
                if (id < 0 || id >= 9 || !echoes.Add(id))
                {
                    error = "Invalid or duplicate echo omen.";
                    return false;
                }
            }

            bool validKey = false;
            foreach (var container in keySet.Containers)
            {
                if (container != null &&
                    container.containerId == layout.keyContainerID &&
                    !string.Equals(
                        container.roomId,
                        ritualHallRoomId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    validKey = true;
                    break;
                }
            }
            if (!validKey)
            {
                error = "Key container is missing or forbidden.";
                return false;
            }

            return true;
        }
    }

}
