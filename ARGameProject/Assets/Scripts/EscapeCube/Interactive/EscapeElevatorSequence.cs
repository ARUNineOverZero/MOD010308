using System.Collections;
using EscapeWall.Audio;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.ARFoundation;

namespace EscapeWall.Interactive
{
    public class EscapeElevatorSequence : MonoBehaviour
    {
        [Header("Camera & Floor References")]
        [Tooltip("XR Origin's Camera Offset transform. Auto-detected from GameManager.Instance.XrOrigin if left empty.")]
        [SerializeField] private Transform _cameraOffset;
        [Tooltip("Floor transform(s) that lower together with the camera.")]
        [SerializeField] private Transform[] _loweringFloors;

        [Header("Underground & World Reveal")]
        [Tooltip("Underground area GameObject(s) shown the moment the floor starts lowering.")]
        [SerializeField] private GameObject[] _undergroundObjectsToShow;
        [Tooltip("Optional objects to hide when descent starts (e.g. floor cap, ReturnTriggers, ceiling).")]
        [SerializeField] private GameObject[] _objectsToHideOnStart;
        [Tooltip("Optional objects/UI to reveal once the descent completes (e.g. You Escaped UI, exit world props).")]
        [SerializeField] private GameObject[] _objectsToShowOnComplete;
        [Tooltip("Optional objects to hide once the descent completes (e.g. upper room walls).")]
        [SerializeField] private GameObject[] _objectsToHideOnComplete;

        [Header("Descent Motion")]
        [SerializeField, Min(0f)] private float _startDelay = 0.5f;
        [Tooltip("Total distance (in meters) the floor and camera lower downward.")]
        [SerializeField, Min(0.1f)] private float _dropDistance = 3.5f;
        [SerializeField, Min(0.1f)] private float _descentDuration = 6f;
        [SerializeField] private AnimationCurve _descentCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Behavior Options")]
        [Tooltip("Disables ARCameraInsideLock during the ending so passing through the floor never hides the world.")]
        [SerializeField] private bool _disableCameraInsideLock = true;
        [SerializeField] private bool _disablePlayerInteractionOnComplete = false;
        [SerializeField] private bool _hideUndergroundOnAwake = true;

        [Header("Audio (Optional)")]
        [SerializeField] private ProceduralSoundGenerator _descentLoopSound;
        [SerializeField] private ProceduralSoundGenerator _arrivalSound;

        [Header("Events")]
        public UnityEvent OnDescentStarted;
        public UnityEvent<float> OnDescentProgress;
        public UnityEvent OnEscapeComplete;

        private bool _hasStarted;
        private bool _isComplete;
        private Coroutine _sequenceCoroutine;

        private Vector3 _cameraOffsetStartPos;
        private Vector3[] _floorStartWorldPositions;
        private Rigidbody[] _floorRigidbodies;
        private bool _capturedStartPositions;

        public bool HasStarted => _hasStarted;
        public bool IsComplete => _isComplete;

        private void Awake()
        {
            if (_hideUndergroundOnAwake)
            {
                SetObjectsActive(_undergroundObjectsToShow, false);
                SetObjectsActive(_objectsToShowOnComplete, false);
            }
        }

        private void ResolveReferences()
        {
            if (_cameraOffset == null && GameManager.Instance != null && GameManager.Instance.XrOrigin != null)
            {
                GameObject offsetObj = GameManager.Instance.XrOrigin.CameraFloorOffsetObject;
                if (offsetObj != null)
                    _cameraOffset = offsetObj.transform;
            }
        }

        private void CaptureStartPositions()
        {
            ResolveReferences();

            if (_cameraOffset != null)
                _cameraOffsetStartPos = _cameraOffset.position;

            int floorCount = _loweringFloors != null ? _loweringFloors.Length : 0;
            _floorStartWorldPositions = new Vector3[floorCount];
            _floorRigidbodies = new Rigidbody[floorCount];

            for (int i = 0; i < floorCount; i++)
            {
                Transform floor = _loweringFloors[i];
                if (floor == null)
                    continue;

                _floorStartWorldPositions[i] = floor.position;
                Rigidbody rb = floor.GetComponent<Rigidbody>();
                if (rb != null && rb.isKinematic)
                    _floorRigidbodies[i] = rb;
            }

            _capturedStartPositions = true;
        }

        [ContextMenu("Start Escape Sequence")]
        public void StartEscapeSequence()
        {
            if (_hasStarted)
                return;

            _hasStarted = true;
            _isComplete = false;
            CaptureStartPositions();

            if (_sequenceCoroutine != null)
                StopCoroutine(_sequenceCoroutine);

            _sequenceCoroutine = StartCoroutine(EscapeRoutine());
        }

