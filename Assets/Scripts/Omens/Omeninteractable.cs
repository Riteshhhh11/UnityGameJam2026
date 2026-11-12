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
            
            item.SetParent(PlayerCamera.transform, false);
            _inspectionBaseDistance = 2f;
            item.localPosition = new Vector3(0, 0, _inspectionBaseDistance);
            _inspectYaw = 0f;
            _inspectPitch = 0f;
            item.localRotation = Quaternion.identity;
            item.localScale = _originScale;
            motifText.enabled = true;
            _viewOpen = true;
            return true;
        }

        public void RotateItem(Vector2 mouseDelta)
        {
            if (!_viewOpen)
            {
                return;
            }
            _inspectYaw += mouseDelta.x * rotationSensitivity;
            _inspectPitch -= mouseDelta.y * rotationSensitivity;
            //_inspectPitch = Mathf.Clamp(_inspectPitch, -85f, 85f);
            Quaternion horizontalRotation = Quaternion.AngleAxis(_inspectYaw, Vector3.up);
            Quaternion verticalRotation = Quaternion.AngleAxis(_inspectPitch, Vector3.right);
            itemVisualRoot.transform.localRotation = horizontalRotation * verticalRotation;
        }

        public void SetZoom(float zoom)
        {
            if (!_viewOpen)
                return;

            float clampedZoom = Mathf.Clamp01(zoom);

            float distance = Mathf.Lerp(
                _inspectionBaseDistance,
                _inspectionBaseDistance / 1.5f,
                clampedZoom
            );

            itemVisualRoot.transform.localPosition =
                new Vector3(0f, 0f, distance);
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
            
            item.SetParent(playerCamera.transform, false);
            
            item.localPosition = new Vector3(0f, 0f, _inspectionBaseDistance); 
            item.localRotation = Quaternion.identity;
            item.localScale = _originScale;
            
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