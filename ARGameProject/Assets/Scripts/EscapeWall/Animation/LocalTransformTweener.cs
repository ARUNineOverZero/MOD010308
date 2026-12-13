using System;
using System.Collections;
using EscapeWall.Audio;
using UnityEngine;
using UnityEngine.Events;

namespace EscapeWall.Animation
{
    public class LocalTransformTweener : MonoBehaviour
    {
        [Serializable]
        public struct LocalPose
        {
            public Vector3 localPosition;
            public Vector3 localEulerAngles;
        }

        [Header("Target")]
        [Tooltip("Transform to animate in local space. Defaults to this object's transform.")]
        [SerializeField] private Transform _target;

        [Header("Poses (Local Space)")]
        [SerializeField] private LocalPose _positionA;
        [SerializeField] private LocalPose _positionB;

        [Header("Animation")]
        [SerializeField, Min(0.01f)] private float _duration = 0.5f;
        [SerializeField] private AnimationCurve _easeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField] private bool _startAtB;
        [SerializeField] private ProceduralSoundGenerator _sound;

        [Header("Events")]
        public UnityEvent OnReachedA;
        public UnityEvent OnReachedB;

        private float _progress;
        private float _targetProgress;
        private Coroutine _tweenCoroutine;

        private Transform Target => _target != null ? _target : transform;

        public float Progress => _progress;
        public bool IsAtA => Mathf.Approximately(_progress, 0f);
        public bool IsAtB => Mathf.Approximately(_progress, 1f);
        public bool IsAnimating => _tweenCoroutine != null;

        private void Awake()
        {
            _progress = _startAtB ? 1f : 0f;
            _targetProgress = _progress;
            ApplyPose(_progress);
        }

        private void OnDisable()
        {
            if (_tweenCoroutine != null)
            {
                StopCoroutine(_tweenCoroutine);
                _tweenCoroutine = null;
            }

            _progress = _targetProgress;
            ApplyPose(_progress);
        }

        public void AnimateToA() => AnimateTo(0f);

        public void AnimateToB() => AnimateTo(1f);

        public void Toggle()
        {
            if (_targetProgress > 0.5f)
                AnimateToA();
            else
                AnimateToB();
        }

        private void AnimateTo(float targetProgress)
        {
            targetProgress = Mathf.Clamp01(targetProgress);

            if (Mathf.Approximately(_targetProgress, targetProgress) && Mathf.Approximately(_progress, targetProgress))
                return;

            bool directionChanged = !Mathf.Approximately(_targetProgress, targetProgress);
            _targetProgress = targetProgress;

            if (!isActiveAndEnabled)
            {
                _progress = _targetProgress;
                ApplyPose(_progress);
                return;
            }

            if (_sound != null && (directionChanged || _tweenCoroutine == null))
                _sound.Play();

            if (_tweenCoroutine == null)
                _tweenCoroutine = StartCoroutine(TweenRoutine());
        }

        private IEnumerator TweenRoutine()
        {
            while (!Mathf.Approximately(_progress, _targetProgress))
            {
                float step = _duration > 0.001f ? Time.deltaTime / _duration : 1f;
                _progress = Mathf.MoveTowards(_progress, _targetProgress, step);
                ApplyPose(_progress);
                yield return null;
            }

            _progress = _targetProgress;
            ApplyPose(_progress);
            _tweenCoroutine = null;

            if (Mathf.Approximately(_progress, 0f))
                OnReachedA?.Invoke();
            else if (Mathf.Approximately(_progress, 1f))
                OnReachedB?.Invoke();
        }

        private void ApplyPose(float t)
        {
            Transform target = Target;
            if (target == null)
                return;

            float eased = _easeCurve != null && _easeCurve.length > 0
                ? _easeCurve.Evaluate(t)
                : t;

            target.localPosition = Vector3.LerpUnclamped(
                _positionA.localPosition,
                _positionB.localPosition,
                eased
            );

            target.localRotation = Quaternion.SlerpUnclamped(
                Quaternion.Euler(_positionA.localEulerAngles),
                Quaternion.Euler(_positionB.localEulerAngles),
                eased
            );
        }

        [ContextMenu("Set Position A")]
        private void SetPositionA()
        {
            Transform target = Target;
            if (target == null) return;

            _positionA = new LocalPose
            {
                localPosition = target.localPosition,
                localEulerAngles = target.localEulerAngles
            };

            MarkDirty();
        }

        [ContextMenu("Set Position B")]
        private void SetPositionB()
        {
            Transform target = Target;
            if (target == null) return;

            _positionB = new LocalPose
            {
                localPosition = target.localPosition,
                localEulerAngles = target.localEulerAngles
            };

            MarkDirty();
        }

        [ContextMenu("Go To Position A")]
        private void GoToPositionA()
        {
            _progress = 0f;
            _targetProgress = 0f;
            ApplyPose(0f);
            MarkDirty();
        }

        [ContextMenu("Go To Position B")]
        private void GoToPositionB()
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
            if (Target != null)
                UnityEditor.EditorUtility.SetDirty(Target);
#endif
        }
    }
}
