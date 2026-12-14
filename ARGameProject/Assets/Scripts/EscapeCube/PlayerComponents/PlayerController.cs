using EscapeCube.PlayerComponents.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EscapeCube.PlayerComponents
{
    public class PlayerController : MonoBehaviour
    {
        [Header("Self Reference")]
        [SerializeField] private PlayerInputHandler _inputHandler;
        [SerializeField] private Camera _camera;
        [SerializeField] private InteractionManager _interactionManager;
        [SerializeField] private PlayerHand _playerHand;

        [Header("Interaction Settings")]
        [SerializeField] private float _interactionDistance = 5f;
        [SerializeField] private LayerMask _layerMask;

        private int _lastLockedFingerCount;
        private Vector2 _lastGestureCenter;
        private float _lastPinchDistance;


        public void Awake()
        {
            if (_inputHandler == null)
                _inputHandler = GameManager.Instance.Player.InputHandler;

            if (_camera == null)
                _camera = GameManager.Instance.Player.Camera;

            if (_interactionManager == null)
                _interactionManager = GameManager.Instance.Player.InteractionManager;

            if (_playerHand == null)
                _playerHand = GameManager.Instance.Player.PlayerHand;
        }

        public void Update()
        {
            IButtonInteractable target = null;

            if (_playerHand != null && _playerHand.HasItem && _playerHand.InHand is IButtonInteractable heldInteractable && heldInteractable.CanButtonInteract)
                target = heldInteractable;
            else
                target = GetButtonIteract(new Vector3(Screen.width * .5f, Screen.height * .5f, 0f));

            _interactionManager.HoverInteract(target);

            HandleLockedInspectGestures();
        }

        private void HandleLockedInspectGestures()
        {
            if (_playerHand == null || !_playerHand.IsHoldLocked || _inputHandler == null)
            {
                _lastLockedFingerCount = 0;
                return;
            }

            var fingers = _inputHandler.ActiveFingers;
            int count = fingers.Count;

            if (count == 0)
            {
                _lastLockedFingerCount = 0;
            }
            else if (count == 1)
            {
                Vector2 pos = default;
                foreach (var f in fingers.Values)
                {
                    pos = f.position;
                    break;
                }

                if (_lastLockedFingerCount == 1)
                {
                    Vector2 dragDelta = pos - _lastGestureCenter;
                    if (dragDelta.sqrMagnitude > 0f)
                        _playerHand.PanLockedScreenPosition(dragDelta);
                }

                _lastGestureCenter = pos;
                _lastLockedFingerCount = 1;
            }
            else
            {
                Vector2 p0 = default;
                Vector2 p1 = default;
                int index = 0;
                foreach (var f in fingers.Values)
                {
                    if (index == 0) p0 = f.position;
                    else if (index == 1) { p1 = f.position; break; }
                    index++;
                }

                Vector2 center = (p0 + p1) * 0.5f;
                float pinchDistance = Vector2.Distance(p0, p1);

                if (_lastLockedFingerCount >= 2)
                {
                    Vector2 dragDelta = center - _lastGestureCenter;
                    if (dragDelta.sqrMagnitude > 0f)
                        _playerHand.PanLockedScreenPosition(dragDelta);

                    float pinchDelta = pinchDistance - _lastPinchDistance;
                    float screenRef = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height));
                    if (!Mathf.Approximately(pinchDelta, 0f))
                    {
                        float distanceDelta = -(pinchDelta / screenRef) * _playerHand.pinchZoomSpeed;
                        _playerHand.AdjustLockedDistance(distanceDelta);
                    }
                }

                _lastGestureCenter = center;
                _lastPinchDistance = pinchDistance;
                _lastLockedFingerCount = 2;
            }

#if UNITY_EDITOR || UNITY_STANDALONE
            if (Mouse.current != null)
            {
                float scrollY = Mouse.current.scroll.ReadValue().y;
                if (!Mathf.Approximately(scrollY, 0f))
                    _playerHand.AdjustLockedDistance(-Mathf.Sign(scrollY) * _playerHand.scrollZoomSpeed);
            }
#endif
        }

        private void OnEnable()
        {
            if (_inputHandler == null) return;

            RegisterActions();
        }

        private void OnDisable()
        {
            if (_inputHandler == null) return;

            DeregisterActions();
        }

        private void RegisterActions()
        {
            _inputHandler.OnFingerDown += HandleFingerDown;
            _inputHandler.OnFingerMove += HandleFingerMove;
            _inputHandler.OnFingerUp += HandleFingerUp;
            _inputHandler.OnInteractPressed += HandleInteractPressed;
        }

        private void DeregisterActions()
        {
            _inputHandler.OnFingerDown -= HandleFingerDown;
            _inputHandler.OnFingerMove -= HandleFingerMove;
            _inputHandler.OnFingerUp -= HandleFingerUp;
            _inputHandler.OnInteractPressed -= HandleInteractPressed;
        }

        private void HandleInteractPressed() => _interactionManager.InteractButtonPressed();


        private bool TryIteract(Vector3 screenPosition, out IInteractable interactable)
        {
            var ray = _camera.ScreenPointToRay(screenPosition);
            if (Physics.Raycast(ray, out RaycastHit hit, _interactionDistance, _layerMask, QueryTriggerInteraction.Ignore))
            {
                interactable = hit.transform.GetComponentInParent<IInteractable>();
                return interactable != null;
            }

            interactable = null;
            return false;
        }

        private IButtonInteractable GetButtonIteract(Vector3 screenPosition)
        {
            var ray = _camera.ScreenPointToRay(screenPosition);
            if (Physics.Raycast(ray, out RaycastHit hit, _interactionDistance, _layerMask, QueryTriggerInteraction.Ignore))
                return hit.transform.GetComponentInParent<IButtonInteractable>();

            return null;
        }

        private void HandleFingerDown(PlayerInputHandler.FingerData data)
        {
            switch (data.fingerId)
            {
                case 0:
                    if (_playerHand != null && _playerHand.IsHoldLocked)
                        break;

                    if (TryIteract(data.position, out IInteractable interactable))
                        _interactionManager.BeginInteraction(interactable, data.position, data.radius);
                    break;
                //case 1:
                //GameManager.Instance.Player.PlayerHand.Throw();
                //break;
                default:
                    break;
            }
        }

        private void HandleFingerMove(PlayerInputHandler.FingerData data)
        {
            switch (data.fingerId)
            {
                case 0:
                    if (_playerHand != null && _playerHand.IsHoldLocked)
                        break;

                    if (_playerHand.HasItem)
                    {
                        _playerHand.UpdateScreenPosition(data.position, data.radius);
                    }
                    else if (_interactionManager.CurrentInteraction != null)
                    {
                        _interactionManager.MoveInteraction(data.position, data.radius);
                    }
                    break;
                default:
                    break;
            }

        }

        private void HandleFingerUp(PlayerInputHandler.FingerData data)
        {
            switch (data.fingerId)
            {
                case 0:
                    if (_playerHand != null && _playerHand.IsHoldLocked)
                        break;

                    _interactionManager.EndInteraction();
                    break;
                default:
                    break;
            }
        }
    }
}