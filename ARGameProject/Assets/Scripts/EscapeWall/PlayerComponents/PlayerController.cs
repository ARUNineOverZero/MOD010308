using EscapeWall.PlayerComponents.Interaction;
using TMPro;
using UnityEngine;

namespace EscapeWall.PlayerComponents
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
            if (Physics.Raycast(ray, out RaycastHit hit, _interactionDistance, _layerMask))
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
            if (Physics.Raycast(ray, out RaycastHit hit, _interactionDistance, _layerMask))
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