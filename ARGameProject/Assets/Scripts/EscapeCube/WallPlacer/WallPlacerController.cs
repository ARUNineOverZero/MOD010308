using System.Collections;
using System.Collections.Generic;
using EscapeCube.PlayerComponents;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace EscapeCube.WallPlacer
{
    public class WallPlacerController : MonoBehaviour
    {
        public enum PlacementStage
        {
            NotSet = -1,
            ScanningArea = 0,
            SelectGroundHeight = 1,
            PlaceFirstCorner = 2,
            PlaceSecondCorner = 3,
            StageSet = 4
        }

        [Header("References")]
        [SerializeField] private ARRaycastManager _raycastManager;
        [SerializeField] private ARPlaneManager _planeManager;
        [SerializeField] private ARAnchorManager _anchorManager;
        [SerializeField] private Player _player;
        [SerializeField] private Camera _arCamera;
        [SerializeField] private GameObject _worldRoot;
        [SerializeField] private PlayerInputHandler _inputHandler;

        [Header("UI")]
        [SerializeField] private TMP_Text _instructions;
        public TMP_Text Instructions => _instructions;
        public UnityEvent<string> OnInstructionChanged;

        [Header("Instruction Copy")]
        [SerializeField] private string _scanInstruction = "Move your phone slowly to scan the floor until at least a 3m x 3m play area is mapped.";
        [SerializeField] private string _groundHeightInstruction = "Area mapped! Tap on the floor to set the ground height.";
        [SerializeField] private string _firstCornerInstruction = "Tap the floor in the back-right corner of the play area (Player A's corner, to Player B's left).";
        [SerializeField] private string _secondCornerTooSmallInstruction = "Aim at the left corner of Player A's side (red = too small, aim further away until green).";
        [SerializeField] private string _secondCornerValidInstruction = "Area ready! Tap the floor on Player A's left side to place the room.";

        [Header("Prefabs & Visuals")]
        [SerializeField] private GameObject _pointMarkerPrefab;
        [SerializeField] private Material _planeMaterial;
        [SerializeField] private Color _tooSmallColor = new Color(1f, 0.15f, 0.15f, 0.55f);
        [SerializeField] private Color _validColor = new Color(0.15f, 1f, 0.25f, 0.65f);

        [Header("Area & Scan Settings")]
        [SerializeField] private float _minSize = 3f;
        [SerializeField] private float _anchorSpacing = 1.25f;
        [SerializeField] private int _minScanAnchors = 4;
        [SerializeField] private int _maxScanAnchors = 12;
        [SerializeField] private float _maxPlacementRayDistance = 15f;
        [SerializeField] private bool _useCrosshairPreviewOnTap = false;

        private SquareArea _area;
        private PlacementStage _stage = PlacementStage.NotSet;
        public PlacementStage Stage => _stage;

        private readonly List<ARRaycastHit> _hits = new();
        private readonly List<GameObject> _tempMarkers = new();
        private readonly List<ARAnchor> _scanAnchors = new();
        private readonly List<Vector3> _virtualAnchorPositions = new();
        private readonly List<Vector3> _scanPointsScratch = new();

        private GameObject _previewPlane;
        private Material _previewPlaneMaterialInstance;
        private GameObject _cursorMarker;
        private Material _cursorMarkerMaterialInstance;
        private Coroutine _stageRoutine;

        private float _groundHeight;
        private bool _hasGroundHeight;
        private bool _hasPointA;
        private bool _hasValidSecondPreview;
        private ARAnchor _worldRootAnchor;

        private void Awake()
        {
            if (_raycastManager == null && GameManager.Instance != null)
                _raycastManager = GameManager.Instance.RaycastManager;

            if (_planeManager == null && GameManager.Instance != null)
                _planeManager = GameManager.Instance.PlaneManager;

            if (_anchorManager == null && GameManager.Instance != null)
                _anchorManager = GameManager.Instance.AnchorManager;

            if (_player == null && GameManager.Instance != null)
                _player = GameManager.Instance.Player;

            if (_arCamera == null && _player != null)
                _arCamera = _player.Camera;

            if (_inputHandler == null && _player != null)
                _inputHandler = _player.InputHandler;

            if (_worldRoot != null)
                _worldRoot.SetActive(false);
        }

        private void OnEnable()
        {
            if (_inputHandler == null) return;
            RegisterActions();
        }

        private void OnDisable()
        {
            if (_inputHandler != null)
                DeregisterActions();

            StopStageRoutine();
        }

        private void OnDestroy()
        {
            CleanupVisuals();
            ClearScanAnchors();
        }

        private void RegisterActions()
        {
            _inputHandler.OnFingerDown += HandleFingerDown;
            _inputHandler.OnFingerMove += HandleFingerMove;
        }

        private void DeregisterActions()
        {
            _inputHandler.OnFingerDown -= HandleFingerDown;
            _inputHandler.OnFingerMove -= HandleFingerMove;
        }

        public void BeginPlacement()
        {
            CancelPlacement();

            RemoveWorldRootAnchor();

            if (_worldRoot != null)
                _worldRoot.SetActive(false);

            _hasGroundHeight = false;
            _hasPointA = false;
            _hasValidSecondPreview = false;

            if (GameManager.Instance != null)
                GameManager.Instance.SetPlaneVisibility(true);

            SetInstructionsVisible(true);
            EnterStage(PlacementStage.ScanningArea);
        }

        public void CancelPlacement()
        {
            StopStageRoutine();
            _stage = PlacementStage.NotSet;
            _hasGroundHeight = false;
            _hasPointA = false;
            _hasValidSecondPreview = false;
            CleanupVisuals();
            ClearScanAnchors();
            SetInstructionsVisible(false);
        }

        public void StepBack()
        {
            switch (_stage)
            {
                case PlacementStage.PlaceSecondCorner:
                    _hasPointA = false;
                    _hasValidSecondPreview = false;
                    DestroyPreview();
                    ClearMarkers();
                    EnterStage(PlacementStage.PlaceFirstCorner);
                    break;

                case PlacementStage.PlaceFirstCorner:
                    _hasGroundHeight = false;
                    DestroyCursorMarker();
                    if (GameManager.Instance != null)
                        GameManager.Instance.SetPlaneVisibility(true);
                    EnterStage(PlacementStage.SelectGroundHeight);
                    break;

                case PlacementStage.SelectGroundHeight:
                    EnterStage(PlacementStage.ScanningArea);
                    break;
            }
        }

        [ContextMenu("Skip Scan (Debug)")]
        private void DebugSkipScan()
        {
            if (_stage == PlacementStage.ScanningArea)
                EnterStage(PlacementStage.SelectGroundHeight);
        }

        private void EnterStage(PlacementStage nextStage)
        {
            StopStageRoutine();
            _stage = nextStage;

            switch (_stage)
            {
                case PlacementStage.ScanningArea:
                    SetInstruction(_scanInstruction);
                    _stageRoutine = StartCoroutine(ScanAreaRoutine());
                    break;

                case PlacementStage.SelectGroundHeight:
                    if (GameManager.Instance != null)
                        GameManager.Instance.SetPlaneVisibility(true);
                    SetInstruction(_groundHeightInstruction);
                    break;

                case PlacementStage.PlaceFirstCorner:
                    if (GameManager.Instance != null)
                        GameManager.Instance.SetPlaneVisibility(false);
                    SetInstruction(_firstCornerInstruction);
                    _stageRoutine = StartCoroutine(FirstCornerPreviewRoutine());
                    break;

                case PlacementStage.PlaceSecondCorner:
                    SetInstruction(_secondCornerTooSmallInstruction);
                    _stageRoutine = StartCoroutine(SecondCornerPreviewRoutine());
                    break;

                case PlacementStage.StageSet:
                    SetInstructionsVisible(false);
                    break;
            }
        }

        private void HandleFingerDown(PlayerInputHandler.FingerData finger)
        {
            if (finger.fingerId != 0)
                return;

            switch (_stage)
            {
                case PlacementStage.SelectGroundHeight:
                    HandleSelectGroundHeightTap(finger.position);
                    break;

                case PlacementStage.PlaceFirstCorner:
                    HandleFirstCornerTap(finger.position);
                    break;

                case PlacementStage.PlaceSecondCorner:
                    HandleSecondCornerTap(finger.position);
                    break;
            }
        }

        private void HandleFingerMove(PlayerInputHandler.FingerData finger)
        {
            if (finger.fingerId != 0)
                return;

            if (_stage == PlacementStage.PlaceFirstCorner)
            {
                if (TryRaycastGroundPlane(finger.position, out Vector3 hitPoint))
                    UpdateCursorMarker(hitPoint, _validColor);
            }
            else if (_stage == PlacementStage.PlaceSecondCorner)
            {
                if (TryRaycastGroundPlane(finger.position, out Vector3 hitPoint))
                    UpdateSecondCornerPreview(hitPoint);
            }
        }

        private void HandleSelectGroundHeightTap(Vector2 screenPosition)
        {
            if (!TryGetHorizontalARPlaneHit(screenPosition, out Vector3 hitPosition))
                return;

            _groundHeight = hitPosition.y;
            _hasGroundHeight = true;
            EnterStage(PlacementStage.PlaceFirstCorner);
        }

        private void HandleFirstCornerTap(Vector2 screenPosition)
        {
            if (!TryRaycastGroundPlane(screenPosition, out Vector3 hitPosition))
                return;

            _area.pointA = hitPosition;
            _hasPointA = true;
            _hasValidSecondPreview = false;

            ClearMarkers();
            SpawnMarker(_area.pointA);

            EnterStage(PlacementStage.PlaceSecondCorner);
        }

        private void HandleSecondCornerTap(Vector2 screenPosition)
        {
            if (!_hasPointA)
                return;

            if (!_useCrosshairPreviewOnTap && TryRaycastGroundPlane(screenPosition, out Vector3 tappedPoint))
                UpdateSecondCornerPreview(tappedPoint);
            else if (!_hasValidSecondPreview)
                return;

            if (!_area.IsValid || _area.IsTooSmall(_minSize))
            {
                SetInstruction($"{_secondCornerTooSmallInstruction}\nCurrent size: {_area.SideLength:F1}m / {_minSize:0.#}m");
                return;
            }

            EnterStage(PlacementStage.StageSet);
            FinalizePlacement();
        }

        private IEnumerator ScanAreaRoutine()
        {
            while (_stage == PlacementStage.ScanningArea)
            {
                CollectAnchorsAndMeasureCoverage(out float spanX, out float spanZ, out int anchorCount);

                bool hasEnoughArea = spanX >= _minSize && spanZ >= _minSize;
                bool hasEnoughAnchors = anchorCount >= _minScanAnchors;

                SetInstruction($"{_scanInstruction}\nMapped: {spanX:F1}m x {spanZ:F1}m  |  Anchors: {anchorCount}/{_minScanAnchors}");

                if (hasEnoughArea && hasEnoughAnchors)
                {
                    EnterStage(PlacementStage.SelectGroundHeight);
                    yield break;
                }

                yield return new WaitForSeconds(0.15f);
            }
        }

        private IEnumerator FirstCornerPreviewRoutine()
        {
            while (_stage == PlacementStage.PlaceFirstCorner)
            {
                Vector2 aimScreenPos = GetAimScreenPosition();
                if (TryRaycastGroundPlane(aimScreenPos, out Vector3 hitPoint))
                    UpdateCursorMarker(hitPoint, _validColor);

                yield return null;
            }
        }

        private IEnumerator SecondCornerPreviewRoutine()
        {
            while (_stage == PlacementStage.PlaceSecondCorner)
            {
                Vector2 aimScreenPos = GetAimScreenPosition();
                if (TryRaycastGroundPlane(aimScreenPos, out Vector3 hitPoint))
                    UpdateSecondCornerPreview(hitPoint);

                yield return null;
            }
        }

        private void CollectAnchorsAndMeasureCoverage(out float spanX, out float spanZ, out int anchorCount)
        {
            spanX = 0f;
            spanZ = 0f;
            _scanPointsScratch.Clear();

            if (_planeManager != null)
            {
                foreach (ARPlane plane in _planeManager.trackables)
                {
                    if (plane == null || plane.trackingState == TrackingState.None)
                        continue;

                    if (plane.alignment != PlaneAlignment.HorizontalUp && plane.alignment != PlaneAlignment.HorizontalDown)
                        continue;

                    Transform planeTransform = plane.transform;
                    Vector3 centerWorld = planeTransform.position;
                    _scanPointsScratch.Add(centerWorld);
                    TryCollectVirtualAnchor(plane, centerWorld);

                    var boundary = plane.boundary;
                    if (boundary.IsCreated && boundary.Length > 0)
                    {
                        for (int i = 0; i < boundary.Length; i++)
                        {
                            Vector2 b = boundary[i];
                            Vector3 worldPoint = planeTransform.TransformPoint(new Vector3(b.x, 0f, b.y));
                            _scanPointsScratch.Add(worldPoint);
                            TryCollectVirtualAnchor(plane, worldPoint);
                        }
                    }
                    else
                    {
                        Vector2 ext = plane.extents;
                        Vector3[] corners =
                        {
                            planeTransform.TransformPoint(new Vector3(-ext.x, 0f, -ext.y)),
                            planeTransform.TransformPoint(new Vector3(ext.x, 0f, -ext.y)),
                            planeTransform.TransformPoint(new Vector3(ext.x, 0f, ext.y)),
                            planeTransform.TransformPoint(new Vector3(-ext.x, 0f, ext.y))
                        };

                        foreach (Vector3 corner in corners)
                        {
                            _scanPointsScratch.Add(corner);
                            TryCollectVirtualAnchor(plane, corner);
                        }
                    }
                }
            }

            foreach (Vector3 anchorPos in _virtualAnchorPositions)
                _scanPointsScratch.Add(anchorPos);

            anchorCount = _virtualAnchorPositions.Count;

            if (_scanPointsScratch.Count < 2)
                return;

            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minZ = float.MaxValue;
            float maxZ = float.MinValue;

            foreach (Vector3 p in _scanPointsScratch)
            {
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.z < minZ) minZ = p.z;
                if (p.z > maxZ) maxZ = p.z;
            }

            spanX = maxX - minX;
            spanZ = maxZ - minZ;
        }

        private void TryCollectVirtualAnchor(ARPlane plane, Vector3 worldPosition)
        {
            if (_virtualAnchorPositions.Count >= _maxScanAnchors)
                return;

            float sqrSpacing = _anchorSpacing * _anchorSpacing;
            foreach (Vector3 existing in _virtualAnchorPositions)
            {
                Vector3 diff = existing - worldPosition;
                diff.y = 0f;
                if (diff.sqrMagnitude < sqrSpacing)
                    return;
            }

            _virtualAnchorPositions.Add(worldPosition);

            if (_anchorManager != null && plane != null)
            {
                ARAnchor anchor = _anchorManager.AttachAnchor(plane, new Pose(worldPosition, Quaternion.identity));
                if (anchor != null)
                    _scanAnchors.Add(anchor);
            }
        }

        private Vector2 GetAimScreenPosition()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            if (Mouse.current != null)
            {
                Vector2 mousePos = Mouse.current.position.ReadValue();
                if (mousePos.x >= 0f && mousePos.x <= Screen.width && mousePos.y >= 0f && mousePos.y <= Screen.height)
                    return mousePos;
            }
#endif
            return new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        }

        private bool TryGetHorizontalARPlaneHit(Vector2 screenPosition, out Vector3 worldPosition)
        {
            worldPosition = default;

            if (_raycastManager == null)
                return false;

            if (_raycastManager.Raycast(screenPosition, _hits, TrackableType.PlaneWithinPolygon))
            {
                foreach (ARRaycastHit hit in _hits)
                {
                    if (hit.trackable is ARPlane plane && plane.alignment != PlaneAlignment.HorizontalUp)
                        continue;

                    worldPosition = hit.pose.position;
                    return true;
                }

                worldPosition = _hits[0].pose.position;
                return true;
            }

            return false;
        }

        private bool TryRaycastGroundPlane(Vector2 screenPosition, out Vector3 worldPosition)
        {
            worldPosition = default;

            if (_arCamera == null || !_hasGroundHeight)
                return false;

            Ray ray = _arCamera.ScreenPointToRay(screenPosition);
            Plane groundPlane = new Plane(Vector3.up, new Vector3(0f, _groundHeight, 0f));

            if (groundPlane.Raycast(ray, out float enter) && enter > 0.05f && enter <= _maxPlacementRayDistance)
            {
                worldPosition = ray.GetPoint(enter);
                worldPosition.y = _groundHeight;
                return true;
            }

            return false;
        }

        private void UpdateSecondCornerPreview(Vector3 secondPoint)
        {
            if (!_hasPointA)
                return;

            secondPoint.y = _groundHeight;
            _area.pointB = secondPoint;

            if (!_area.IsValid)
                return;

            _hasValidSecondPreview = true;

            bool tooSmall = _area.IsTooSmall(_minSize);
            Color previewColor = tooSmall ? _tooSmallColor : _validColor;

            UpdateCursorMarker(_area.pointB, previewColor);
            UpdatePreviewPlane(previewColor);

            if (tooSmall)
                SetInstruction($"{_secondCornerTooSmallInstruction}\nSize: {_area.SideLength:F1}m / {_minSize:0.#}m");
            else
                SetInstruction($"{_secondCornerValidInstruction}\nSize: {_area.SideLength:F1}m x {_area.SideLength:F1}m");
        }

        private void UpdatePreviewPlane(Color color)
        {
            if (!_area.IsValid)
                return;

            if (_previewPlane == null)
            {
                _previewPlane = GameObject.CreatePrimitive(PrimitiveType.Plane);
                _previewPlane.name = "AreaPreview";

                MeshRenderer meshRenderer = _previewPlane.GetComponent<MeshRenderer>();
                if (_planeMaterial != null)
                {
                    _previewPlaneMaterialInstance = new Material(_planeMaterial);
                    meshRenderer.sharedMaterial = _previewPlaneMaterialInstance;
                }
                else
                {
                    _previewPlaneMaterialInstance = meshRenderer.material;
                }

                Destroy(_previewPlane.GetComponent<Collider>());
            }

            _previewPlane.transform.position = _area.Center;
            _previewPlane.transform.rotation = _area.Rotation;
            _previewPlane.transform.localScale = _area.PreviewScale;

            ApplyMaterialColor(_previewPlaneMaterialInstance, color);
        }

        private void UpdateCursorMarker(Vector3 position, Color color)
        {
            if (_pointMarkerPrefab == null)
                return;

            if (_cursorMarker == null)
            {
                _cursorMarker = Instantiate(_pointMarkerPrefab, position, Quaternion.identity);
                MeshRenderer mr = _cursorMarker.GetComponentInChildren<MeshRenderer>();
                if (mr != null && mr.sharedMaterial != null)
                {
                    _cursorMarkerMaterialInstance = new Material(mr.sharedMaterial);
                    mr.sharedMaterial = _cursorMarkerMaterialInstance;
                }
            }

            _cursorMarker.transform.position = position;
            ApplyMaterialColor(_cursorMarkerMaterialInstance, color);
        }

        private void ApplyMaterialColor(Material mat, Color color)
        {
            if (mat == null)
                return;

            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            else if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", color);
            else
                mat.color = color;
        }

        private void FinalizePlacement()
        {
            CleanupVisuals();

            if (_worldRoot == null)
                return;

            Vector3 center = _area.Center;
            Quaternion rotation = Quaternion.LookRotation(_area.Forwards, Vector3.up);

            _worldRoot.transform.position = center;
            _worldRoot.transform.rotation = rotation;
            _worldRoot.SetActive(true);

            AttachWorldRootAnchor();

            _stage = PlacementStage.NotSet;
            if (_player != null)
                _player.EnterPlayerControllerMode();
        }

        private void AttachWorldRootAnchor()
        {
            if (_worldRoot == null)
                return;

            RemoveWorldRootAnchor();
            _worldRootAnchor = _worldRoot.AddComponent<ARAnchor>();
        }

        private void RemoveWorldRootAnchor()
        {
            if (_worldRootAnchor == null)
                return;

            Destroy(_worldRootAnchor);
            _worldRootAnchor = null;
        }

        private void SetInstruction(string message)
        {
            if (_instructions != null && _instructions.text != message)
                _instructions.text = message;

            OnInstructionChanged?.Invoke(message);
        }

        private void SetInstructionsVisible(bool visible)
        {
            if (_instructions != null)
                _instructions.gameObject.SetActive(visible);
        }

        private void StopStageRoutine()
        {
            if (_stageRoutine != null)
            {
                StopCoroutine(_stageRoutine);
                _stageRoutine = null;
            }
        }

        private void SpawnMarker(Vector3 position)
        {
            if (_pointMarkerPrefab == null)
                return;

            GameObject marker = Instantiate(_pointMarkerPrefab, position, Quaternion.identity);
            _tempMarkers.Add(marker);
        }

        private void ClearMarkers()
        {
            foreach (GameObject marker in _tempMarkers)
            {
                if (marker != null)
                    Destroy(marker);
            }

            _tempMarkers.Clear();
        }

        private void DestroyCursorMarker()
        {
            if (_cursorMarker != null)
            {
                Destroy(_cursorMarker);
                _cursorMarker = null;
            }

            if (_cursorMarkerMaterialInstance != null)
            {
                Destroy(_cursorMarkerMaterialInstance);
                _cursorMarkerMaterialInstance = null;
            }
        }

        private void DestroyPreview()
        {
            if (_previewPlane != null)
            {
                Destroy(_previewPlane);
                _previewPlane = null;
            }

            if (_previewPlaneMaterialInstance != null)
            {
                Destroy(_previewPlaneMaterialInstance);
                _previewPlaneMaterialInstance = null;
            }
        }

        private void CleanupVisuals()
        {
            ClearMarkers();
            DestroyCursorMarker();
            DestroyPreview();
        }

        private void ClearScanAnchors()
        {
            foreach (ARAnchor anchor in _scanAnchors)
            {
                if (anchor == null)
                    continue;

                if (_anchorManager != null)
                    _anchorManager.TryRemoveAnchor(anchor);
                else
                    Destroy(anchor.gameObject);
            }

            _scanAnchors.Clear();
            _virtualAnchorPositions.Clear();
        }
    }
}
