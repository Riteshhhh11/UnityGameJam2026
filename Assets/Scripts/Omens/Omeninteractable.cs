using UnityEngine;
using TMPro;
using System.Text;

namespace LuckyNumber
{
    public enum OmenState
    {
        Dormant,
        Sensed,
        Inspecting,
        Revealed,
        Emptied
    }

    public class OmenInteractable : MonoBehaviour
    {
        [Header("Identity")]
        [Range(0,8)]
        [SerializeField] private int omenId;
        
        [SerializeField] private OmenArchetype archetype;
        
        [TextArea]
        [SerializeField] private string itemDescription;
        
        [Header("Existing Scene Objects")]
        [SerializeField] private GameObject itemVisualRoot;
        [SerializeField] private Collider interationCollider;
        [SerializeField] private TMP_Text motifText;

        [SerializeField] private float rotationSensitivity = 0.2f;
        private float _inspectYaw;
        private float _inspectPitch;
        private float _inspectionBaseDistance;
        
        
        [Header("Inspection Preview")]
        [SerializeField, Min(0.35f)]
        private float inspectionDistance = 0.7f;

        [SerializeField, Range(0.2f, 0.65f)]
        private float inspectionScreenFraction = 0.48f;

        [SerializeField]
        private Vector3 inspectionRotationEuler = Vector3.zero;

        private Camera _inspectionCamera;
        private Vector3 _fittedPreviewScale;


        public int OmenId => omenId;
        public OmenState State { get; private set; }
        public bool HasBeenInspected => _hasBeenInspected;
        public bool Caninspect => _configured && !_collected && State != OmenState.Inspecting;
        public string Description => itemDescription;

        private int _count;
        private CountPresentation _presentation;
        
        private bool _configured;
        private bool _hasBeenInspected;
        private bool _collected;
        private bool _viewOpen;
        
        private Transform _originParent;
        private Vector3 _originPosition;
        private Quaternion _originRotation;
        private Vector3 _originScale;
        
        [Header("Inventory")]
        [SerializeField] private Sprite inventoryIcon;
        public Sprite InventoryIcon => inventoryIcon;
        public bool IsCollected => _collected;

        private Vector3 _sceneOriginPosition;
        private Quaternion _sceneOriginRotation;

        private bool _onAltar;
        private Transform _preAltarParent;
        private Vector3 _preAltarLocalPosition;
        private Quaternion _preAltarLocalRotation;
        private Vector3 _preAltarLocalScale;

        private void Awake()
        {
            // Store the original scene position and rotation for returning the item to its original state
            _sceneOriginPosition = transform.position;
            _sceneOriginRotation = transform.rotation;
        }

        private void OnEnable()
        {
            GameEvents.RunGenerated += Configure;
        }

        private void Start()
        {
            RunState run = GameRunManager.Run;
            if (run != null && run.itemCounts != null && run.itemCounts.Length == 9)
            {
                Configure(run);
            }
        }
        private void OnDisable()
        {
            GameEvents.RunGenerated -= Configure;
        }

        private void Configure(RunState run)
        {
            if (archetype == null ||
                archetype.OmenId != omenId ||
                itemVisualRoot == null ||
                motifText == null ||
                run.itemCounts == null ||
                run.itemCounts.Length != 9 ||
                run.itemPresentation == null ||
                run.itemPresentation.Length != 9)
            {
                Debug.LogError(
                    $"[OMEN {omenId}] Invalid configuration.");
                return;
            }

            _count = run.itemCounts[omenId];
            _presentation = run.itemPresentation[omenId];

            motifText.text =
                OmenMotifFormatter.Format(_count, _presentation);
            motifText.enabled = false;

            _configured = true;
            _hasBeenInspected = false;
            _collected = false;
            State = OmenState.Dormant;
            transform.SetPositionAndRotation(_sceneOriginPosition, _sceneOriginRotation);
            itemVisualRoot.SetActive(true);
            if (interationCollider != null)
            {
                interationCollider.enabled = true;
            }
        }

        public void PlayerEntered()
        {
            if (!Caninspect)
            {
                return;
            }

            if (State == OmenState.Dormant)
            {
                State = OmenState.Sensed;
                GameEvents.RaiseOmenSensed(omenId);
            }
        }

