using EscapeCube.PlayerComponents;
using EscapeCube.PlayerComponents.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EscapeCube.Items
{
    public class Paper : PhysicalItem, IButtonInteractable
    {
        private static int _activeWritingCount;
        public static bool IsAnyPaperWriting => _activeWritingCount > 0;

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

        [Header("Inspect / Zoom Distance")]
        [SerializeField] private float _minInspectDistance = 0.2f;
        [SerializeField] private float _maxInspectDistance = 0.65f;
        [SerializeField] private float _defaultInspectDistance = 0.35f;

        [Header("Typing Options")]
        [SerializeField] private bool _multiline = true;
        [SerializeField] private int _maxCharacters = 0;
        [SerializeField] private bool _endWritingOnSubmit;
        [SerializeField] private float _caretBlinkRate = 0.5f;

        [Header("Events")]
        public UnityEvent<string> OnTextChanged;

        private bool _isWriting;
        private bool _countedAsWriting;
        private bool _canButtonInteract;
        private bool _boundClearListener;
        private bool _subscribedKeyboardInput;
        private TouchScreenKeyboard _touchKeyboard;
        private int _writingStartFrame = -1;
        private int _lastReturnFrame = -1;
        private float _caretTimer;
        private bool _caretVisible = true;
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

            if (_displayText != null)
                _displayText.raycastTarget = false;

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

        private void Update()
        {
            if (!_isWriting)
                return;

            if (_touchKeyboard != null)
            {
                string kbText = _touchKeyboard.text ?? string.Empty;
                if (_maxCharacters > 0 && kbText.Length > _maxCharacters)
                    kbText = kbText.Substring(0, _maxCharacters);

                if (kbText != _text)
                {
                    _text = kbText;
                    SyncTextUI();
                    OnTextChanged?.Invoke(_text);
                }

                if (_touchKeyboard.status == TouchScreenKeyboard.Status.Done
                    || _touchKeyboard.status == TouchScreenKeyboard.Status.Canceled
                    || _touchKeyboard.status == TouchScreenKeyboard.Status.LostFocus)
                {
                    bool submitted = _touchKeyboard.status == TouchScreenKeyboard.Status.Done;
                    _touchKeyboard = null;

                    if (submitted && _endWritingOnSubmit)
                    {
                        EndWriting();
                        return;
                    }
                }
            }

            if (_inputField == null && _displayText != null)
            {
                _caretTimer += Time.deltaTime;
                if (_caretTimer >= _caretBlinkRate)
                {
                    _caretTimer = 0f;
                    _caretVisible = !_caretVisible;
                    RefreshDisplayText();
                }
            }

#if UNITY_EDITOR || UNITY_STANDALONE
            if (Keyboard.current != null)
            {
                if (Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    EndWriting();
                    return;
                }

                if (_inputField == null
                    && Time.frameCount != _writingStartFrame
                    && Time.frameCount != _lastReturnFrame
                    && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
                {
                    HandleReturnPressed();
                }
            }
#endif
        }

        private void OnDestroy()
        {
            StopDirectTyping();
            SetWritingCounted(false);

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
            SetWritingCounted(false);
            StopDirectTyping();
            _canButtonInteract = false;
            SetEditingUIState(false);
            RefreshDisplayText();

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
                {
                    hand.SetCameraFacingRotationOffset(_writeRotationOffset);
                    hand.UpdateHoldLockDistances(_minInspectDistance, _maxInspectDistance);
                }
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
            _writingStartFrame = Time.frameCount;
            SetWritingCounted(true);
            _caretTimer = 0f;
            _caretVisible = true;

            PlayerHand hand = GameManager.Instance != null && GameManager.Instance.Player != null
                ? GameManager.Instance.Player.PlayerHand
                : null;

            if (hand != null && hand.InHand == (IInteractable)this)
            {
                hand.SetHoldLocked(true, _minInspectDistance, _maxInspectDistance, _defaultInspectDistance);
                hand.SetFaceCamera(true, _writeRotationOffset);
            }

            SyncTextUI();
            SetEditingUIState(true);

            if (_inputField != null)
            {
                _inputField.Select();
                _inputField.ActivateInputField();
            }
            else
            {
                StartDirectTyping();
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
            SetWritingCounted(false);
            StopDirectTyping();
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
            if (_maxCharacters > 0 && _text.Length > _maxCharacters)
                _text = _text.Substring(0, _maxCharacters);

            SyncTextUI();
            OnTextChanged?.Invoke(_text);
        }

        public void ClearText() => SetText(string.Empty);

        private void StartDirectTyping()
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);

            if (TouchScreenKeyboard.isSupported)
            {
                _touchKeyboard = TouchScreenKeyboard.Open(
                    _text ?? string.Empty,
                    TouchScreenKeyboardType.Default,
                    autocorrection: false,
                    multiline: _multiline
                );

                if (_touchKeyboard != null && _maxCharacters > 0)
                    _touchKeyboard.characterLimit = _maxCharacters;
            }
            else if (!_subscribedKeyboardInput && Keyboard.current != null)
            {
                Keyboard.current.onTextInput += HandleKeyboardChar;
                _subscribedKeyboardInput = true;
            }
        }

        private void StopDirectTyping()
        {
            if (_touchKeyboard != null)
            {
                _touchKeyboard.active = false;
                _touchKeyboard = null;
            }

            if (_subscribedKeyboardInput && Keyboard.current != null)
                Keyboard.current.onTextInput -= HandleKeyboardChar;

            _subscribedKeyboardInput = false;
        }

        private void HandleKeyboardChar(char c)
        {
            if (!_isWriting || Time.frameCount == _writingStartFrame)
                return;

            string current = _text ?? string.Empty;

            if (c == '\b')
            {
                if (current.Length > 0)
                    current = current.Substring(0, current.Length - 1);
            }
            else if (c == '\r' || c == '\n')
            {
                if (Time.frameCount != _lastReturnFrame)
                    HandleReturnPressed();
                return;
            }
            else if (!char.IsControl(c))
            {
                if (_maxCharacters <= 0 || current.Length < _maxCharacters)
                    current += c;
            }
            else
            {
                return;
            }

            _text = current;
            _caretTimer = 0f;
            _caretVisible = true;
            SyncTextUI();
            OnTextChanged?.Invoke(_text);
        }

        private void HandleReturnPressed()
        {
            _lastReturnFrame = Time.frameCount;

            if (_endWritingOnSubmit)
            {
                EndWriting();
                return;
            }

            if (!_multiline)
                return;

            string current = _text ?? string.Empty;
            if (_maxCharacters > 0 && current.Length >= _maxCharacters)
                return;

            _text = current + '\n';
            _caretTimer = 0f;
            _caretVisible = true;
            SyncTextUI();
            OnTextChanged?.Invoke(_text);
        }

        private void HandleInputValueChanged(string value)
        {
            _text = value ?? string.Empty;
            RefreshDisplayText();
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

            RefreshDisplayText();
        }

        private void RefreshDisplayText()
        {
            if (_displayText == null)
                return;

            string safeText = _text ?? string.Empty;
            bool showCaret = _isWriting && _inputField == null && _caretVisible;
            _displayText.text = showCaret ? safeText + "|" : safeText;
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

            bool needsWorldCanvasInput = editing && (_inputField != null || _clearButton != null || _editUI != null);

            if (_worldCanvas != null && needsWorldCanvasInput && _worldCanvas.renderMode == RenderMode.WorldSpace && _worldCanvas.worldCamera == null
                && GameManager.Instance != null && GameManager.Instance.Player != null)
            {
                _worldCanvas.worldCamera = GameManager.Instance.Player.Camera;
            }

            if (_graphicRaycaster != null && _worldCanvas != null && _worldCanvas.renderMode == RenderMode.WorldSpace)
                _graphicRaycaster.enabled = needsWorldCanvasInput;
        }

        private void SetWritingCounted(bool counted)
        {
            if (_countedAsWriting == counted)
                return;

            _countedAsWriting = counted;
            _activeWritingCount = Mathf.Max(0, _activeWritingCount + (counted ? 1 : -1));
        }

        private void CacheCanvasComponents()
        {
            Transform searchRoot = _editUI != null
                ? _editUI.transform
                : _inputField != null
                    ? _inputField.transform
                    : _displayText != null
                        ? _displayText.transform
                        : transform;

            _worldCanvas = searchRoot.GetComponentInParent<Canvas>(true);
            if (_worldCanvas == null)
                _worldCanvas = GetComponentInChildren<Canvas>(true);

            if (_worldCanvas != null)
                _graphicRaycaster = _worldCanvas.GetComponent<GraphicRaycaster>();
        }
    }
}
