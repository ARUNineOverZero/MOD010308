using System.Collections.Generic;
using EscapeWall.Items;
using UnityEngine;
using UnityEngine.Events;

namespace EscapeWall
{
    public class CameraEnterTrigger : MonoBehaviour
    {
        [SerializeField] private Transform _player1Transform;
        [SerializeField] private Transform _player2Transform;

        [SerializeField] private Transform _playerTransform;
        [SerializeField] private Vector3 _boxSize = Vector3.one;

        [Header("Events")]
        public UnityEvent OnEnter;
        public UnityEvent OnExit;

        private readonly Dictionary<PhysicalItem, HashSet<Collider>> _itemColliders = new();
        private readonly List<PhysicalItem> _staleItems = new();
        private readonly List<Collider> _staleColliders = new();
        private bool _playerInside;
        private bool _wasInside;

        private void Start()
        {
            if (_playerTransform == null && GameManager.Instance != null)
                _playerTransform = GameManager.Instance.Player.transform;
        }

        private void OnDisable()
        {
            _playerInside = false;
            _itemColliders.Clear();
            _staleItems.Clear();
            _staleColliders.Clear();

            if (_wasInside)
            {
                _wasInside = false;
                OnExit?.Invoke();
            }
        }

        private void Update()
        {
            PruneStaleItems();

            bool playerInBox = IsInsideBox(_playerTransform);
            bool isInside = playerInBox || _playerInside || _itemColliders.Count > 0;

            if (isInside && !_wasInside)
                OnEnter?.Invoke();

            if (!isInside && _wasInside)
                OnExit?.Invoke();

            _wasInside = isInside;
        }

        private void PruneStaleItems()
        {
            if (_itemColliders.Count == 0)
                return;

            _staleItems.Clear();

            foreach (var kvp in _itemColliders)
            {
                PhysicalItem item = kvp.Key;
                HashSet<Collider> cols = kvp.Value;

                if (item == null || !item.enabled || !item.gameObject.activeInHierarchy || item.Rigidbody == null)
                {
                    _staleItems.Add(item);
                    continue;
                }

                _staleColliders.Clear();
                foreach (Collider c in cols)
                {
                    if (c == null || !c.enabled || !c.gameObject.activeInHierarchy)
                        _staleColliders.Add(c);
                }

                foreach (Collider c in _staleColliders)
                    cols.Remove(c);

                if (cols.Count == 0)
                    _staleItems.Add(item);
            }

            foreach (PhysicalItem item in _staleItems)
                _itemColliders.Remove(item);
        }

        private bool IsInsideBox(Transform target)
        {
            if (target == null) return false;

            Vector3 local = transform.InverseTransformPoint(target.position);
            Vector3 half = _boxSize * 0.5f;

            return Mathf.Abs(local.x) <= half.x &&
                   Mathf.Abs(local.y) <= half.y &&
                   Mathf.Abs(local.z) <= half.z;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, _boxSize);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsPlayer(other.transform))
            {
                _playerInside = true;
                return;
            }

            PhysicalItem item = other.GetComponentInParent<PhysicalItem>();
            if (item != null && item.Rigidbody != null)
            {
                if (!_itemColliders.TryGetValue(item, out HashSet<Collider> cols))
                {
                    cols = new HashSet<Collider>();
                    _itemColliders[item] = cols;
                }

                cols.Add(other);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (IsPlayer(other.transform))
            {
                _playerInside = false;
                return;
            }

            PhysicalItem item = other.GetComponentInParent<PhysicalItem>();
            if (item != null && _itemColliders.TryGetValue(item, out HashSet<Collider> cols))
            {
                cols.Remove(other);
                if (cols.Count == 0)
                {
                    _itemColliders.Remove(item);

                    Vector3 localPosition = transform.InverseTransformPoint(item.transform.position);
                    Transform parent = localPosition.z < 0 ? _player1Transform : _player2Transform;
                    if (parent != null)
                        item.transform.parent = parent;
                }
            }
        }

        private bool IsPlayer(Transform t)
        {
            if (t == null || _playerTransform == null) return false;
            return t == _playerTransform || t.IsChildOf(_playerTransform);
        }
    }
}