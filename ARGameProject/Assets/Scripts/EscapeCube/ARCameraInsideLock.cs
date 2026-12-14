using System.Linq;
using TMPro;
using UnityEngine;

namespace EscapeCube
{
    public class ARCameraInsideLock : MonoBehaviour
    {
        [Header("References")]
        public Camera arCamera;
        [SerializeField] private GameObject _worldRoot;
        [SerializeField] private Transform _arrow;
        [SerializeField] private Transform _ball;

        [Header("Layers")]
        [SerializeField] private string _hiddenLayerName = "WorldHidden";
        [SerializeField] private LayerMask _layersToIgnore;

        private int _hiddenLayer;
        private int _originalLayer;

        [Header("Sphere Check")]
        public float sphereRadius = 0.05f;

        [Header("Ball Screen Size")]
        [SerializeField] private float _minScreenSize = 40f;
        [SerializeField] private float _maxScreenSize = 200f;
        [SerializeField] private float _referenceDistance = 1.5f;
        [SerializeField] private float _baseBallScale = 0.1f;

        [Header("Filtering")]
        public LayerMask blockingLayers = ~0;

        [Header("Arrow")]
        [SerializeField] private float _arrowDistance = 0.4f;

        [Header("Guidance UI")]
        [SerializeField] private TMP_Text _guidanceText;
        [Tooltip("Optional parent panel/container to toggle with the guidance text. Defaults to Guidance Text's GameObject.")]
        [SerializeField] private GameObject _guidanceContainer;
        [SerializeField, TextArea(2, 4)] private string _followArrowMessage = "Out of bounds! Follow the arrow to find the ball.";
        [SerializeField, TextArea(2, 4)] private string _walkToBallMessage = "Walk the phone into the ball to return to the play area.";

        private Vector3 _lockPosition;
        private bool _isLocked;
        public bool IsLocked => _isLocked;
        private Vector3 _localPreviousPosition;
        private bool _isCapturing = false;

        private void Start()
        {
            if (arCamera == null)
                arCamera = Camera.main;

            SetPreviousPoint(arCamera.transform.position);

            if (_arrow != null)
                _arrow.gameObject.SetActive(false);

            if (_ball != null)
                _ball.gameObject.SetActive(false);

            SetGuidanceVisible(false);

            _hiddenLayer = LayerMask.NameToLayer(_hiddenLayerName);
            if (_worldRoot != null)
                _originalLayer = _worldRoot.layer;
        }

        private void Update()
        {
            if (!_isCapturing) return;

            Vector3 currentPos = arCamera.transform.position;
            var worldPosition = _worldRoot.transform.TransformPoint(_localPreviousPosition);
            bool sphereOverlapping = IsSphereOverlapping(currentPos, out Collider[] currentHits) && !CollidersContainARCameraInsideLockIgnore(currentHits);
            bool wasOverlapping = IsSphereOverlapping(worldPosition, out Collider[] previousHits) && !CollidersContainARCameraInsideLockIgnore(previousHits);

            if (!_isLocked && sphereOverlapping && !wasOverlapping)
            {
                _lockPosition = _localPreviousPosition;
                SetLock(true);
            }

            if (_isLocked && !sphereOverlapping && HasLineOfSight(currentPos))
                SetLock(false);

            if (_isLocked)
                UpdateIndicators();

            SetPreviousPoint(currentPos);
        }

        public void StartCapture()
        {
            _isCapturing = true;
            //if(_isLocked)
                //SetIndicatorsActive(true);
        }

        public void EndCapture()
        {
            _isCapturing = false;
            SetIndicatorsActive(false);

        }

        private void SetIndicatorsActive(bool isActive)
        {
            if (_arrow != null)
                _arrow.gameObject.SetActive(isActive);

            if (_ball != null)
                _ball.gameObject.SetActive(isActive);

            SetGuidanceVisible(isActive);
        }

        private void SetPreviousPoint(Vector3 position)
        {
            _localPreviousPosition = _worldRoot.transform.InverseTransformPoint(position);
        }

