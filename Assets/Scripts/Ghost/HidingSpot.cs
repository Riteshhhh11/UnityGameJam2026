using UnityEngine;
///Scripts goes on the objects where player can hide
namespace LuckyNumber
{
    public class HidingSpot : MonoBehaviour
    {
        [SerializeField] private Transform hiddenPoint;
        [SerializeField] private Transform exitPoint;
        
        public Transform HiddenPoint => hiddenPoint;
        public Transform ExitPoint => exitPoint;
    }
}