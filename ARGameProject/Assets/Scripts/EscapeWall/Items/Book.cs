using System.Collections;
using UnityEngine;

namespace EscapeWall.Items
{
    public class Book : PhysicalItem
    {
        [Header("Scene Reference")]
        [SerializeField] private Transform _pagesLeft;
        [SerializeField] private Transform _pagesRight;

        [Header("Animation")]
        [SerializeField] private float _openSpeed = 1f;
        [SerializeField] private float _openAngle = 90f;

        private float _currentPosition;
        private float _targetPosition;

        private bool _isOpen = false;
        private Coroutine _changeStateCoroutine;

        public override void BeginInteract(Vector3 screenPosition, float radius)
        {
            base.BeginInteract(screenPosition, radius);
            ToggleOpen();
        }

        public void ToggleOpen()
        {
            _isOpen = !_isOpen;
            _targetPosition = _isOpen ? 1f : 0f;

            if (_changeStateCoroutine != null) return;

            _changeStateCoroutine = StartCoroutine(Animate());
        }

        private IEnumerator Animate()
        {
            while (!Mathf.Approximately(_currentPosition, _targetPosition))
            {
                _currentPosition = Mathf.MoveTowards(_currentPosition, _targetPosition, _openSpeed * Time.deltaTime);

                float angle  = Mathf.Lerp(0f, _openAngle, _currentPosition);

                if (_pagesLeft != null)
                {
                    var leftEuler = _pagesLeft.localEulerAngles;
                    leftEuler.z = angle;
                    _pagesLeft.localEulerAngles = leftEuler;
                }

                if (_pagesRight != null)
                {
                    var rightEuler = _pagesRight.localEulerAngles;
                    rightEuler.z = angle;
                    _pagesRight.localEulerAngles = rightEuler;
                }

                yield return null;
            }

            _currentPosition = _targetPosition;
            _changeStateCoroutine = null;
        }
    }
}