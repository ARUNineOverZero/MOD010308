using System.Collections;
using EscapeCube.PlayerComponents;
using EscapeCube.PlayerComponents.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeCube.Items
{
    public class Book : PhysicalItem, IButtonInteractable
    {
        [Header("Scene Reference")]
        [SerializeField] private Transform _pagesLeft;
        [SerializeField] private Transform _pagesRight;

        [Header("Page Content")]
        [SerializeField, TextArea(3, 10)] private string[] _pages;

        [Header("Page UI")]
        [SerializeField] private GameObject _pageCanvas;
        [SerializeField] private TMP_Text _pageTextLeft;
        [SerializeField] private TMP_Text _pageTextRight;
        [SerializeField] private TMP_Text _pageNumberText;
        [SerializeField] private Button _previousPageButton;
        [SerializeField] private Button _nextPageButton;

        [Header("Reading Rotation")]
        [SerializeField] private Vector3 _openRotationOffset;

        [Header("Inspect / Zoom Distance")]
        [SerializeField] private float _minInspectDistance = 0.25f;
        [SerializeField] private float _maxInspectDistance = 0.7f;
        [SerializeField] private float _defaultInspectDistance = 0.4f;

        [Header("Animation")]
        [SerializeField] private float _openSpeed = 1f;
        [SerializeField] private float _openAngle = 90f;

        private float _currentPosition;
        private float _targetPosition;
        private int _currentPage;

        private bool _isOpen;
        private Coroutine _changeStateCoroutine;
        private bool _canButtonInteract;
        private bool _boundPreviousListener;
        private bool _boundNextListener;

        public bool IsOpen => _isOpen;
        public string[] Pages => _pages;
        public int CurrentPage => _currentPage;
        public int PageCount => _pages != null ? _pages.Length : 0;

        public string ButtonText => _isOpen ? "Close" : "Read";
        public bool CanButtonInteract => _canButtonInteract;

        protected override void Awake()
        {
            base.Awake();

            if (_previousPageButton != null && _previousPageButton.onClick.GetPersistentEventCount() == 0)
            {
                _previousPageButton.onClick.AddListener(PreviousPage);
                _boundPreviousListener = true;
            }

            if (_nextPageButton != null && _nextPageButton.onClick.GetPersistentEventCount() == 0)
            {
                _nextPageButton.onClick.AddListener(NextPage);
                _boundNextListener = true;
            }

            if (_pageTextLeft != null) _pageTextLeft.raycastTarget = false;
            if (_pageTextRight != null) _pageTextRight.raycastTarget = false;
            if (_pageNumberText != null) _pageNumberText.raycastTarget = false;

            SetPageCanvasActive(false);
            UpdatePageUI();
        }

        private void OnDestroy()
        {
            if (_boundPreviousListener && _previousPageButton != null)
                _previousPageButton.onClick.RemoveListener(PreviousPage);

            if (_boundNextListener && _nextPageButton != null)
                _nextPageButton.onClick.RemoveListener(NextPage);
        }

        private void OnDisable()
        {
            if (_changeStateCoroutine != null)
            {
                StopCoroutine(_changeStateCoroutine);
                _changeStateCoroutine = null;
            }

            if (_isOpen)
            {
                _isOpen = false;
                _currentPosition = 0f;
                _targetPosition = 0f;
                ApplyPageAngles(0f);
                SetPageCanvasActive(false);
                _canButtonInteract = false;

                PlayerHand hand = GameManager.Instance != null && GameManager.Instance.Player != null
                    ? GameManager.Instance.Player.PlayerHand
                    : null;

                if (hand != null && hand.InHand == (IInteractable)this)
                    hand.Drop(this);
            }
        }

        private void OnValidate()
        {
            if (!Application.isPlaying || !_isOpen)
                return;

            PlayerHand hand = GameManager.Instance != null && GameManager.Instance.Player != null
                ? GameManager.Instance.Player.PlayerHand
                : null;

            if (hand != null && hand.InHand == (IInteractable)this)
            {
                hand.SetCameraFacingRotationOffset(_openRotationOffset);
                hand.UpdateHoldLockDistances(_minInspectDistance, _maxInspectDistance);
            }
        }

        public void Interact() => ToggleOpen();

        public override void BeginInteract(Vector3 screenPosition, float radius)
        {
            base.BeginInteract(screenPosition, radius);
            _canButtonInteract = true;
        }

        public override void EndInteraction()
        {
            if (_isOpen)
                Close(dropIfNoFinger: false);

            _canButtonInteract = false;
            base.EndInteraction();
        }

        public void ToggleOpen()
        {
            if (_isOpen)
                Close();
            else
                Open();
        }

        public void Open()
        {
            if (_isOpen)
                return;

            _isOpen = true;
            _targetPosition = 1f;

            PlayerHand hand = GameManager.Instance.Player.PlayerHand;
            if (hand != null && hand.InHand == (IInteractable)this)
            {
                hand.SetHoldLocked(true, _minInspectDistance, _maxInspectDistance, _defaultInspectDistance);
                hand.SetFaceCamera(true, _openRotationOffset);
            }

            UpdatePageUI();
            StartAnimate();
        }

        public void Close() => Close(dropIfNoFinger: true);

        private void Close(bool dropIfNoFinger)
        {
            if (!_isOpen)
                return;

            _isOpen = false;
            _targetPosition = 0f;
            SetPageCanvasActive(false);

            Player player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            PlayerHand hand = player != null ? player.PlayerHand : null;

            if (hand != null && hand.InHand == (IInteractable)this)
            {
                hand.SetHoldLocked(false);
                hand.SetFaceCamera(false);
            }

            StartAnimate();

            if (dropIfNoFinger && player != null && !player.InputHandler.HasActiveFinger)
            {
                if (player.InteractionManager != null && player.InteractionManager.CurrentInteraction == (IInteractable)this)
                    player.InteractionManager.EndInteraction();
                else if (hand != null && hand.InHand == (IInteractable)this)
                    hand.Drop(this);
            }
        }

        public void TurnPage(int direction)
        {
            if (PageCount == 0)
            {
                UpdatePageUI();
                return;
            }

            SetPage(_currentPage + direction * 2);
        }

        public void NextPage() => TurnPage(1);

        public void PreviousPage() => TurnPage(-1);

        public void SetPage(int pageIndex)
        {
            int count = PageCount;
            if (count == 0)
            {
                _currentPage = 0;
            }
            else
            {
                int clamped = Mathf.Clamp(pageIndex, 0, count - 1);
                _currentPage = (clamped / 2) * 2;
            }

            UpdatePageUI();
        }

        private void UpdatePageUI()
        {
            int count = PageCount;
            if (count == 0)
            {
                _currentPage = 0;
            }
            else
            {
                int clamped = Mathf.Clamp(_currentPage, 0, count - 1);
                _currentPage = (clamped / 2) * 2;
            }

            int leftIndex = _currentPage;
            int rightIndex = _currentPage + 1;

            if (_pageTextLeft != null)
                _pageTextLeft.text = leftIndex < count ? (_pages[leftIndex] ?? string.Empty) : string.Empty;

            if (_pageTextRight != null)
                _pageTextRight.text = rightIndex < count ? (_pages[rightIndex] ?? string.Empty) : string.Empty;

            if (_pageNumberText != null)
            {
                if (count == 0)
                {
                    _pageNumberText.text = "Page: 0/0";
                }
                else if (rightIndex < count)
                {
                    _pageNumberText.text = $"Page: {leftIndex + 1}-{rightIndex + 1}/{count}";
                }
                else
                {
                    _pageNumberText.text = $"Page: {leftIndex + 1}/{count}";
                }
            }

            if (_previousPageButton != null)
                _previousPageButton.interactable = count > 0 && _currentPage > 0;

            if (_nextPageButton != null)
                _nextPageButton.interactable = count > 0 && _currentPage + 2 < count;
        }

        private void SetPageCanvasActive(bool active)
        {
            if (_pageCanvas == null)
                return;

            if (active)
            {
                Canvas canvas = _pageCanvas.GetComponentInParent<Canvas>(true);
                if (canvas != null && canvas.renderMode == RenderMode.WorldSpace && canvas.worldCamera == null
                    && GameManager.Instance != null && GameManager.Instance.Player != null)
                {
                    canvas.worldCamera = GameManager.Instance.Player.Camera;
                }
            }

            _pageCanvas.SetActive(active);
        }

        private void StartAnimate()
        {
            if (!isActiveAndEnabled)
            {
                _currentPosition = _targetPosition;
                ApplyPageAngles(Mathf.Lerp(0f, _openAngle, _currentPosition));
                return;
            }

            if (_changeStateCoroutine != null)
                return;

            _changeStateCoroutine = StartCoroutine(Animate());
        }

        private IEnumerator Animate()
        {
            while (!Mathf.Approximately(_currentPosition, _targetPosition))
            {
                _currentPosition = Mathf.MoveTowards(_currentPosition, _targetPosition, _openSpeed * Time.deltaTime);
                ApplyPageAngles(Mathf.Lerp(0f, _openAngle, _currentPosition));
                yield return null;
            }

            _currentPosition = _targetPosition;
            ApplyPageAngles(Mathf.Lerp(0f, _openAngle, _currentPosition));
            _changeStateCoroutine = null;

            if (_isOpen)
            {
                UpdatePageUI();
                SetPageCanvasActive(true);
            }
        }

        private void ApplyPageAngles(float angle)
        {
            if (_pagesLeft != null)
            {
                var leftEuler = _pagesLeft.localEulerAngles;
                leftEuler.z = angle;
                _pagesLeft.localEulerAngles = leftEuler;
            }

            if (_pagesRight != null)
            {
                var rightEuler = _pagesRight.localEulerAngles;
                rightEuler.z = angle;
                _pagesRight.localEulerAngles = rightEuler;
            }
        }
        
        [ContextMenu("Open")]
        private void SetToOpen()
        {
            _isOpen = true;
            _currentPosition = 1f;
            _targetPosition = 1f;
            ApplyPageAngles(_openAngle);
            UpdatePageUI();
            SetPageCanvasActive(true);
            MarkEditorDirty();
        }

        [ContextMenu("Close")]
        private void SetToClose()
        {
            _isOpen = false;
            _currentPosition = 0f;
            _targetPosition = 0f;
            ApplyPageAngles(0f);
            SetPageCanvasActive(false);
            MarkEditorDirty();
        }

        private void MarkEditorDirty()
        {
#if UNITY_EDITOR
            if (_pagesLeft != null) UnityEditor.EditorUtility.SetDirty(_pagesLeft);
            if (_pagesRight != null) UnityEditor.EditorUtility.SetDirty(_pagesRight);
            if (_pageCanvas != null) UnityEditor.EditorUtility.SetDirty(_pageCanvas);
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }
}