        public void PlayerLeft()
        {
            if (State == OmenState.Sensed)
            {
                State = OmenState.Dormant;
            }
        }
        
private void SetupInspectionPreview(Camera camera)
{
    _inspectionCamera = camera;

    Transform item = itemVisualRoot.transform;

    // Move the visual model under the camera.
    item.SetParent(camera.transform, false);

    item.localPosition = Vector3.zero;
    item.localRotation =
        Quaternion.Euler(inspectionRotationEuler);

    item.localScale = _originScale;

    _inspectYaw = 0f;
    _inspectPitch = 0f;

    float distance = Mathf.Max(
        inspectionDistance,
        camera.nearClipPlane + 0.4f);

    // Calculate a suitable object size for this camera.
    float visibleHeight =
        2f * distance *
        Mathf.Tan(
            camera.fieldOfView *
            Mathf.Deg2Rad * 0.5f);

    float visibleWidth =
        visibleHeight * camera.aspect;

    float desiredDiameter =
        Mathf.Min(visibleHeight, visibleWidth) *
        inspectionScreenFraction;

    if (TryGetVisualBounds(out Bounds bounds))
    {
        // Include all three dimensions so the item
        // still fits when the player rotates it.
        float actualDiameter = bounds.size.magnitude;

        if (actualDiameter > 0.0001f)
        {
            float fitFactor =
                desiredDiameter / actualDiameter;

            item.localScale =
                _originScale * fitFactor;
        }
    }
    else
    {
        Debug.LogWarning(
            $"[OMEN {omenId}] No visible mesh renderer " +
            "found for inspection preview.");
    }

    _fittedPreviewScale = item.localScale;

    CenterInspectionPreview();
}

private bool TryGetVisualBounds(out Bounds bounds)
{
    bounds = new Bounds();
    bool found = false;

    Renderer[] renderers =
        itemVisualRoot.GetComponentsInChildren<Renderer>(true);

    foreach (Renderer renderer in renderers)
    {
        if (renderer == null ||
            !renderer.enabled ||
            !renderer.gameObject.activeInHierarchy)
        {
            continue;
        }

        // Only use the actual 3D model.
        if (!(renderer is MeshRenderer) &&
            !(renderer is SkinnedMeshRenderer))
        {
            continue;
        }

        // Don't include the omen's motif text
        // in the model fitting calculation.
        if (motifText != null &&
            (renderer.transform == motifText.transform ||
             renderer.transform.IsChildOf(
                 motifText.transform)))
        {
            continue;
        }

        if (!found)
        {
            bounds = renderer.bounds;
            found = true;
        }
        else
        {
            bounds.Encapsulate(renderer.bounds);
        }
    }

    return found;
}

private void CenterInspectionPreview()
{
    if (_inspectionCamera == null ||
        itemVisualRoot == null)
    {
        return;
    }

    Transform item = itemVisualRoot.transform;

    float distance = Mathf.Max(
        inspectionDistance,
        _inspectionCamera.nearClipPlane + 0.4f);

    Vector3 targetCenter =
        new Vector3(0f, -0.03f, distance);

    // Calculate the model's centre without relying
    // on the imported object's pivot position.
    item.localPosition = Vector3.zero;

    if (TryGetVisualBounds(out Bounds bounds))
    {
        Vector3 currentCenter =
            _inspectionCamera.transform.InverseTransformPoint(
                bounds.center);

        item.localPosition =
            targetCenter - currentCenter;
    }
    else
    {
        item.localPosition = targetCenter;
    }
}


        public bool BeginInspection(Camera PlayerCamera)
        {
            if(!Caninspect || PlayerCamera == null)
            {
                return false;
            }
            State = OmenState.Inspecting;
            if (!_hasBeenInspected)
            {
                _hasBeenInspected = true;
                if (GameRunManager.Run != null)
                {
                    GameRunManager.Run.omensInspected++;
                }
                GameEvents.RaiseOmenFirstInspected(omenId);
                Debug.Log(
                    $"[OMEN {omenId}] First inspection. " +
                    "+5 Threat event published.");
            }
            else
            {
                Debug.Log(
                    $"[OMEN {omenId}] Reinspection is free.");
            }
            Transform item = itemVisualRoot.transform;

            _originParent = item.parent;
            _originPosition = item.localPosition;
            _originRotation = item.localRotation;
            _originScale = item.localScale;
            
            SetupInspectionPreview(PlayerCamera);
            motifText.enabled = true;
            _viewOpen = true;
            return true;
        }

        public void RotateItem(Vector2 mouseDelta)
        {
            if (!_viewOpen)
                return;

            _inspectYaw +=
                mouseDelta.x * rotationSensitivity;

            _inspectPitch -=
                mouseDelta.y * rotationSensitivity;

            Quaternion baseRotation =
                Quaternion.Euler(inspectionRotationEuler);

            Quaternion yaw =
                Quaternion.AngleAxis(
                    _inspectYaw, Vector3.up);

            Quaternion pitch =
                Quaternion.AngleAxis(
                    _inspectPitch, Vector3.right);

            itemVisualRoot.transform.localRotation =
                baseRotation * yaw * pitch;

            CenterInspectionPreview();
        }

        public void SetZoom(float zoom)
        {
            if (!_viewOpen)
                return;

            zoom = Mathf.Clamp01(zoom);

            // Enlarge the model rather than pushing it
            // towards the camera or nearby furniture.
            float multiplier =
                Mathf.Lerp(1f, 1.35f, zoom);

            itemVisualRoot.transform.localScale =
                _fittedPreviewScale * multiplier;

            CenterInspectionPreview();
        }
        
