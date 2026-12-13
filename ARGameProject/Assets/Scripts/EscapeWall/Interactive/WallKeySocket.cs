using System;
using System.Collections;
using EscapeWall.Items;
using UnityEngine;
using UnityEngine.Events;

namespace EscapeWall.Interactive
{
    public class WallKeySocket : MonoBehaviour
    {
        [Header("Key Settings")]
        [SerializeField] private int _keyId = -1;
        [SerializeField] private Transform _keyAnchor;
        [SerializeField] private float _incorrectCooldown = 1f;

        [Header("Animations")]
        [SerializeField] private TransformAnimation _incorrectKey;
        [SerializeField] private TransformAnimation _correctKey;

        [Header("Appearance")]
        [SerializeField] private Color _color = Color.white;
        [Tooltip("Renderer that uses the shared material")]
        [SerializeField] private Renderer _renderer;
        [Tooltip("Shader color property name")]
        [SerializeField] private string _colorProperty = "_BaseColor";

        [Header("Events")]
        public UnityEvent OnActivated;
        public UnityEvent OnIncorrectKey;

        public event Action Activated;

        private MaterialPropertyBlock _propertyBlock;
        private bool _usingKey;
        private bool _isActivated;
        private bool _activatingCorrectKey;
        private Key _activeIncorrectKey;

        public int KeyID => _keyId;
        public bool IsActivated => _isActivated;

        private void Awake()
        {
            if (_renderer == null)
                _renderer = GetComponentInChildren<Renderer>();

            if (_keyAnchor == null)
                _keyAnchor = transform;

            _propertyBlock = new MaterialPropertyBlock();
            ApplyColor();
        }

        private void OnValidate()
        {
            if (_renderer == null)
                _renderer = GetComponentInChildren<Renderer>();

            ApplyColor();
        }

        private void OnDisable()
        {
            StopAllCoroutines();

            // If room deactivated mid-incorrect animation, restore key physics cleanly.
            if (_activeIncorrectKey != null)
            {
                WallSide parent = GetComponentInParent<WallSide>();
                _activeIncorrectKey.transform.parent = parent != null ? parent.transform : null;
                _activeIncorrectKey.EnableRigidbody();
                _activeIncorrectKey = null;
            }

            // If room deactivated mid-correct turn animation, finish latching on so key is never lost.
            if (_activatingCorrectKey && !_isActivated)
            {
                _activatingCorrectKey = false;
                CompleteActivation();
            }

            _usingKey = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isActivated || _usingKey)
                return;

            Key key = other.gameObject.GetComponentInParent<Key>();
            if (key == null)
                return;

            UseKey(key);
        }

        public void UseKey(Key key)
        {
            if (_isActivated || _usingKey || key == null)
                return;

            if (GameManager.Instance != null && GameManager.Instance.Player != null)
            {
                if (GameManager.Instance.Player.PlayerHand != null)
                    GameManager.Instance.Player.PlayerHand.Drop(key);

                if (GameManager.Instance.Player.InteractionManager != null
                    && GameManager.Instance.Player.InteractionManager.CurrentInteraction == (EscapeWall.PlayerComponents.Interaction.IInteractable)key)
                {
                    GameManager.Instance.Player.InteractionManager.EndInteraction();
                }
            }

            key.EndInteraction();

            if (key.ID == _keyId)
                PlayCorrectKey(key);
            else
                PlayIncorrectKey(key);
        }

        public void SetColor(Color newColor)
        {
            _color = newColor;
            ApplyColor();
        }

        private void PlayIncorrectKey(Key key)
        {
            _usingKey = true;
            _activeIncorrectKey = key;

            Transform t = key.transform;
            key.DisableRigidBody();
            t.parent = _keyAnchor;
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;

            OnIncorrectKey?.Invoke();

            if (_incorrectKey != null && _incorrectKey.keys != null && _incorrectKey.keys.Count >= 2)
            {
                StartCoroutine(_incorrectKey.Play(_incorrectKey.target != null ? null : _keyAnchor, () =>
                {
                    ReleaseIncorrectKey(key);
                    StartCoroutine(IncorrectCooldownRoutine());
                }));
            }
            else
            {
                ReleaseIncorrectKey(key);
                StartCoroutine(IncorrectCooldownRoutine());
            }
        }

        private void ReleaseIncorrectKey(Key key)
        {
            if (key != null)
            {
                WallSide parent = GetComponentInParent<WallSide>();
                key.transform.parent = parent != null ? parent.transform : null;
                key.EnableRigidbody();
            }

            _activeIncorrectKey = null;
        }

        private IEnumerator IncorrectCooldownRoutine()
        {
            yield return new WaitForSeconds(_incorrectCooldown);
            _usingKey = false;
        }

        private void PlayCorrectKey(Key key)
        {
            _usingKey = true;
            _activatingCorrectKey = true;

            Transform t = key.transform;
            if (key.Rigidbody != null)
                Destroy(key.Rigidbody);
            Destroy(key);

            t.parent = _keyAnchor;
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;

            if (_correctKey != null && _correctKey.keys != null && _correctKey.keys.Count >= 2)
            {
                StartCoroutine(_correctKey.Play(_correctKey.target != null ? null : _keyAnchor, CompleteActivation));
            }
            else
            {
                CompleteActivation();
            }
        }

        private void CompleteActivation()
        {
            _activatingCorrectKey = false;
            _usingKey = false;

            if (_isActivated)
                return;

            _isActivated = true;
            Activated?.Invoke();
            OnActivated?.Invoke();
        }

        [ContextMenu("Force Activate (Debug)")]
        private void DebugForceActivate() => CompleteActivation();

        private void ApplyColor()
        {
            if (_renderer == null) return;

            if (_propertyBlock == null)
                _propertyBlock = new MaterialPropertyBlock();

            _renderer.GetPropertyBlock(_propertyBlock);

            int propertyId = Shader.PropertyToID(_colorProperty);
            if (_renderer.sharedMaterial != null && _renderer.sharedMaterial.HasProperty(propertyId))
                _propertyBlock.SetColor(propertyId, _color);
            else if (_renderer.sharedMaterial != null && _renderer.sharedMaterial.HasProperty("_BaseColor"))
                _propertyBlock.SetColor("_BaseColor", _color);
            else
                _propertyBlock.SetColor("_Color", _color);

            _renderer.SetPropertyBlock(_propertyBlock);
        }
    }
}
