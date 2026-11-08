using UnityEngine;
using UnityEngine.Serialization;

namespace  LuckyNumber
{
    [CreateAssetMenu(fileName = "OmenArchetype", menuName = "Lucky Number/Omens/Omen Archetype")]
    public class OmenArchetype : ScriptableObject
    {
        [Header("Identity")]
        [Range(0, 8)]
        [SerializeField] private int omenId;

        [SerializeField] private string roomId = "Entry";

        [Header("Clue")] [SerializeField] private string primaryMotif = "Notches";

        [SerializeField] private CountPresentation[] allowedPresentations =
        {
            CountPresentation.Marks,
            CountPresentation.Tally,
            CountPresentation.Pips,
            CountPresentation.Roman
        };

        [Header("Visuals")] 
        [SerializeField] private GameObject propPrefab;

        [SerializeField] private Mesh itemMesh;

        public int OmenId => omenId;
        public string RoomId => roomId;
        public string PrimaryMotif => primaryMotif;

        public bool Allows(CountPresentation presentation, int count)
        {
            if(count == 1 && presentation == CountPresentation.Tally)
            {
                return false;
            }

            if (allowedPresentations == null)
            {
                return false;
            }

            foreach (var allowed in allowedPresentations )
            {
                if (allowed == presentation)
                {
                    return true;
                }
            }
            return false;
        }
    }

}
