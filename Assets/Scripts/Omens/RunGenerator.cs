using System;
using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    public class RunGenerator : MonoBehaviour
    {
        [Header("Omen Catalogue")]
        [SerializeField] private OmenArchetype[] omens =
            new OmenArchetype[9];

        [SerializeField] private KeyContainerSet keyContainers;

        [SerializeField] private string ritualHallRoomId =
            "RitualHall";

        [Header("Seed Testing")]
        [SerializeField] private bool useFixedSeed;
        [SerializeField] private int fixedSeed = 12345;

        private OmenArchetype[] _omensById =
            new OmenArchetype[9];

        // Tracks repeated-valid rooms across recent runs.
        private readonly Queue<HashSet<string>> _roomHistory =
            new Queue<HashSet<string>>();

        private void OnEnable()
        {
            GameEvents.CardsChosen += OnCardsChosen;
        }

        private void OnDisable()
        {
            GameEvents.CardsChosen -= OnCardsChosen;
        }

        private void OnCardsChosen(RunState state)
        {
            if (state == null ||
                state != GameRunManager.Run ||
                state.Phase != RunPhase.Generate)
                return;

            if (!ValidateCatalogue(out string error))
            {
                Debug.LogError("[GENERATOR] " + error);
                return;
            }

            int initialSeed = useFixedSeed
                ? fixedSeed
                : UnityEngine.Random.Range(1, int.MaxValue);

            for (int attempt = 0; attempt < 1000; attempt++)
            {
                int candidateSeed = unchecked(initialSeed + attempt);

                GeneratedOmenLayout layout =
                    GenerateLayout(candidateSeed, state.luckyNumber);

                if (!SeedValidator.Check(
                    layout,
                    _omensById,
                    keyContainers,
                    ritualHallRoomId,
                    out string validationError))
                    continue;

                if (!PassesRoomHistory(layout))
                    continue;

                ApplyToRunState(state, layout);
                RememberValidRooms(layout);

                Debug.Log(
                    $"[GENERATOR] Success | Seed: {state.seed} " +
                    $"| Lucky Number: {state.luckyNumber}"
                );

                GameEvents.RaiseRunGenerated(state);
                return;
            }

            Debug.LogError(
                "[GENERATOR] Could not find a valid seed " +
                "within 1000 attempts. Check omen room assignments."
            );
        }

        private GeneratedOmenLayout GenerateLayout(
            int seed, int luckyNumber)
        {
            System.Random rng = new System.Random(seed);

            int[] shuffledIds = { 0, 1, 2, 3, 4, 5, 6, 7, 8 };
            Shuffle(shuffledIds, rng);

            GeneratedOmenLayout layout = new GeneratedOmenLayout
            {
                seed = seed,
                luckyNumber = luckyNumber,
                validOmenIds = new int[3],
                itemCounts = new int[9],
                itemPresentation = new CountPresentation[9],
                echoOmenIds = new int[3]
            };

            // First three shuffled IDs are valid.
            for (int i = 0; i < 3; i++)
            {
                int id = shuffledIds[i];

                layout.validOmenIds[i] = id;
                layout.itemCounts[id] = luckyNumber;
            }

            // Generate six invalid values.
            int[] decoys = GenerateDecoyCounts(luckyNumber, rng);

            for (int i = 3; i < 9; i++)
            {
                int id = shuffledIds[i];
                layout.itemCounts[id] = decoys[i - 3];
            }

            // Assign a count presentation to every omen.
            for (int id = 0; id < 9; id++)
            {
                layout.itemPresentation[id] =
                    ChoosePresentation(
                        _omensById[id],
                        layout.itemCounts[id],
                        rng
                    );
            }

            // Three independent echo omens.
            int[] echoCandidates = { 0, 1, 2, 3, 4, 5, 6, 7, 8 };
            Shuffle(echoCandidates, rng);

            for (int i = 0; i < 3; i++)
                layout.echoOmenIds[i] = echoCandidates[i];

            // Select one eligible non-omen key container.
            List<KeyContainerEntry> eligible =
                new List<KeyContainerEntry>();

            foreach (var entry in keyContainers.Containers)
            {
                if (!string.Equals(
                    entry.roomId,
                    ritualHallRoomId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    eligible.Add(entry);
                }
            }

            layout.keyContainerID =
                eligible[rng.Next(eligible.Count)].containerId;

            return layout;
        }

        private int[] GenerateDecoyCounts(
            int luckyNumber, System.Random rng)
        {
            List<int> decoys = new List<int>();

            // Guaranteed near misses.
            // N=1 gives 2,2. N=9 gives 8,8.
            int lower = luckyNumber > 1
                ? luckyNumber - 1
                : luckyNumber + 1;

            int upper = luckyNumber < 9
                ? luckyNumber + 1
                : luckyNumber - 1;

            decoys.Add(lower);
            decoys.Add(upper);

            while (decoys.Count < 6)
            {
                List<int> candidates = new List<int>();

                for (int number = 1; number <= 9; number++)
                {
                    if (number == luckyNumber)
                        continue;

                    int occurrences = 0;

                    foreach (int existing in decoys)
                    {
                        if (existing == number)
                            occurrences++;
                    }

                    if (occurrences < 2)
                        candidates.Add(number);
                }

                decoys.Add(
                    candidates[rng.Next(candidates.Count)]
                );
            }

            int[] result = decoys.ToArray();
            Shuffle(result, rng);

            return result;
        }

        private CountPresentation ChoosePresentation(
            OmenArchetype omen,
            int count,
            System.Random rng)
        {
            List<CountPresentation> possible =
                new List<CountPresentation>();

            foreach (CountPresentation presentation in
                     Enum.GetValues(typeof(CountPresentation)))
            {
                if (omen.Allows(presentation, count))
                {
                    possible.Add(presentation);
                }
            }

            return possible[rng.Next(possible.Count)];
        }

        private static void Shuffle<T>(
            T[] array, System.Random rng)
        {
            for (int i = array.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);

                T temp = array[i];
                array[i] = array[j];
                array[j] = temp;
            }
        }

        private void ApplyToRunState(
            RunState state, GeneratedOmenLayout layout)
        {
            state.seed = layout.seed;
            state.validOmenIds = layout.validOmenIds;
            state.itemCounts = layout.itemCounts;
            state.itemPresentation = layout.itemPresentation;
            state.echoOmenIds = layout.echoOmenIds;
            state.keyContainerID = layout.keyContainerID;
        }

        private HashSet<string> GetRepeatedValidRooms(
            GeneratedOmenLayout layout)
        {
            Dictionary<string, int> counts =
                new Dictionary<string, int>(
                    StringComparer.OrdinalIgnoreCase);

            foreach (int id in layout.validOmenIds)
            {
                string room = _omensById[id].RoomId;

                if (!counts.ContainsKey(room))
                    counts[room] = 0;

                counts[room]++;
            }

            HashSet<string> repeated =
                new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

            foreach (var pair in counts)
            {
                if (pair.Value >= 2)
                    repeated.Add(pair.Key);
            }

            return repeated;
        }

        private bool PassesRoomHistory(
            GeneratedOmenLayout layout)
        {
            HashSet<string> current =
                GetRepeatedValidRooms(layout);

            foreach (var previous in _roomHistory)
            {
                foreach (string room in current)
                {
                    if (previous.Contains(room))
                        return false;
                }
            }

            return true;
        }

        private void RememberValidRooms(
            GeneratedOmenLayout layout)
        {
            _roomHistory.Enqueue(GetRepeatedValidRooms(layout));

            // Retain the previous two runs.
            while (_roomHistory.Count > 2)
                _roomHistory.Dequeue();
        }

        private bool ValidateCatalogue(out string error)
        {
            error = "";
            _omensById = new OmenArchetype[9];

            if (omens == null || omens.Length != 9)
            {
                error = "Exactly nine omen archetypes are required.";
                return false;
            }

            foreach (OmenArchetype omen in omens)
            {
                if (omen == null ||
                    omen.OmenId < 0 ||
                    omen.OmenId > 8)
                {
                    error = "Omen reference or ID is invalid.";
                    return false;
                }

                if (_omensById[omen.OmenId] != null)
                {
                    error = $"Duplicate omen ID: {omen.OmenId}";
                    return false;
                }

                if (string.IsNullOrWhiteSpace(omen.RoomId))
                {
                    error = $"Omen {omen.OmenId} needs a room ID.";
                    return false;
                }

                // Every omen must support any possible lucky number.
                bool supportsOne = false;
                bool supportsOtherCounts = false;

                foreach (CountPresentation presentation in
                         Enum.GetValues(typeof(CountPresentation)))
                {
                    supportsOne |= omen.Allows(presentation, 1);
                    supportsOtherCounts |= omen.Allows(presentation, 2);
                }

                if (!supportsOne || !supportsOtherCounts)
                {
                    error = $"Omen {omen.OmenId} has no usable " +
                            "count presentation for all values.";
                    return false;
                }

                _omensById[omen.OmenId] = omen;
            }

            if (keyContainers == null ||
                keyContainers.Containers == null ||
                keyContainers.Containers.Length != 12)
            {
                error = "Exactly twelve key containers are required.";
                return false;
            }

            HashSet<int> containerIds = new HashSet<int>();
            int eligibleCount = 0;

            foreach (var entry in keyContainers.Containers)
            {
                if (entry == null ||
                    entry.containerId < 0 ||
                    !containerIds.Add(entry.containerId) ||
                    string.IsNullOrWhiteSpace(entry.roomId))
                {
                    error = "Invalid or duplicate key container.";
                    return false;
                }

                if (!string.Equals(
                    entry.roomId,
                    ritualHallRoomId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    eligibleCount++;
                }
            }

            if (eligibleCount == 0)
            {
                error = "No key containers outside Ritual Hall.";
                return false;
            }

            return true;
        }

#if UNITY_EDITOR

        [ContextMenu("DEBUG/Validate 1000 Seeds Per Number")]
        private void DebugValidateSeeds()
        {
            if (!ValidateCatalogue(out string error))
            {
                Debug.LogError("[GENERATOR] " + error);
                return;
            }

            for (int number = 1; number <= 9; number++)
            {
                for (int seed = 0; seed < 1000; seed++)
                {
                    GeneratedOmenLayout layout =
                        GenerateLayout(seed, number);

                    if (!SeedValidator.Check(
                        layout,
                        _omensById,
                        keyContainers,
                        ritualHallRoomId,
                        out string reason))
                    {
                        Debug.LogError(
                            $"[TEST] FAILED: N={number}, " +
                            $"Seed={seed}: {reason}"
                        );
                        return;
                    }
                }
            }

            Debug.Log(
                "[TEST] PASSED: 9000 generated layouts validated."
            );
        }

        [ContextMenu("DEBUG/Print Current Layout")]
        private void DebugPrintLayout()
        {
            RunState state = GameRunManager.Run;

            if (!Application.isPlaying ||
                state == null ||
                state.itemCounts == null ||
                state.itemCounts.Length != 9)
            {
                Debug.LogWarning(
                    "[TEST] No generated layout is active."
                );
                return;
            }

            Debug.Log(
                $"[LAYOUT] Seed={state.seed}, " +
                $"Lucky Number={state.luckyNumber}, " +
                $"Key Container={state.keyContainerID}"
            );

            for (int id = 0; id < 9; id++)
            {
                bool valid = Array.IndexOf(
                    state.validOmenIds, id) >= 0;

                bool echo = Array.IndexOf(
                    state.echoOmenIds, id) >= 0;

                Debug.Log(
                    $"[OMEN {id}] Count={state.itemCounts[id]}, " +
                    $"Presentation={state.itemPresentation[id]}, " +
                    $"Valid={valid}, Echo={echo}"
                );
            }
        }

#endif
    }
}