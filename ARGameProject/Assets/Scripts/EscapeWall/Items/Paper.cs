using EscapeWall.PlayerComponents;
using EscapeWall.PlayerComponents.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EscapeWall.Items
{
    public class Paper : PhysicalItem, IButtonInteractable
    {
        [Header("Paper Content")]
        [SerializeField, TextArea(3, 10)] private string _text;

        [Header("Paper UI")]
        [SerializeField] private TMP_InputField _inputField;
        [SerializeField] private TMP_Text _displayText;
        [SerializeField] private GameObject _editUI;
        [SerializeField] private Button _clearButton;

        [Header("Interaction Button")]
        [SerializeField] private string _writeButtonText = "Write";
        [SerializeField] private string _doneButtonText = "Done";

        [Header("Writing Rotation")]
        [SerializeField] private Vector3 _writeRotationOffset;

        [Header("Options")]
        [SerializeField] private bool _endWritingOnSubmit;

        [Header("Events")]
        public UnityEvent<string> OnTextChanged;

        private bool _isWriting;
        private bool _canButtonInteract;
        private bool _boundClearListener;
        private Canvas _worldCanvas;
        private GraphicRaycaster _graphicRaycaster;

        public bool IsWriting => _isWriting;
        public string Text => _text;

        public string ButtonText => _isWriting ? _doneButtonText : _writeButtonText;
        public bool CanButtonInteract => _canButtonInteract;

        protected override void Awake()
        {
            base.Awake();

            CacheCanvasComponents();

            if (_inputField != null)
            {
                _inputField.onValueChanged.AddListener(HandleInputValueChanged);
                _inputField.onSubmit.AddListener(HandleInputSubmit);
            }

            if (_clearButton != null && _clearButton.onClick.GetPersistentEventCount() == 0)
            {
                _clearButton.onClick.AddListener(ClearText);
                _boundClearListener = true;
            }

            SyncTextUI();
            SetEditingUIState(false);
        }

        private void OnDestroy()
        {
            if (_inputField != null)
            {
                _inputField.onValueChanged.RemoveListener(HandleInputValueChanged);
                _inputField.onSubmit.RemoveListener(HandleInputSubmit);
            }

            if (_boundClearListener && _clearButton != null)
                _clearButton.onClick.RemoveListener(ClearText);
        }

        private void OnDisable()
        {
            if (!_isWriting)
                return;

            _isWriting = false;
            _canButtonInteract = false;
            SetEditingUIState(false);

            PlayerHand hand = GameManager.Instance != null && GameManager.Instance.Player != null
                ? GameManager.Instance.Player.PlayerHand
                : null;

            if (hand != null && hand.InHand == (IInteractable)this)
                hand.Drop(this);
        }

        private void OnValidate()
        {
            if (!Application.isPlaying)
                return;

            if (_isWriting)
            {
                PlayerHand hand = GameManager.Instance != null && GameManager.Instance.Player != null
                    ? GameManager.Instance.Player.PlayerHand
                    : null;

                if (hand != null && hand.InHand == (IInteractable)this)
                    hand.SetCameraFacingRotationOffset(_writeRotationOffset);
            }
        }

        public void Interact() => ToggleWriting();

        public override void BeginInteract(Vector3 screenPosition, float radius)
        {
            base.BeginInteract(screenPosition, radius);
            _canButtonInteract = true;
        }

        public override void EndInteraction()
        {
            if (_isWriting)
                EndWriting(dropIfNoFinger: false);

            _canButtonInteract = false;
            base.EndInteraction();
        }

        public void ToggleWriting()
        {
            if (_isWriting)
                EndWriting();
            else
                BeginWriting();
        }

        public void BeginWriting()
        {
            if (_isWriting)
                return;

            _isWriting = true;

            PlayerHand hand = GameManager.Instance != null && GameManager.Instance.Player != null
                ? GameManager.Instance.Player.PlayerHand
                : null;

            if (hand != null && hand.InHand == (IInteractable)this)
            {
                hand.SetHoldLocked(true);
                hand.SetFaceCamera(true, _writeRotationOffset);
            }

            SyncTextUI();
            SetEditingUIState(true);

            if (_inputField != null)
            {
                _inputField.Select();
                _inputField.ActivateInputField();
            }
        }

        public void EndWriting() => EndWriting(dropIfNoFinger: true);

        private void EndWriting(bool dropIfNoFinger)
        {
            if (!_isWriting)
                return;

            if (_inputField != null)
                _text = _inputField.text;

            _isWriting = false;
            SyncTextUI();
            SetEditingUIState(false);

            Player player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            PlayerHand hand = player != null ? player.PlayerHand : null;

            if (hand != null && hand.InHand == (IInteractable)this)
            {
                hand.SetHoldLocked(false);
                hand.SetFaceCamera(false);
            }

            if (dropIfNoFinger && player != null && !player.InputHandler.HasActiveFinger)
            {
                if (player.InteractionManager != null && player.InteractionManager.CurrentInteraction == (IInteractable)this)
                    player.InteractionManager.EndInteraction();
                else if (hand != null && hand.InHand == (IInteractable)this)
                    hand.Drop(this);
            }
        }

        public void SetText(string newText)
        {
            _text = newText ?? string.Empty;
            SyncTextUI();
            OnTextChanged?.Invoke(_text);
        }

        public void ClearText() => SetText(string.Empty);

        private void HandleInputValueChanged(string value)
        {
            _text = value ?? string.Empty;

            if (_displayText != null)
                _displayText.text = _text;

            OnTextChanged?.Invoke(_text);
        }

        private void HandleInputSubmit(string value)
        {
            _text = value ?? string.Empty;
            SyncTextUI();

            if (_endWritingOnSubmit && _isWriting)
                EndWriting();
        }

        private void SyncTextUI()
        {
            string safeText = _text ?? string.Empty;

            if (_inputField != null && _inputField.text != safeText)
                _inputField.SetTextWithoutNotify(safeText);

            if (_displayText != null)
                _displayText.text = safeText;
        }

        private void SetEditingUIState(bool editing)
        {
            if (_editUI != null)
                _editUI.SetActive(editing);

            if (_inputField != null)
            {
                _inputField.readOnly = !editing;
                if (!editing)
                    _inputField.DeactivateInputField();
            }

            if (_worldCanvas != null && editing && _worldCanvas.renderMode == RenderMode.WorldSpace && _worldCanvas.worldCamera == null
                && GameManager.Instance != null && GameManager.Instance.Player != null)
            {
                _worldCanvas.worldCamera = GameManager.Instance.Player.Camera;
            }

            if (_graphicRaycaster != null && _worldCanvas != null && _worldCanvas.renderMode == RenderMode.WorldSpace)
                _graphicRaycaster.enabled = editing;
        }

        private void CacheCanvasComponents()
        {
            Transform searchRoot = _editUI != null
                ? _editUI.transform
                : _inputField != null
                    ? _inputField.transform
                    : transform;

            _worldCanvas = searchRoot.GetComponentInParent<Canvas>(true);
            if (_worldCanvas == null)
                _worldCanvas = GetComponentInChildren<Canvas>(true);

            if (_worldCanvas != null)
                _graphicRaycaster = _worldCanvas.GetComponent<GraphicRaycaster>();
        }
    }
}