        public void MarkCollected()
        {
            EndInspection();
            _collected = true;
            State = OmenState.Emptied;
            
            //Storing the original scene object
            itemVisualRoot.SetActive(false);
            if (interationCollider != null)
            {
                interationCollider.enabled = false;
            }
        }

        public void ReturnToOrigin()
        {
            if (_onAltar)
            {
                ReturnAltarItemToInventory();
            }

            if (_viewOpen)
            {
                EndInspection();
            }
            transform.SetPositionAndRotation(_sceneOriginPosition, _sceneOriginRotation); 
            _collected = false;
            State = OmenState.Revealed;
            itemVisualRoot.SetActive(true);
            if(interationCollider != null)
            {
                interationCollider.enabled = true;
            }
        }

        private static string BuildMotif(int count, CountPresentation presentation)
        {
            switch (presentation)
            {
                case CountPresentation.Roman:
                    string[] roman =
                    {
                        "", "I", "II", "III", "IV",
                        "V", "VI", "VII", "VIII", "IX"
                    };
                    return roman[count];
                
                    case  CountPresentation.Tally:
                {
                    StringBuilder tally = new StringBuilder();

                    for (int i = 0; i < count / 5; i++)
                        tally.Append("||||/ ");

                    tally.Append('|', count % 5);
                    return tally.ToString().Trim();
                }
                case CountPresentation.Pips:
                    return RepeatedMotif("●", count);
                
                default:
                    return RepeatedMotif("|", count);
            }
        }
        
        public void EndInspection()
        {
            if (!_viewOpen)
            {
                return;
            }

            Transform item = itemVisualRoot.transform;
            
            item.SetParent(_originParent, false);
            item.localPosition = _originPosition;
            item.localRotation = _originRotation;
            item.localScale = _originScale;
            if (_collected)
            {
                itemVisualRoot.SetActive(false);
            }
            _viewOpen = false;
            State = _collected ? OmenState.Emptied : OmenState.Revealed;
        }

        private static string RepeatedMotif(string symbol, int count)
        {
            StringBuilder result = new StringBuilder();
            for (int i = 0; i < count; i++)
            {
                if (i > 0)
                {
                    result.Append(i % 3 == 0 ? "\n" : "");
                }
                result.Append(symbol);
            }
            return result.ToString();
        }
        
        public bool BeginInventoryInspection(Camera playerCamera)
        {
            _inspectionBaseDistance = 2f;
            if (!_configured || !_collected ||
                _viewOpen || playerCamera == null)
            {
                return false;
            }
            itemVisualRoot.SetActive(true);

            Transform item = itemVisualRoot.transform;
            
            _originParent = item.parent;
            _originPosition = item.localPosition;
            _originRotation = item.localRotation;
            _originScale = item.localScale;
            
            SetupInspectionPreview(playerCamera);
            
            motifText.enabled = true;

            _inspectYaw = 0f;
            _inspectPitch = 0f;
            _viewOpen = true;
            Debug.Log(
                $"[INVENTORY] Inspecting held omen {omenId}");
            return true;
        }

        public bool DropAt(Vector3 worldPos)
        {
            if (!_collected)
            {
                return false;
            }

            if (_viewOpen)
            {
                EndInspection();
            }
            transform.position = worldPos;
            _collected = false;
            State = OmenState.Revealed;
            
            itemVisualRoot.SetActive(true);
            if(interationCollider != null)
            {
                interationCollider.enabled = true;
            }
            Debug.Log($"[OMEN {omenId}] Dropped into world.");
            return true;
        }

        public bool PlacedOnAltar(Transform anchor)
        {
            if (!_collected || _viewOpen ||
                _onAltar || anchor == null)
            {
                return false;
            }
            
            Transform item = itemVisualRoot.transform;

            _preAltarParent = item.parent;
            _preAltarLocalPosition = item.localPosition;
            _preAltarLocalRotation = item.localRotation;
            _preAltarLocalScale = item.localScale;
            
            item.SetParent(anchor, false);
            item.localPosition = Vector3.zero;
            item.localRotation = Quaternion.identity;
            item.localScale = _preAltarLocalScale;
            
            itemVisualRoot.SetActive(true);
            motifText.enabled = true;
            _onAltar = true;
            
            return true;
        }

        public bool ReturnAltarItemToInventory()
        {
            if (!_onAltar)
            {
                return false;
            }
            
            Transform item = itemVisualRoot.transform;
            
            item.SetParent(_preAltarParent, false);
            item.localPosition = _preAltarLocalPosition;
            item.localRotation = _preAltarLocalRotation;
            item.localScale = _preAltarLocalScale;
            
            itemVisualRoot.SetActive(false);
            _onAltar = false;
            
            return true;
        }
    }
}