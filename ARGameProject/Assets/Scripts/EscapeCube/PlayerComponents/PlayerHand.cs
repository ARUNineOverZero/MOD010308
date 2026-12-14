using EscapeCube.PlayerComponents.Interaction;
using UnityEngine;

namespace EscapeCube.PlayerComponents
{
    using System;
    using UnityEngine;

    public class PlayerHand : MonoBehaviour
    {
        [Header("System References")]
        [SerializeField] private Camera _camera;

        [Header("Grab Settings")]
        public float grabDistance = 2.0f;
        public float hoverSpeed = 10f;
        public float rotationMagnetSpeed = 10f;

        [Header("Throw Settings")]
        public float throwForce = 15f;

        [Header("Grab Distance Settings")]
        public float minGrabDistance = .25f;
        public float maxGrabDistance = .5f;
        public float scrollSensitivity = .1f;

        [Header("Inspect / Zoom Settings")]
        public float pinchZoomSpeed = 1.0f;
        public float scrollZoomSpeed = 0.05f;
        [Range(0f, 0.5f)] public float lockedScreenOverscan = 0.25f;

        [SerializeField] private IInteractable _inHand;
        [SerializeField] private Rigidbody _rigidbody;
        private float _radius;
        private Vector3 _screenPosition;
        private bool _isHoldLocked;
        private Vector2 _lockedScreenPosition;
        private float _lockedDistance;
        private float _lockedMinDistance;
        private float _lockedMaxDistance;
        private bool _faceCamera;
        private Vector3 _cameraFacingRotationOffset;

        public IInteractable InHand => _inHand;
        public bool HasItem => _rigidbody != null && _inHand != null;
        public bool IsHoldingItem => _rigidbody != null;
        public bool IsHoldLocked => _isHoldLocked && HasItem;

        private void FixedUpdate() => HandleHoveringPhysical();

        public bool SetInHand(IInteractable item, Vector3 screenPosition, float radius)
        {
            if (_inHand != null)
                Drop(_inHand);

            _screenPosition = screenPosition;
            _radius = radius;
            _isHoldLocked = false;
            _faceCamera = false;
            _cameraFacingRotationOffset = Vector3.zero;

            Rigidbody rb = ((Component)item)?.gameObject.GetComponent<Rigidbody>();

            if (rb == null)
                return false;

            _inHand = item;
            _rigidbody = rb;

#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif

            grabDistance = Vector3.Distance(_rigidbody.transform.position, transform.position);
            grabDistance = Mathf.Clamp(grabDistance, minGrabDistance, maxGrabDistance);

            return true;
        }

        public void SetHoldLocked(bool locked, float minDistance = -1f, float maxDistance = -1f, float defaultDistance = -1f)
        {
            _isHoldLocked = locked;

            if (locked)
            {
                _lockedMinDistance = minDistance > 0f ? minDistance : minGrabDistance;
                _lockedMaxDistance = maxDistance > 0f
                    ? Mathf.Max(maxDistance, _lockedMinDistance)
                    : Mathf.Max(maxGrabDistance, _lockedMinDistance);

                float startDistance = defaultDistance > 0f ? defaultDistance : grabDistance;
                _lockedDistance = Mathf.Clamp(startDistance, _lockedMinDistance, _lockedMaxDistance);
                _lockedScreenPosition = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            }
        }

        public void UpdateHoldLockDistances(float minDistance, float maxDistance)
        {
            if (!_isHoldLocked) return;

            _lockedMinDistance = Mathf.Max(0.05f, minDistance);
            _lockedMaxDistance = Mathf.Max(_lockedMinDistance, maxDistance);
            _lockedDistance = Mathf.Clamp(_lockedDistance, _lockedMinDistance, _lockedMaxDistance);
        }

        public void PanLockedScreenPosition(Vector2 screenDelta)
        {
            if (!_isHoldLocked) return;

            float overscanX = Screen.width * lockedScreenOverscan;
            float overscanY = Screen.height * lockedScreenOverscan;

            _lockedScreenPosition.x = Mathf.Clamp(_lockedScreenPosition.x + screenDelta.x, -overscanX, Screen.width + overscanX);
            _lockedScreenPosition.y = Mathf.Clamp(_lockedScreenPosition.y + screenDelta.y, -overscanY, Screen.height + overscanY);
        }

        public void AdjustLockedDistance(float distanceDelta)
        {
            if (!_isHoldLocked) return;

            _lockedDistance = Mathf.Clamp(_lockedDistance + distanceDelta, _lockedMinDistance, _lockedMaxDistance);
        }

        public void SetFaceCamera(bool faceCamera, Vector3 rotationOffset = default)
        {
            _faceCamera = faceCamera;
            _cameraFacingRotationOffset = rotationOffset;
        }

        public void SetCameraFacingRotationOffset(Vector3 rotationOffset)
        {
            _cameraFacingRotationOffset = rotationOffset;
        }

        public void Drop(IInteractable item = null)
        {
            if (_rigidbody == null || (item != null && item != _inHand)) return;

            IInteractable dropped = _inHand;
            _inHand = null;
            _rigidbody = null;
            _isHoldLocked = false;
            _faceCamera = false;
            _cameraFacingRotationOffset = Vector3.zero;

            if (dropped != null)
                dropped.EndInteraction();
        }

        private void HandleHoveringPhysical()
        {
            if (_rigidbody == null || _camera == null) return;

            Vector2 targetScreenPos = _isHoldLocked
                ? _lockedScreenPosition
                : new Vector2(_screenPosition.x, _screenPosition.y + _radius * 2f);

            float currentDistance = _isHoldLocked ? _lockedDistance : grabDistance;

            var ray = _camera.ScreenPointToRay(targetScreenPos);
            Vector3 targetPosition = _camera.transform.position + (ray.direction * currentDistance);
            Vector3 directionToTarget = targetPosition - _rigidbody.transform.position;
            _rigidbody.linearVelocity = directionToTarget * hoverSpeed;

            if (!_faceCamera)
                return;

            Quaternion targetRotation = _camera.transform.rotation * Quaternion.Euler(_cameraFacingRotationOffset);
            Quaternion rotationDifference = targetRotation * Quaternion.Inverse(_rigidbody.rotation);
            rotationDifference.ToAngleAxis(out float angleInDegrees, out Vector3 rotationAxis);

            if (angleInDegrees > 180f)
                angleInDegrees -= 360f;

            if (Mathf.Abs(angleInDegrees) > 0.5f && rotationAxis.sqrMagnitude > 0.0001f && !float.IsNaN(rotationAxis.x))
                _rigidbody.angularVelocity = rotationAxis.normalized * (angleInDegrees * Mathf.Deg2Rad * rotationMagnetSpeed);
            else
                _rigidbody.angularVelocity = Vector3.Lerp(_rigidbody.angularVelocity, Vector3.zero, Time.fixedDeltaTime * 15f);
        }

        public void ChangeGrabDistance(float scrollDelta)
        {
            if (!IsHoldingItem) return;

            float direction = Mathf.Sign(scrollDelta);
            grabDistance += direction * scrollSensitivity;
            grabDistance = Mathf.Clamp(grabDistance, minGrabDistance, maxGrabDistance);
        }

        public void UpdateScreenPosition(Vector2 screenPosition, float radius)
        {
            _screenPosition = screenPosition;
            _radius = radius;
        }
    }
}