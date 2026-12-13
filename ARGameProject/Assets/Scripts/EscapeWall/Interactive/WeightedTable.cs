using System.Collections.Generic;
using EscapeWall.PlayerComponents;
using UnityEngine;
using UnityEngine.Events;

namespace EscapeWall.Interactive
{
    public class WeightedTable : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("Transform that moves up and down if no Rigidbody is assigned. Defaults to this object's transform.")]
        [SerializeField] private Transform _movingTransform;
        [Tooltip("Kinematic Rigidbody to move via MovePosition (auto-detected from Moving Transform or this object if empty).")]
        [SerializeField] private Rigidbody _movingRigidbody;

        [Header("Weight & Trigger")]
        [Tooltip("Total mass required to reach Max Drop Distance and fire OnWeightReached.")]
        [SerializeField] private float _targetMass = 10f;
        [SerializeField] private float _triggerTolerance = 0.001f;
        [SerializeField] private bool _triggerOnce = false;
        [SerializeField] private bool _ignoreHeldItem = true;
        [SerializeField] private LayerMask _weightLayers = ~0;

        [Header("Movement")]
        [Tooltip("Total distance (in meters) the table drops when CurrentMass reaches TargetMass.")]
        [SerializeField] private float _maxDropDistance = 0.3125f;
        [SerializeField] private float _moveSpeed = 1f;
        [SerializeField] private Vector3 _moveDirection = Vector3.down;

        [Header("Events")]
        public UnityEvent OnWeightReached;
        public UnityEvent OnWeightLost;
        public UnityEvent<float> OnMassChanged;
        public UnityEvent<float> OnProgressChanged;

        private readonly Collider[] _overlapBuffer = new Collider[64];
        private readonly HashSet<Rigidbody> _uniqueBodies = new();

        private Transform _resolvedMoveTarget;
        private Collider[] _triggerColliders;
        private Vector3 _startLocalPosition;
        private float _currentMass;
        private int _restingObjectCount;
        private bool _isTriggered;

        public float CurrentMass => _currentMass;
        public int ObjectCount => _restingObjectCount;
        public bool IsTriggered => _isTriggered;
        public float Progress => _targetMass > 0f ? Mathf.Clamp01(_currentMass / _targetMass) : 1f;

        private void Awake()
        {
            if (_movingRigidbody == null)
            {
                if (_movingTransform != null)
                    _movingRigidbody = _movingTransform.GetComponent<Rigidbody>();
                if (_movingRigidbody == null)
                    _movingRigidbody = GetComponent<Rigidbody>();
            }

            if (_movingRigidbody != null)
            {
                _movingRigidbody.isKinematic = true;
                _movingRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
                _resolvedMoveTarget = _movingRigidbody.transform;
            }
            else
            {
                _resolvedMoveTarget = _movingTransform != null ? _movingTransform : transform;
            }

            _triggerColliders = GetComponentsInChildren<Collider>(true);
            _startLocalPosition = _resolvedMoveTarget.localPosition;

            Physics.SyncTransforms();
            EvaluateMass();
        }

        private void OnEnable()
        {
            if (_resolvedMoveTarget == null)
                return;

            Physics.SyncTransforms();
            EvaluateMass();
        }

        private void FixedUpdate()
        {
            EvaluateMass();
            UpdateTablePosition();
        }

        private void EvaluateMass()
        {
            Rigidbody heldBody = GetHeldRigidbody();
            float totalMass = 0f;

            _uniqueBodies.Clear();

            if (_triggerColliders != null)
            {
                foreach (Collider triggerCol in _triggerColliders)
                {
                    if (triggerCol == null || !triggerCol.enabled || !triggerCol.gameObject.activeInHierarchy || !triggerCol.isTrigger)
                        continue;

                    int hitCount = OverlapTriggerCollider(triggerCol);
                    for (int i = 0; i < hitCount; i++)
                    {
                        Collider col = _overlapBuffer[i];
                        if (!IsValidWeightCollider(col, out Rigidbody rb))
                            continue;

                        if (_ignoreHeldItem && rb == heldBody)
                            continue;

                        if (_uniqueBodies.Add(rb))
                            totalMass += rb.mass;
                    }
                }
            }

            _restingObjectCount = _uniqueBodies.Count;

            if (!Mathf.Approximately(totalMass, _currentMass))
            {
                _currentMass = totalMass;
                OnMassChanged?.Invoke(_currentMass);
                OnProgressChanged?.Invoke(Progress);
            }

            bool meetsTarget = _currentMass >= _targetMass - _triggerTolerance;

            if (meetsTarget && !_isTriggered)
            {
                _isTriggered = true;
                OnWeightReached?.Invoke();
            }
            else if (!meetsTarget && _isTriggered && !_triggerOnce)
            {
                _isTriggered = false;
                OnWeightLost?.Invoke();
            }
        }

        private void UpdateTablePosition()
        {
            if (_resolvedMoveTarget == null)
                return;

            float dropDistance = Progress * _maxDropDistance;

            Vector3 dir = _moveDirection.sqrMagnitude > 0.0001f ? _moveDirection.normalized : Vector3.down;
            Vector3 targetLocalPos = _startLocalPosition + dir * dropDistance;

            bool useKinematicBody = _movingRigidbody != null && _movingRigidbody.isKinematic;
            Transform parent = _resolvedMoveTarget.parent;

            Vector3 currentLocalPos = useKinematicBody
                ? (parent != null
                    ? parent.InverseTransformPoint(_movingRigidbody.position)
                    : _movingRigidbody.position)
                : _resolvedMoveTarget.localPosition;

            if ((targetLocalPos - currentLocalPos).sqrMagnitude <= 0.0000001f)
                return;

            foreach (Rigidbody rb in _uniqueBodies)
            {
                if (rb != null && rb.IsSleeping())
                    rb.WakeUp();
            }

            Vector3 nextLocalPos = Vector3.MoveTowards(
                currentLocalPos,
                targetLocalPos,
                _moveSpeed * Time.fixedDeltaTime
            );

            if (useKinematicBody)
            {
                Vector3 nextWorldPos = parent != null
                    ? parent.TransformPoint(nextLocalPos)
                    : nextLocalPos;

                _movingRigidbody.MovePosition(nextWorldPos);
            }
            else
            {
                _resolvedMoveTarget.localPosition = nextLocalPos;
            }
        }

        private int OverlapTriggerCollider(Collider triggerCol)
        {
            if (triggerCol is BoxCollider box)
            {
                Vector3 center = box.transform.TransformPoint(box.center);
                Vector3 lossy = box.transform.lossyScale;
                Vector3 halfExtents = new Vector3(
                    Mathf.Abs(box.size.x * lossy.x) * 0.5f,
                    Mathf.Abs(box.size.y * lossy.y) * 0.5f,
                    Mathf.Abs(box.size.z * lossy.z) * 0.5f
                );

                return Physics.OverlapBoxNonAlloc(center, halfExtents, _overlapBuffer, box.transform.rotation, _weightLayers, QueryTriggerInteraction.Ignore);
            }

            if (triggerCol is SphereCollider sphere)
            {
                Vector3 center = sphere.transform.TransformPoint(sphere.center);
                Vector3 lossy = sphere.transform.lossyScale;
                float maxScale = Mathf.Max(Mathf.Abs(lossy.x), Mathf.Max(Mathf.Abs(lossy.y), Mathf.Abs(lossy.z)));
                return Physics.OverlapSphereNonAlloc(center, sphere.radius * maxScale, _overlapBuffer, _weightLayers, QueryTriggerInteraction.Ignore);
            }

            if (triggerCol is CapsuleCollider capsule)
            {
                Vector3 lossy = capsule.transform.lossyScale;
                Vector3 axis;
                float heightScale;
                float radiusScale;

                switch (capsule.direction)
                {
                    case 0:
                        axis = Vector3.right;
                        heightScale = Mathf.Abs(lossy.x);
                        radiusScale = Mathf.Max(Mathf.Abs(lossy.y), Mathf.Abs(lossy.z));
                        break;
                    case 2:
                        axis = Vector3.forward;
                        heightScale = Mathf.Abs(lossy.z);
                        radiusScale = Mathf.Max(Mathf.Abs(lossy.x), Mathf.Abs(lossy.y));
                        break;
                    default:
                        axis = Vector3.up;
                        heightScale = Mathf.Abs(lossy.y);
                        radiusScale = Mathf.Max(Mathf.Abs(lossy.x), Mathf.Abs(lossy.z));
                        break;
                }

                float radius = capsule.radius * radiusScale;
                float halfOffset = Mathf.Max(0f, (capsule.height * heightScale) * 0.5f - radius);
                Vector3 worldCenter = capsule.transform.TransformPoint(capsule.center);
                Vector3 worldAxis = capsule.transform.TransformDirection(axis).normalized;

                return Physics.OverlapCapsuleNonAlloc(
                    worldCenter + worldAxis * halfOffset,
                    worldCenter - worldAxis * halfOffset,
                    radius,
                    _overlapBuffer,
                    _weightLayers,
                    QueryTriggerInteraction.Ignore
                );
            }

            Bounds b = triggerCol.bounds;
            return Physics.OverlapBoxNonAlloc(b.center, b.extents, _overlapBuffer, Quaternion.identity, _weightLayers, QueryTriggerInteraction.Ignore);
        }

        private bool IsValidWeightCollider(Collider other, out Rigidbody rb)
        {
            rb = other != null ? other.attachedRigidbody : null;
            if (rb == null || rb.isKinematic)
                return false;

            if ((_weightLayers.value & (1 << other.gameObject.layer)) == 0)
                return false;

            if (rb.transform == transform || rb.transform.IsChildOf(transform))
                return false;

            if (_movingTransform != null && (rb.transform == _movingTransform || rb.transform.IsChildOf(_movingTransform)))
                return false;

            return true;
        }

        private Rigidbody GetHeldRigidbody()
        {
            if (!_ignoreHeldItem)
                return null;

            PlayerHand hand = GameManager.Instance != null && GameManager.Instance.Player != null
                ? GameManager.Instance.Player.PlayerHand
                : null;

            if (hand == null || !hand.HasItem)
                return null;

            return (hand.InHand as Component)?.GetComponentInParent<Rigidbody>();
        }

        private void OnDrawGizmosSelected()
        {
            Transform target = _resolvedMoveTarget != null
                ? _resolvedMoveTarget
                : _movingRigidbody != null
                    ? _movingRigidbody.transform
                    : _movingTransform != null
                        ? _movingTransform
                        : transform;

            Vector3 startLocal = Application.isPlaying ? _startLocalPosition : target.localPosition;
            Vector3 startWorld = target.parent != null
                ? target.parent.TransformPoint(startLocal)
                : startLocal;

            Vector3 dir = _moveDirection.sqrMagnitude > 0.0001f ? _moveDirection.normalized : Vector3.down;
            Vector3 endWorld = target.parent != null
                ? target.parent.TransformPoint(startLocal + dir * _maxDropDistance)
                : startWorld + dir * _maxDropDistance;

            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(startWorld, 0.03f);

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(endWorld, 0.03f);

            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(startWorld, endWorld);
        }
    }
}
