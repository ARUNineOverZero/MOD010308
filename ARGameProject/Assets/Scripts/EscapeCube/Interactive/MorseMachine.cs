using System;
using UnityEngine;
using UnityEngine.Events;

namespace EscapeCube.Interactive
{
    [Serializable]
    public class MorseEntry
    {
        [Tooltip("Morse sequence using '.' and '-' (e.g. '....' for H).")]
        public string code;
        public IndicatorLight light;
    }

    public class MorseMachine : MonoBehaviour
    {
        [Header("Buttons (Optional Direct Links - or wire PressableButton.OnPressed to EnterDot / EnterDash)")]
        [SerializeField] private PressableButton _dotButton;
        [SerializeField] private PressableButton _dashButton;

        [Header("Entries (HELLO default)")]
        [SerializeField] private MorseEntry[] _entries =
        {
            new MorseEntry { code = "...." },
            new MorseEntry { code = "." },
            new MorseEntry { code = ".-.." },
            new MorseEntry { code = ".-.." },
            new MorseEntry { code = "---" }
        };

        [Header("Events")]
        public UnityEvent OnCorrectSymbol;
        public UnityEvent OnEntryCompleted;
        public UnityEvent OnIncorrectInput;
        public UnityEvent OnSolved;

        private int _currentEntryIndex;
        private int _currentSymbolIndex;
        private bool _isSolved;
        private bool _subscribedDot;
        private bool _subscribedDash;

        public int CurrentEntryIndex => _currentEntryIndex;
        public int CurrentSymbolIndex => _currentSymbolIndex;
        public bool IsSolved => _isSolved;
        public MorseEntry[] Entries => _entries;

        private void Start()
        {
            RefreshLights();
        }

        private void OnEnable()
        {
            if (_dotButton != null && !IsAlreadyWiredInInspector(_dotButton))
            {
                _dotButton.Pressed += EnterDot;
                _subscribedDot = true;
            }

            if (_dashButton != null && !IsAlreadyWiredInInspector(_dashButton))
            {
                _dashButton.Pressed += EnterDash;
                _subscribedDash = true;
            }
        }

        private bool IsAlreadyWiredInInspector(PressableButton button)
        {
            if (button == null || button.OnPressed == null)
                return false;

            int count = button.OnPressed.GetPersistentEventCount();
            for (int i = 0; i < count; i++)
            {
                if (button.OnPressed.GetPersistentTarget(i) == this)
                    return true;
            }

            return false;
        }

        private void OnDisable()
        {
            if (_subscribedDot && _dotButton != null)
                _dotButton.Pressed -= EnterDot;

            if (_subscribedDash && _dashButton != null)
                _dashButton.Pressed -= EnterDash;

            _subscribedDot = false;
            _subscribedDash = false;
        }

        public void EnterDot() => SubmitSymbol('.');

        public void EnterDash() => SubmitSymbol('-');

        public void PressDot() => EnterDot();

        public void PressDash() => EnterDash();

        public void SubmitSymbol(string symbol)
        {
            if (string.IsNullOrEmpty(symbol))
                return;

            foreach (char c in symbol)
            {
                if (c == '.' || c == '-')
                {
                    SubmitSymbol(c);
                    return;
                }
            }
        }

        public void SubmitSymbol(char symbol)
        {
            if (_isSolved)
                return;

            if (symbol != '.' && symbol != '-')
                return;

            if (_entries == null || _entries.Length == 0)
                return;

            AdvancePastEmptyEntries();
            if (_currentEntryIndex >= _entries.Length)
            {
                CompleteMachine();
                return;
            }

            string targetCode = SanitizeCode(_entries[_currentEntryIndex]?.code);
            if (_currentSymbolIndex < targetCode.Length && targetCode[_currentSymbolIndex] == symbol)
            {
                _currentSymbolIndex++;
                OnCorrectSymbol?.Invoke();

                if (_currentSymbolIndex >= targetCode.Length)
                {
                    _entries[_currentEntryIndex]?.light?.SetGreen();
                    _currentEntryIndex++;
                    _currentSymbolIndex = 0;
                    AdvancePastEmptyEntries();
                    OnEntryCompleted?.Invoke();

                    if (_currentEntryIndex >= _entries.Length)
                    {
                        CompleteMachine();
                        return;
                    }
                }
                else
                {
                    _entries[_currentEntryIndex]?.light?.SetAmber();
                }

                RefreshLights();
            }
            else
            {
                ResetSequence();
                OnIncorrectInput?.Invoke();
            }
        }

        [ContextMenu("Reset Sequence")]
        public void ResetSequence()
        {
            _isSolved = false;
            _currentEntryIndex = 0;
            _currentSymbolIndex = 0;
            RefreshLights();
        }

        [ContextMenu("Solve Machine")]
        public void Solve()
        {
            if (_isSolved)
                return;

            _currentEntryIndex = _entries != null ? _entries.Length : 0;
            _currentSymbolIndex = 0;
            CompleteMachine();
        }

        private void CompleteMachine()
        {
            _isSolved = true;
            RefreshLights();
            OnSolved?.Invoke();
        }

        private void AdvancePastEmptyEntries()
        {
            while (_entries != null
                   && _currentEntryIndex < _entries.Length
                   && SanitizeCode(_entries[_currentEntryIndex]?.code).Length == 0)
            {
                _entries[_currentEntryIndex]?.light?.SetGreen();
                _currentEntryIndex++;
                _currentSymbolIndex = 0;
            }
        }

        private void RefreshLights()
        {
            if (_entries == null)
                return;

            for (int i = 0; i < _entries.Length; i++)
            {
                IndicatorLight light = _entries[i]?.light;
                if (light == null)
                    continue;

                if (_isSolved || i < _currentEntryIndex)
                    light.SetGreen();
                else if (i == _currentEntryIndex && _currentSymbolIndex > 0)
                    light.SetAmber();
                else
                    light.SetRed();
            }
        }

        private static string SanitizeCode(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return string.Empty;

            var chars = new char[raw.Length];
            int count = 0;
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c == '.' || c == '-')
                    chars[count++] = c;
            }

            return new string(chars, 0, count);
        }
    }
}