        private void UpdateIndicators()
        {
            bool ballOnScreen = false;
            Vector3 lockWorldPos = _worldRoot != null
                ? _worldRoot.transform.TransformPoint(_lockPosition)
                : _lockPosition;

            if (_ball != null)
            {
                _ball.gameObject.SetActive(true);
                _ball.position = lockWorldPos;

                Vector3 screenPoint = arCamera.WorldToScreenPoint(_ball.position);

                if (screenPoint.z > 0f)
                {
                    ballOnScreen = screenPoint.x > 0f && screenPoint.x < Screen.width
                                   && screenPoint.y > 0f && screenPoint.y < Screen.height;

                    float distance = Vector3.Distance(arCamera.transform.position, _ball.position);
                    float t = Mathf.Clamp01(_referenceDistance / Mathf.Max(distance, 0.01f));
                    float targetScreenSize = Mathf.Lerp(_minScreenSize, _maxScreenSize, t);

                    float worldScale = targetScreenSize * distance / (arCamera.pixelHeight * 0.5f) * Mathf.Tan(arCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
                    worldScale = Mathf.Max(worldScale, 0.01f);

                    _ball.localScale = Vector3.one * worldScale;
                }
                else
                    _ball.localScale = Vector3.one * _baseBallScale;
            }

            if (_arrow != null)
            {
                _arrow.gameObject.SetActive(!ballOnScreen);

                if (!ballOnScreen)
                {
                    _arrow.position = arCamera.transform.position + arCamera.transform.forward * _arrowDistance;

                    Vector3 lookDir = lockWorldPos - _arrow.position;
                    if (lookDir.sqrMagnitude > 0.001f)
                        _arrow.rotation = Quaternion.LookRotation(lookDir);
                }
            }

            UpdateGuidanceUI(ballOnScreen);
        }

        private void UpdateGuidanceUI(bool ballOnScreen)
        {
            SetGuidanceVisible(true);

            if (_guidanceText == null)
                return;

            string message = ballOnScreen ? _walkToBallMessage : _followArrowMessage;
            if (_guidanceText.text != message)
                _guidanceText.text = message;
        }

        private void SetGuidanceVisible(bool visible)
        {
            GameObject target = _guidanceContainer != null
                ? _guidanceContainer
                : _guidanceText != null
                    ? _guidanceText.gameObject
                    : null;

            if (target != null && target.activeSelf != visible)
                target.SetActive(visible);
        }

        private bool IsSphereOverlapping(Vector3 center, out Collider[] hits)
        {
            hits = Physics.OverlapSphere(center, sphereRadius, blockingLayers);
            return hits.Length > 0;
        }

        private bool CollidersContainARCameraInsideLockIgnore(Collider[] hits)
        {
            return hits.Any(x => x.gameObject.tag == "ARCameraLockIgnore");
        }

        private bool HasLineOfSight(Vector3 from)
        {
            Vector3 dir = _worldRoot.transform.TransformPoint(_lockPosition) - from;
            float dist = dir.magnitude;

            if (dist < 0.01f)
                return true;

            return !Physics.Raycast(from, dir.normalized, dist, blockingLayers);
        }

        public void SetLockHidden()
        {
            if(_isLocked) return;
            
            _lockPosition = _localPreviousPosition;
            SetLock(true);
        }

        private void SetLock(bool locked)
        {
            _isLocked = locked;

            SetLayerRecursive(_worldRoot, locked ? _hiddenLayer : _originalLayer);

            if (!locked)
            {
                if (_arrow != null)
                    _arrow.gameObject.SetActive(false);

                if (_ball != null)
                    _ball.gameObject.SetActive(false);

                SetGuidanceVisible(false);
            }
            else if (_isCapturing)
            {
                UpdateIndicators();
            }

            Debug.Log(locked ? "Screen Lock" : "Screen Unlock");
        }

        private void SetLayerRecursive(GameObject obj, int layer)
        {
            if ((_layersToIgnore.value & (1 << obj.layer)) == 0)
                obj.layer = layer;

            foreach (Transform child in obj.transform)
                SetLayerRecursive(child.gameObject, layer);
        }

        public void SetLockPosition(Vector3 position)
        {
            _lockPosition = _worldRoot.transform.InverseTransformPoint(position);
            SetLock(true);
        }

        [ContextMenu("Unlock")]
        private void Unlock() => SetLock(false);

        private void OnDrawGizmosSelected()
        {
            if (arCamera == null) return;
            Gizmos.color = _isLocked ? Color.red : Color.green;
            Gizmos.DrawWireSphere(arCamera.transform.position, sphereRadius);
        }
    }
}