using UnityEngine;

namespace LuckyNumber
{
    public class OmenProximitySensor : MonoBehaviour
    {
        [SerializeField] private OmenInteractable omen;

        private void OnTriggerEnter(Collider other)
        {
            OmenPlayerInteractor player =
                other.GetComponentInParent<OmenPlayerInteractor>();

            if (player == null || omen == null)
                return;

            omen.PlayerEntered();
            player.RegisterNearbyOmen(omen);
        }

        private void OnTriggerExit(Collider other)
        {
            OmenPlayerInteractor player =
                other.GetComponentInParent<OmenPlayerInteractor>();

            if (player == null || omen == null)
                return;

            omen.PlayerLeft();
            player.UnregisterNearbyOmen(omen);
        }
    }
}