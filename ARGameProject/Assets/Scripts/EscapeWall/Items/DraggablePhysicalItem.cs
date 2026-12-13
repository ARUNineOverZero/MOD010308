using EscapeWall.PlayerComponents.Interaction;
using UnityEngine;

namespace EscapeWall.Items
{
    public class DraggablePhysicalItem : PhysicalItem
    {
        [Header("Grab Physics")]
        [SerializeField] private float _spring = 60f;
        [SerializeField] private float _damper = 8f;
        [SerializeField] private float _maxJointDistance = 0f;
        [SerializeField] private float _maxGrabRaycastDistance = 10f;

        [Header("Drag Tuning")]
        [Tooltip("0 = slide horizontally on the floor, 1 = full 3D pull.")]
        [SerializeField, Range(0f, 1f)] private float _verticalPullMultiplier = 1f;
        [Tooltip("Caps how far the anchor can stretch from the grab point (0 = unlimited).")]
        [SerializeField] private float _maxPullDistance = 1f;
        [Tooltip("Automatically releases if the target pulls further than this distance (0 = never auto-release).")]
        [SerializeField] private float _breakDistance = 0f;

        [Header("Damping While Dragging")]
        [SerializeField] private bool _overrideDampingWhileDragging = true;
        [SerializeField] private float _dragLinearDamping = 4f;
        [SerializeField] private float _dragAngularDamping = 4f;

        private Camera _camera;
        private Rigidbody _anchorBody;
        private SpringJoint _springJoint;
        private Vector3 _localGrabPoint;
        private Vector3 _screenPosition;
        private float _grabDistance;
        private bool _isDragging;

        private float _originalLinearDamping;
        private float _originalAngularDamping;
        private bool _savedDamping;

        public bool IsDragging => _isDragging;