        [ContextMenu("Reset Escape Sequence")]
        public void ResetEscapeSequence()
        {
            if (_sequenceCoroutine != null)
            {
                StopCoroutine(_sequenceCoroutine);
                _sequenceCoroutine = null;
            }

            if (_descentLoopSound != null)
                _descentLoopSound.Stop();

            if (_capturedStartPositions)
                ApplyDropOffset(0f);

            SetObjectsActive(_undergroundObjectsToShow, false);
            SetObjectsActive(_objectsToShowOnComplete, false);
            SetObjectsActive(_objectsToHideOnStart, true);
            SetObjectsActive(_objectsToHideOnComplete, true);

            if (GameManager.Instance != null && GameManager.Instance.Player != null)
            {
                if (_disablePlayerInteractionOnComplete && GameManager.Instance.Player.Controller != null)
                    GameManager.Instance.Player.Controller.enabled = true;
            }

            _hasStarted = false;
            _isComplete = false;
        }

        private IEnumerator EscapeRoutine()
        {
            if (_startDelay > 0f)
                yield return new WaitForSeconds(_startDelay);

            // Re-capture right before movement starts in case WorldRoot was positioned after Awake.
            DetachWorldRootFromARAnchor();
            CaptureStartPositions();

            if (_disableCameraInsideLock
                && GameManager.Instance != null
                && GameManager.Instance.Player != null
                && GameManager.Instance.Player.ARCameraInsideLock != null)
            {
                GameManager.Instance.Player.ARCameraInsideLock.EndCapture();
            }

            SetObjectsActive(_objectsToHideOnStart, false);
            SetObjectsActive(_undergroundObjectsToShow, true);

            if (_descentLoopSound != null)
                _descentLoopSound.PlayLooping();

            OnDescentStarted?.Invoke();
            OnDescentProgress?.Invoke(0f);

            float elapsed = 0f;
            while (elapsed < _descentDuration)
            {
                elapsed += Time.deltaTime;
                float rawT = Mathf.Clamp01(elapsed / _descentDuration);
                float easedT = _descentCurve != null && _descentCurve.length > 0
                    ? _descentCurve.Evaluate(rawT)
                    : rawT;

                ApplyDropOffset(easedT * _dropDistance);
                OnDescentProgress?.Invoke(rawT);

                yield return null;
            }

            ApplyDropOffset(_dropDistance);
            OnDescentProgress?.Invoke(1f);

            if (_descentLoopSound != null)
                _descentLoopSound.Stop();

            if (_arrivalSound != null)
                _arrivalSound.Play();

            SetObjectsActive(_objectsToHideOnComplete, false);
            SetObjectsActive(_objectsToShowOnComplete, true);

            if (_disablePlayerInteractionOnComplete
                && GameManager.Instance != null
                && GameManager.Instance.Player != null
                && GameManager.Instance.Player.Controller != null)
            {
                GameManager.Instance.Player.Controller.enabled = false;
            }

            _isComplete = true;
            _sequenceCoroutine = null;
            OnEscapeComplete?.Invoke();
        }

        private void DetachWorldRootFromARAnchor()
        {
            if (GameManager.Instance == null || GameManager.Instance.WorldRoot == null)
                return;

            GameObject worldRoot = GameManager.Instance.WorldRoot;

            if (worldRoot.TryGetComponent(out ARAnchor worldAnchor))
                Destroy(worldAnchor);

            if (_cameraOffset != null && worldRoot.transform.IsChildOf(_cameraOffset))
                worldRoot.transform.SetParent(null, true);
        }

        private void ApplyDropOffset(float dropMeters)
        {
            Vector3 offset = Vector3.down * dropMeters;

            if (_cameraOffset != null)
                _cameraOffset.position = _cameraOffsetStartPos + offset;

            if (_loweringFloors == null || _floorStartWorldPositions == null)
                return;

            for (int i = 0; i < _loweringFloors.Length; i++)
            {
                Transform floor = _loweringFloors[i];
                if (floor == null)
                    continue;

                Vector3 targetPos = _floorStartWorldPositions[i] + offset;

                if (_floorRigidbodies != null && i < _floorRigidbodies.Length && _floorRigidbodies[i] != null)
                    _floorRigidbodies[i].MovePosition(targetPos);
                else
                    floor.position = targetPos;
            }
        }

        private static void SetObjectsActive(GameObject[] objects, bool active)
        {
            if (objects == null)
                return;

            foreach (GameObject obj in objects)
            {
                if (obj != null)
                    obj.SetActive(active);
            }
        }
    }
}
