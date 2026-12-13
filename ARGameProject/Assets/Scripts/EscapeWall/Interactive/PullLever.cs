using System;
using System.Collections;
using EscapeWall.Audio;
using EscapeWall.PlayerComponents.Interaction;
using UnityEngine;
using UnityEngine.Events;

namespace EscapeWall.Interactive
{
    public class PullLever : MonoBehaviour, IInteractable
    {
        [Header("Handle")]
        [Tooltip("Transform of the lever handle that rotates/moves when pulled. Defaults to this object's transform.")]
        [SerializeField] private Transform _handle;

        [Header("Poses (Local Space)")]
        [SerializeField] private Vector3 _restLocalPosition;
        [SerializeField] private Vector3 _restLocalEulerAngles;
        [SerializeField] private Vector3 _pulledLocalPosition;
        [SerializeField] private Vector3 _pulledLocalEulerAngles = new Vector3(45f, 0f, 0f);

        [Header("Pull Behavior")]
        [SerializeField, Min(0.05f)] private float _pullSpeed = 3.5f;
        [SerializeField, Min(0.05f)] private float _returnSpeed = 5f;
        [Tooltip("Minimum pull progress (0-1) required on release to trigger the lever's effect (0 = always trigger on release).")]
        [SerializeField, Range(0f, 1f)] private float _minPullThreshold = 0f;

        [Header("Audio (Optional)")]
        [SerializeField] private ProceduralSoundGenerator _pullSound;
        [SerializeField] private ProceduralSoundGenerator _releaseSound;

        [Header("Events")]
        public UnityEvent OnPullStarted;
        public UnityEvent OnTriggered;
        public UnityEvent OnReleased;

        public event Action Triggered;

        private InteractionState _state = InteractionState.None;
        public InteractionState State => _state;
        public bool IsHeld => _isHeld;
        public float PullProgress => _progress;

        private Transform Handle => _handle != null ? _handle : transform;

        private bool _isHeld;
        private float _progress;
        private float _targetProgress;
        private Coroutine _moveCoroutine;

        private void Awake()
        {
            if (_restLocalPosition == Vector3.zero
                && _restLocalEulerAngles == Vector3.zero
                && _pulledLocalPosition == Vector3.zero
                && Handle != null)
            {
                _restLocalPosition = Handle.localPosition;
                _restLocalEulerAngles = Handle.localEulerAngles;
                _pulledLocalPosition = _restLocalPosition;
            }

            _progress = 0f;
            _targetProgress = 0f;
            ApplyPose(0f);
        }

        private void OnDisable()
        {
            if (_moveCoroutine != null)
            {
                StopCoroutine(_moveCoroutine);
                _moveCoroutine = null;
            }

            _isHeld = false;
            _state = InteractionState.None;
            _progress = 0f;
            _targetProgress = 0f;
            ApplyPose(0f);
        }

        public void BeginInteract() => StartPull();

        public void BeginInteract(Vector3 screenPosition, float radius) => StartPull();

        public void EndInteraction() => ReleasePull();

        public void ReturnToStart() { }

        public void StartPull()
        {
            if (_isHeld)
                return;

            _isHeld = true;
            _state = InteractionState.Began;
            _targetProgress = 1f;

            if (_pullSound != null)
                _pullSound.Play();

#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif

            StartMove();
            OnPullStarted?.Invoke();
        }

        public void ReleasePull()
        {
            if (!_isHeld && _state != InteractionState.Began)
                return;

            bool shouldTrigger = _progress >= _minPullThreshold;

            _isHeld = false;
            _state = InteractionState.None;
            _targetProgress = 0f;

            if (_releaseSound != null)
                _releaseSound.Play();

            StartMove();
            OnReleased?.Invoke();

            if (shouldTrigger)
            {
                Triggered?.Invoke();
                OnTriggered?.Invoke();
            }
        }

        private void StartMove()
        {
            if (!isActiveAndEnabled)
            {
                _progress = _targetProgress;
                ApplyPose(_progress);
                return;
            }

            if (_moveCoroutine == null)
                _moveCoroutine = StartCoroutine(MoveLeverRoutine());
        }

        private IEnumerator MoveLeverRoutine()
        {
            while (!Mathf.Approximately(_progress, _targetProgress))
            {
                float speed = _targetProgress > _progress ? _pullSpeed : _returnSpeed;
                _progress = Mathf.MoveTowards(_progress, _targetProgress, speed * Time.deltaTime);
                ApplyPose(_progress);
                yield return null;
            }

            _progress = _targetProgress;
            ApplyPose(_progress);
            _moveCoroutine = null;
        }

        private void ApplyPose(float t)
        {
            Transform handle = Handle;
            if (handle == null)
                return;

            handle.localPosition = Vector3.Lerp(_restLocalPosition, _pulledLocalPosition, t);
            handle.localRotation = Quaternion.Slerp(
                Quaternion.Euler(_restLocalEulerAngles),
                Quaternion.Euler(_pulledLocalEulerAngles),
                t
            );
        }

        [ContextMenu("Set Rest Pose")]
        private void SetRestPose()
        {
            if (Handle == null) return;
            _restLocalPosition = Handle.localPosition;
            _restLocalEulerAngles = Handle.localEulerAngles;
            MarkDirty();
        }

        [ContextMenu("Set Pulled Pose")]
        private void SetPulledPose()
        {
            if (Handle == null) return;
            _pulledLocalPosition = Handle.localPosition;
            _pulledLocalEulerAngles = Handle.localEulerAngles;
            MarkDirty();
        }

        [ContextMenu("Go To Rest Pose")]
        private void GoToRestPose()
        {
            _progress = 0f;
            _targetProgress = 0f;
            ApplyPose(0f);
            MarkDirty();
        }

        [ContextMenu("Go To Pulled Pose")]
        private void GoToPulledPose()
        {
            _progress = 1f;
            _targetProgress = 1f;
            ApplyPose(1f);
            MarkDirty();
        }

        private void MarkDirty()
        {
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            if (Handle != null)
                UnityEditor.EditorUtility.SetDirty(Handle);
#endif
        }
    }
}