        public override void BeginInteract(Vector3 screenPosition, float radius)
        {
            if (_rigidbody == null)
                return;

            _camera = GameManager.Instance != null && GameManager.Instance.Player != null
                ? GameManager.Instance.Player.Camera
                : Camera.main;

            if (_camera == null)
                return;

            CleanupAnchor();

            _screenPosition = screenPosition;
            Vector3 hitPoint = ResolveGrabPoint(screenPosition);
            _grabDistance = Vector3.Distance(_camera.transform.position, hitPoint);
            _localGrabPoint = _rigidbody.transform.InverseTransformPoint(hitPoint);

            CreateAnchorAndJoint(hitPoint);

            if (_overrideDampingWhileDragging)
            {
                _originalLinearDamping = _rigidbody.linearDamping;
                _originalAngularDamping = _rigidbody.angularDamping;
                _savedDamping = true;

                _rigidbody.linearDamping = _dragLinearDamping;
                _rigidbody.angularDamping = _dragAngularDamping;
            }

            _rigidbody.WakeUp();
            _isDragging = true;
            _state = InteractionState.Began;

#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        public override void MoveInteract(Vector3 screenPosition, float radius)
        {
            if (!_isDragging)
                return;

            _screenPosition = screenPosition;
        }

        public override void EndInteraction()
        {
            if (!_isDragging && (_state == InteractionState.None || _state == InteractionState.Ended))
                return;

            _isDragging = false;
            _state = InteractionState.None;

            RestoreDamping();
            CleanupAnchor();
        }

        public override void ReturnToStart()
        {
            EndInteraction();
            base.ReturnToStart();
        }

        private void FixedUpdate()
        {
            if (!_isDragging || _anchorBody == null || _rigidbody == null || _camera == null)
                return;

            Ray ray = _camera.ScreenPointToRay(_screenPosition);
            Vector3 rawTarget = ray.GetPoint(_grabDistance);
            Vector3 currentGrabWorldPoint = _rigidbody.transform.TransformPoint(_localGrabPoint);

            if (_breakDistance > 0f && Vector3.Distance(rawTarget, currentGrabWorldPoint) > _breakDistance)
            {
                if (GameManager.Instance != null && GameManager.Instance.Player != null
                    && GameManager.Instance.Player.InteractionManager.CurrentInteraction == (IInteractable)this)
                {
                    GameManager.Instance.Player.InteractionManager.EndInteraction();
                }
                else
                {
                    EndInteraction();
                }
                return;
            }

            Vector3 targetPosition = rawTarget;

            if (_verticalPullMultiplier < 1f)
            {
                float deltaY = targetPosition.y - currentGrabWorldPoint.y;
                targetPosition.y = currentGrabWorldPoint.y + deltaY * _verticalPullMultiplier;
            }

            if (_maxPullDistance > 0f)
            {
                Vector3 offset = targetPosition - currentGrabWorldPoint;
                if (offset.magnitude > _maxPullDistance)
                    targetPosition = currentGrabWorldPoint + offset.normalized * _maxPullDistance;
            }

            _anchorBody.MovePosition(targetPosition);
        }

        private void OnDisable()
        {
            EndInteraction();
        }

        private void OnDestroy()
        {
            CleanupAnchor();
        }

        private Vector3 ResolveGrabPoint(Vector3 screenPosition)
        {
            Ray ray = _camera.ScreenPointToRay(screenPosition);
            Collider[] colliders = GetComponentsInChildren<Collider>();

            bool foundHit = false;
            float closestDistance = float.MaxValue;
            Vector3 bestPoint = _rigidbody.worldCenterOfMass;

            foreach (Collider col in colliders)
            {
                if (col == null || !col.enabled || col.isTrigger)
                    continue;

                if (col.Raycast(ray, out RaycastHit hit, _maxGrabRaycastDistance) && hit.distance < closestDistance)
                {
                    closestDistance = hit.distance;
                    bestPoint = hit.point;
                    foundHit = true;
                }
            }

            return foundHit ? bestPoint : _rigidbody.worldCenterOfMass;
        }

        private void CreateAnchorAndJoint(Vector3 worldHitPoint)
        {
            GameObject anchorObj = new GameObject($"{name}_GrabAnchor");
            anchorObj.hideFlags = HideFlags.DontSave;
            anchorObj.transform.position = worldHitPoint;

            _anchorBody = anchorObj.AddComponent<Rigidbody>();
            _anchorBody.isKinematic = true;
            _anchorBody.useGravity = false;
            _anchorBody.interpolation = RigidbodyInterpolation.Interpolate;

            _springJoint = anchorObj.AddComponent<SpringJoint>();
            _springJoint.connectedBody = _rigidbody;
            _springJoint.autoConfigureConnectedAnchor = false;
            _springJoint.anchor = Vector3.zero;
            _springJoint.connectedAnchor = _localGrabPoint;
            _springJoint.spring = _spring;
            _springJoint.damper = _damper;
            _springJoint.minDistance = 0f;
            _springJoint.maxDistance = _maxJointDistance;
            _springJoint.tolerance = 0.005f;
        }

        private void RestoreDamping()
        {
            if (!_savedDamping || _rigidbody == null)
                return;

            _rigidbody.linearDamping = _originalLinearDamping;
            _rigidbody.angularDamping = _originalAngularDamping;
            _savedDamping = false;
        }

        private void CleanupAnchor()
        {
            if (_springJoint != null)
            {
                Destroy(_springJoint);
                _springJoint = null;
            }

            if (_anchorBody != null)
            {
                Destroy(_anchorBody.gameObject);
                _anchorBody = null;
            }
        }

        private void OnDrawGizmos()
        {
            if (!_isDragging || _anchorBody == null || _rigidbody == null)
                return;

            Vector3 grabWorldPoint = _rigidbody.transform.TransformPoint(_localGrabPoint);

            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(grabWorldPoint, 0.025f);

            Gizmos.color = Color.green;
            Gizmos.DrawSphere(_anchorBody.position, 0.025f);

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(grabWorldPoint, _anchorBody.position);
        }
    }
}
