using System;
using System.Collections;
using EscapeCube.Items;
using EscapeCube.PlayerComponents.Interaction;
using UnityEngine;
using UnityEngine.Events;

namespace EscapeCube.Interactive
{
    public class PressableButton : MonoBehaviour, IInteractable
    {
        [Header("Movement")]
        [Tooltip("Transform that moves when pressed. Defaults to this object's transform.")]
        [SerializeField] private Transform _movingPart;
        [Tooltip("Local position offset when fully pressed.")]
        [SerializeField] private Vector3 _pressOffset = new Vector3(0f, -0.02f, 0f);
        [SerializeField] private float _moveSpeed = 0.25f;

        [Header("Audio (Optional)")]
        [SerializeField] private MorseToneSource _toneSource;

        [Header("Events")]
        public UnityEvent OnPressed;
        public UnityEvent OnReleased;

        public event Action Pressed;
        public event Action Released;

        private InteractionState _state = InteractionState.None;
        public InteractionState State => _state;
        public bool IsPressed => _isPressed;

        private Vector3 _releasedLocalPosition;
        private Vector3 _targetLocalPosition;
        private bool _isPressed;
        private Coroutine _moveCoroutine;

        private void Awake()
        {
            if (_movingPart == null)
                _movingPart = transform;

            _releasedLocalPosition = _movingPart.localPosition;
            _targetLocalPosition = _releasedLocalPosition;
        }

        private void OnDisable()
        {
            if (_moveCoroutine != null)
            {
                StopCoroutine(_moveCoroutine);
                _moveCoroutine = null;
            }

            if (_toneSource != null)
                _toneSource.SetTone(false);

            _isPressed = false;
            _state = InteractionState.None;

            if (_movingPart != null)
                _movingPart.localPosition = _releasedLocalPosition;
        }

        public void BeginInteract() => Press();

        public void BeginInteract(Vector3 screenPosition, float radius) => Press();

        public void EndInteraction() => Release();

        public void ReturnToStart() { }

        public void Press()
        {
            if (_isPressed)
                return;

            _isPressed = true;
            _state = InteractionState.Began;
            _targetLocalPosition = _releasedLocalPosition + _pressOffset;

            if (_toneSource != null)
                _toneSource.SetTone(true);

#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif

            StartMove();
            Pressed?.Invoke();
            OnPressed?.Invoke();
        }

        public void Release()
        {
            if (!_isPressed && _state != InteractionState.Began)
                return;

            _isPressed = false;
            _state = InteractionState.None;
            _targetLocalPosition = _releasedLocalPosition;

            if (_toneSource != null)
                _toneSource.SetTone(false);

            StartMove();
            Released?.Invoke();
            OnReleased?.Invoke();
        }

        private void StartMove()
        {
            if (!isActiveAndEnabled)
            {
                if (_movingPart != null)
                    _movingPart.localPosition = _targetLocalPosition;
                return;
            }

            if (_moveCoroutine != null)
                return;

            _moveCoroutine = StartCoroutine(MoveButtonRoutine());
        }

        private IEnumerator MoveButtonRoutine()
        {
            while (_movingPart != null && Vector3.Distance(_movingPart.localPosition, _targetLocalPosition) > 0.0005f)
            {
                _movingPart.localPosition = Vector3.MoveTowards(
                    _movingPart.localPosition,
                    _targetLocalPosition,
                    _moveSpeed * Time.deltaTime
                );
                yield return null;
            }

            if (_movingPart != null)
                _movingPart.localPosition = _targetLocalPosition;

            _moveCoroutine = null;
        }
    }
}
