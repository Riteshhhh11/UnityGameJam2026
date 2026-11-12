using UnityEngine;
///Script goes to each Room_Entry, Room_Hall, Ritual_Room
namespace LuckyNumber
{
    [RequireComponent(typeof(Collider))]
    public class GhostRoom : MonoBehaviour
    {
        [SerializeField] private Transform patrolPoint;
        
        public Vector3 patrolPosition => 
            patrolPoint != null ? patrolPoint.position : transform.position;

        public bool Contains(Vector3 position)
        {
            return GetComponent<Collider>().bounds.Contains(position);
        }

    }
}