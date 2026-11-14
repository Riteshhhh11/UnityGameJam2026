<<<<<<< HEAD
﻿
using UnityEngine;

namespace LuckyNumber
{
    [DisallowMultipleComponent]
    public class AltarSurfaceSnap : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Transform surfacePoint;
        [SerializeField] private Transform offeringHolder;

        [Header("Placement")]
        [SerializeField, Min(0f)]
        private float surfaceGap = 0.015f;

        [SerializeField]
        private bool centreOnSurface = true;

        private Transform _lastOffering;

        private void LateUpdate()
        {
            if (surfacePoint == null || offeringHolder == null)
                return;

            // Find the currently placed offering.
            // The holder must contain the offering as a child.
            Transform offering = null;

            for (int i = 0; i < offeringHolder.childCount; i++)
            {
                Transform child = offeringHolder.GetChild(i);

                if (child.gameObject.activeInHierarchy &&
                    HasMesh(child))
                {
                    offering = child;
                    break;
                }
            }

            if (offering == _lastOffering)
                return;

            _lastOffering = offering;

            if (offering != null)
                SnapToSurface(offering);
        }

        public void SnapToSurface(Transform offering)
        {
            if (offering == null || surfacePoint == null)
                return;

            Renderer[] renderers =
                offering.GetComponentsInChildren<Renderer>();

            Bounds bounds = default;
            bool foundMesh = false;

            foreach (Renderer renderer in renderers)
            {
                // Exclude particle systems and visual effects.
                if (!(renderer is MeshRenderer) &&
                    !(renderer is SkinnedMeshRenderer))
                    continue;

                if (!foundMesh)
                {
                    bounds = renderer.bounds;
                    foundMesh = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            if (!foundMesh)
            {
                Debug.LogWarning(
                    "[ALTAR] Offering has no visible mesh.",
                    offering);
                return;
            }

            Vector3 position = offering.position;

            if (centreOnSurface)
            {
                position.x +=
                    surfacePoint.position.x - bounds.center.x;

                position.z +=
                    surfacePoint.position.z - bounds.center.z;
            }

            // Align the actual bottom of the mesh with
            // the visible tabletop, not the collider.
            position.y +=
                surfacePoint.position.y
                - bounds.min.y
                + surfaceGap;

            offering.position = position;
        }

        private static bool HasMesh(Transform root)
        {
            return root.GetComponentInChildren<MeshRenderer>() != null ||
                   root.GetComponentInChildren<SkinnedMeshRenderer>() != null;
        }

        private void OnDisable()
        {
            _lastOffering = null;
        }
    }
}
=======
﻿namespace LuckyNumber
{
    public class AltarSurfaceSnap
    {
        
    }
}
>>>>>>> a89e44b590122cfd5632e3bccd2d1337f210a0d7
