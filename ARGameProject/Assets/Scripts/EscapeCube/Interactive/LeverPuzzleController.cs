using System;
using UnityEngine;
using UnityEngine.Events;

namespace EscapeWall.Interactive
{
    [Flags]
    public enum LeverLightMask
    {
        None = 0,
        PlayerALeft = 1 << 0,
        PlayerARight = 1 << 1,
        PlayerBLeft = 1 << 2,
        PlayerBRight = 1 << 3
    }

    [Serializable]
    public class LeverBinding
    {
        public string label;
        public PullLever lever;
        public LeverLightMask togglesLights;

        [NonSerialized] public Action handler;
        [NonSerialized] public bool subscribed;
    }

    public class LeverPuzzleController : MonoBehaviour
    {
        [Header("Player A Indicator Lights")]
        [SerializeField] private IndicatorLight _playerALeftLight;
        [SerializeField] private IndicatorLight _playerARightLight;

        [Header("Player B Indicator Lights")]
        [SerializeField] private IndicatorLight _playerBLeftLight;
        [SerializeField] private IndicatorLight _playerBRightLight;

        [Header("Levers & Light Mappings")]
        [SerializeField] private LeverBinding[] _levers =
        {
            new LeverBinding
            {
                label = "Player A - Left Lever",
                togglesLights = LeverLightMask.PlayerALeft
            },
            new LeverBinding
            {
                label = "Player A - Right Lever",
                togglesLights = LeverLightMask.PlayerALeft | LeverLightMask.PlayerARight | LeverLightMask.PlayerBRight
            },
            new LeverBinding
            {
                label = "Player B - Right Lever (Mirror of A Left)",
                togglesLights = LeverLightMask.PlayerBRight
            },
            new LeverBinding
            {
                label = "Player B - Left Lever (Mirror of A Right)",
                togglesLights = LeverLightMask.PlayerBRight | LeverLightMask.PlayerBLeft | LeverLightMask.PlayerALeft
            }
        };

        [Header("Options")]
        [SerializeField] private bool _lockWhenSolved = true;

        [Header("Events")]
        public UnityEvent OnLightsChanged;
        public UnityEvent OnSolved;
        public UnityEvent OnUnsolved;

        private bool _playerALeftOn;
        private bool _playerARightOn;
        private bool _playerBLeftOn;
        private bool _playerBRightOn;
        private bool _isSolved;

        public bool IsSolved => _isSolved;
        public bool PlayerALeftOn => _playerALeftOn;
        public bool PlayerARightOn => _playerARightOn;
        public bool PlayerBLeftOn => _playerBLeftOn;
        public bool PlayerBRightOn => _playerBRightOn;

        private void Start()
        {
            RefreshAllLights();
        }

        private void OnEnable()
        {
            if (_levers == null)
                return;

            for (int i = 0; i < _levers.Length; i++)
            {
                LeverBinding binding = _levers[i];
                if (binding == null || binding.lever == null || IsAlreadyWiredInInspector(binding.lever))
                    continue;

                int capturedIndex = i;
                binding.handler = () => TriggerLever(capturedIndex);
                binding.lever.Triggered += binding.handler;
                binding.subscribed = true;
            }
        }

        private void OnDisable()
        {
            if (_levers == null)
                return;

            foreach (LeverBinding binding in _levers)
            {
                if (binding != null && binding.subscribed && binding.lever != null && binding.handler != null)
                    binding.lever.Triggered -= binding.handler;

                if (binding != null)
                {
                    binding.subscribed = false;
                    binding.handler = null;
                }
            }
        }

        public void TriggerLever(int index)
        {
            if (_lockWhenSolved && _isSolved)
                return;

            if (_levers == null || index < 0 || index >= _levers.Length || _levers[index] == null)
                return;

            ToggleMask(_levers[index].togglesLights);
        }

        public void PullPlayerALeft() => TriggerLever(0);
        public void PullPlayerARight() => TriggerLever(1);
        public void PullPlayerBRight() => TriggerLever(2);
        public void PullPlayerBLeft() => TriggerLever(3);

        public void ToggleMask(LeverLightMask mask)
        {
            if (_lockWhenSolved && _isSolved)
                return;

            if (mask == LeverLightMask.None)
                return;

            if ((mask & LeverLightMask.PlayerALeft) != 0)
                _playerALeftOn = !_playerALeftOn;

            if ((mask & LeverLightMask.PlayerARight) != 0)
                _playerARightOn = !_playerARightOn;

            if ((mask & LeverLightMask.PlayerBLeft) != 0)
                _playerBLeftOn = !_playerBLeftOn;

            if ((mask & LeverLightMask.PlayerBRight) != 0)
                _playerBRightOn = !_playerBRightOn;

            RefreshAllLights();
            OnLightsChanged?.Invoke();

            bool allGreen = _playerALeftOn && _playerARightOn && _playerBLeftOn && _playerBRightOn;
            if (allGreen && !_isSolved)
            {
                _isSolved = true;
                OnSolved?.Invoke();
            }
            else if (!allGreen && _isSolved && !_lockWhenSolved)
            {
                _isSolved = false;
                OnUnsolved?.Invoke();
            }
        }

        [ContextMenu("Reset Puzzle")]
        public void ResetPuzzle()
        {
            _isSolved = false;
            _playerALeftOn = false;
            _playerARightOn = false;
            _playerBLeftOn = false;
            _playerBRightOn = false;
            RefreshAllLights();
            OnLightsChanged?.Invoke();
        }

        [ContextMenu("Solve Puzzle")]
        public void SolvePuzzle()
        {
            _playerALeftOn = true;
            _playerARightOn = true;
            _playerBLeftOn = true;
            _playerBRightOn = true;
            RefreshAllLights();
            OnLightsChanged?.Invoke();

            if (!_isSolved)
            {
                _isSolved = true;
                OnSolved?.Invoke();
            }
        }

        private void RefreshAllLights()
        {
            SetLight(_playerALeftLight, _playerALeftOn);
            SetLight(_playerARightLight, _playerARightOn);
            SetLight(_playerBLeftLight, _playerBLeftOn);
            SetLight(_playerBRightLight, _playerBRightOn);
        }

        private static void SetLight(IndicatorLight light, bool isGreen)
        {
            if (light == null)
                return;

            if (isGreen)
                light.SetGreen();
            else
                light.SetRed();
        }

        private bool IsAlreadyWiredInInspector(PullLever lever)
        {
            if (lever == null || lever.OnTriggered == null)
                return false;

            int count = lever.OnTriggered.GetPersistentEventCount();
            for (int i = 0; i < count; i++)
            {
                if (lever.OnTriggered.GetPersistentTarget(i) == this)
                    return true;
            }

            return false;
        }
    }
}
