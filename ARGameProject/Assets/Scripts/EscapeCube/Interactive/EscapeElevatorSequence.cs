using System.Collections;
using EscapeCube.Audio;
using UnityEngine;
using UnityEngine.Events;

namespace EscapeCube.Interactive
{
    public class EscapeElevatorSequence : MonoBehaviour
    {
        [Header("Moving Objects (Roof, etc.)")]
        [Tooltip("Transforms that will move upward (roof, ceiling pieces, etc.).")]
        [SerializeField] private Transform[] _movingTransforms;

        [Header("Underground & World Reveal")]
        [Tooltip("Objects shown when the movement starts (e.g. underground area).")]
        [SerializeField] private GameObject[] _objectsToShowOnStart;
        [Tooltip("Objects hidden when movement starts.")]
        [SerializeField] private GameObject[] _objectsToHideOnStart;
        [Tooltip("Objects shown when movement finishes.")]
        [SerializeField] private GameObject[] _objectsToShowOnComplete;
        [Tooltip("Objects hidden when movement finishes.")]
        [SerializeField] private GameObject[] _objectsToHideOnComplete;

        [Header("Motion")]
        [SerializeField, Min(0f)] private float _startDelay = 0.5f;
        [Tooltip("Total distance the objects move (meters).")]
        [SerializeField, Min(0.1f)] private float _moveDistance = 3.5f;
        [SerializeField, Min(0.1f)] private float _duration = 6f;
        [SerializeField] private AnimationCurve _curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Tooltip("Direction of movement. Default is up.")]
        [SerializeField] private Vector3 _moveDirection = Vector3.up;

        [Header("Audio (Optional)")]
        [SerializeField] private ProceduralSoundGenerator _loopSound;
        [SerializeField] private ProceduralSoundGenerator _arrivalSound;

        [Header("Events")]
        public UnityEvent OnMovementStarted;
        public UnityEvent<float> OnMovementProgress;
        public UnityEvent OnMovementComplete;

        private bool _hasStarted;
        private bool _isComplete;
        private Coroutine _sequenceCoroutine;

        private Vector3[] _startPositions;
        private Rigidbody[] _rigidbodies;
        private bool _capturedStartPositions;

        public bool HasStarted => _hasStarted;
        public bool IsComplete => _isComplete;

        private void Awake()
        {
            SetObjectsActive(_objectsToShowOnStart, false);
            SetObjectsActive(_objectsToShowOnComplete, false);
        }

        private void CaptureStartPositions()
        {
            int count = _movingTransforms != null ? _movingTransforms.Length : 0;
            _startPositions = new Vector3[count];
            _rigidbodies = new Rigidbody[count];

            for (int i = 0; i < count; i++)
            {
                Transform t = _movingTransforms[i];
                if (t == null) continue;

                _startPositions[i] = t.position;
                Rigidbody rb = t.GetComponent<Rigidbody>();
                if (rb != null && rb.isKinematic)
                    _rigidbodies[i] = rb;
            }

            _capturedStartPositions = true;
        }

        [ContextMenu("Start Sequence")]
        public void StartEscapeSequence()
        {
            if (_hasStarted) return;

            _hasStarted = true;
            _isComplete = false;
            CaptureStartPositions();

            if (_sequenceCoroutine != null)
                StopCoroutine(_sequenceCoroutine);

            _sequenceCoroutine = StartCoroutine(SequenceRoutine());
        }

        [ContextMenu("Reset Sequence")]
        public void ResetEscapeSequence()
        {
            if (_sequenceCoroutine != null)
            {
                StopCoroutine(_sequenceCoroutine);
                _sequenceCoroutine = null;
            }

            if (_loopSound != null)
                _loopSound.Stop();

            if (_capturedStartPositions)
                ApplyOffset(0f);

            SetObjectsActive(_objectsToShowOnStart, false);
            SetObjectsActive(_objectsToShowOnComplete, false);
            SetObjectsActive(_objectsToHideOnStart, true);
            SetObjectsActive(_objectsToHideOnComplete, true);

            _hasStarted = false;
            _isComplete = false;
        }

        private IEnumerator SequenceRoutine()
        {
            if (_startDelay > 0f)
                yield return new WaitForSeconds(_startDelay);

            CaptureStartPositions();

            SetObjectsActive(_objectsToHideOnStart, false);
            SetObjectsActive(_objectsToShowOnStart, true);

            if (_loopSound != null)
                _loopSound.PlayLooping();

            OnMovementStarted?.Invoke();
            OnMovementProgress?.Invoke(0f);

            float elapsed = 0f;
            while (elapsed < _duration)
            {
                elapsed += Time.deltaTime;
                float rawT = Mathf.Clamp01(elapsed / _duration);
                float easedT = _curve != null && _curve.length > 0
                    ? _curve.Evaluate(rawT)
                    : rawT;

                ApplyOffset(easedT * _moveDistance);
                OnMovementProgress?.Invoke(rawT);

                yield return null;
            }

            ApplyOffset(_moveDistance);
            OnMovementProgress?.Invoke(1f);

            if (_loopSound != null)
                _loopSound.Stop();

            if (_arrivalSound != null)
                _arrivalSound.Play();

            SetObjectsActive(_objectsToHideOnComplete, false);
            SetObjectsActive(_objectsToShowOnComplete, true);

            _isComplete = true;
            _sequenceCoroutine = null;
            OnMovementComplete?.Invoke();
        }

        private void ApplyOffset(float distance)
        {
            if (_movingTransforms == null || _startPositions == null)
                return;

            Vector3 offset = _moveDirection.normalized * distance;

            for (int i = 0; i < _movingTransforms.Length; i++)
            {
                Transform t = _movingTransforms[i];
                if (t == null) continue;

                Vector3 targetPos = _startPositions[i] + offset;

                if (_rigidbodies != null && i < _rigidbodies.Length && _rigidbodies[i] != null)
                    _rigidbodies[i].MovePosition(targetPos);
                else
                    t.position = targetPos;
            }
        }

        private static void SetObjectsActive(GameObject[] objects, bool active)
        {
            if (objects == null) return;

            foreach (GameObject obj in objects)
            {
                if (obj != null)
                    obj.SetActive(active);
            }
        }
    }
}