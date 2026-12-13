using System;
using UnityEngine;
using UnityEngine.Events;

namespace EscapeWall.Interactive
{
    public class MorseMachine : MonoBehaviour
    {
        [Serializable]
        public class IndicatorLight
        {
            public Renderer renderer;
            public Light pointLight;

            [NonSerialized] public MaterialPropertyBlock propertyBlock;
        }

        [Header("Buttons")]
        [SerializeField] private PressableButton _dotButton;
        [SerializeField] private PressableButton _dashButton;

        [Header("Combinations ('.' and '-')")]
        [Tooltip("5 Morse combinations for HELLO by default.")]
        [SerializeField] private string[] _combinations =
        {
            "....",
            ".",
            ".-..",
            ".-..",
            "---"
        };

        [Header("Indicator Lights (5)")]
        [SerializeField] private IndicatorLight[] _lights = new IndicatorLight[5];

        [Header("Light Colors & Emission")]
        [SerializeField] private Color _idleColor = Color.red;
        [SerializeField] private float _idleEmissionIntensity = 0.25f;

        [SerializeField] private Color _inProgressColor = new Color(1f, 0.45f, 0f);
        [SerializeField] private float _inProgressEmissionIntensity = 2f;

        [SerializeField] private Color _completedColor = Color.green;
        [SerializeField] private float _completedEmissionIntensity = 2f;

        [Header("Events")]
        public UnityEvent OnCorrectSymbol;
        public UnityEvent OnCombinationCompleted;
        public UnityEvent OnIncorrectInput;
        public UnityEvent OnSolved;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private int _currentCombinationIndex;
        private int _currentSymbolIndex;
        private bool _isSolved;

        public int CurrentCombinationIndex => _currentCombinationIndex;
        public int CurrentSymbolIndex => _currentSymbolIndex;
        public bool IsSolved => _isSolved;

        private void Awake()
        {
            InitializeLights();
            RefreshLights();
        }

        private void OnEnable()
        {
            if (_dotButton != null)
                _dotButton.Pressed += PressDot;

            if (_dashButton != null)
                _dashButton.Pressed += PressDash;
        }

        private void OnDisable()
        {
            if (_dotButton != null)
                _dotButton.Pressed -= PressDot;

            if (_dashButton != null)
                _dashButton.Pressed -= PressDash;
        }

        public void PressDot() => SubmitSymbol('.');

        public void PressDash() => SubmitSymbol('-');

        public void SubmitSymbol(char symbol)
        {
            if (_isSolved)
                return;

            if (symbol != '.' && symbol != '-')
                return;

            if (_combinations == null || _combinations.Length == 0)
                return;

            AdvancePastEmptyCombinations();
            if (_currentCombinationIndex >= _combinations.Length)
            {
                CompleteMachine();
                return;
            }

            string targetCombo = SanitizeCombination(_combinations[_currentCombinationIndex]);
            if (_currentSymbolIndex < targetCombo.Length && targetCombo[_currentSymbolIndex] == symbol)
            {
                _currentSymbolIndex++;
                OnCorrectSymbol?.Invoke();

                if (_currentSymbolIndex >= targetCombo.Length)
                {
                    _currentCombinationIndex++;
                    _currentSymbolIndex = 0;
                    AdvancePastEmptyCombinations();
                    OnCombinationCompleted?.Invoke();

                    if (_currentCombinationIndex >= _combinations.Length)
                    {
                        CompleteMachine();
                        return;
                    }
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
            _currentCombinationIndex = 0;
            _currentSymbolIndex = 0;
            RefreshLights();
        }

        [ContextMenu("Solve Machine")]
        public void Solve()
        {
            if (_isSolved)
                return;

            _currentCombinationIndex = _combinations != null ? _combinations.Length : 0;
            _currentSymbolIndex = 0;
            CompleteMachine();
        }

        private void CompleteMachine()
        {
            _isSolved = true;
            RefreshLights();
            OnSolved?.Invoke();
        }

        private void AdvancePastEmptyCombinations()
        {
            while (_combinations != null
                   && _currentCombinationIndex < _combinations.Length
                   && SanitizeCombination(_combinations[_currentCombinationIndex]).Length == 0)
            {
                _currentCombinationIndex++;
                _currentSymbolIndex = 0;
            }
        }

        private static string SanitizeCombination(string raw)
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

        private void InitializeLights()
        {
            if (_lights == null)
                return;

            foreach (IndicatorLight light in _lights)
            {
                if (light == null)
                    continue;

                light.propertyBlock = new MaterialPropertyBlock();

                if (light.renderer != null && light.renderer.sharedMaterial != null)
                    light.renderer.material.EnableKeyword("_EMISSION");
            }
        }

        private void RefreshLights()
        {
            if (_lights == null)
                return;

            for (int i = 0; i < _lights.Length; i++)
            {
                IndicatorLight light = _lights[i];
                if (light == null)
                    continue;

                if (_isSolved || i < _currentCombinationIndex)
                {
                    ApplyLightState(light, _completedColor, _completedEmissionIntensity);
                }
                else if (i == _currentCombinationIndex && _currentSymbolIndex > 0)
                {
                    ApplyLightState(light, _inProgressColor, _inProgressEmissionIntensity);
                }
                else
                {
                    ApplyLightState(light, _idleColor, _idleEmissionIntensity);
                }
            }
        }

        private void ApplyLightState(IndicatorLight light, Color color, float emissionIntensity)
        {
            if (light.renderer != null)
            {
                if (light.propertyBlock == null)
                    light.propertyBlock = new MaterialPropertyBlock();

                light.renderer.GetPropertyBlock(light.propertyBlock);

                Material mat = light.renderer.sharedMaterial;
                if (mat != null && mat.HasProperty(BaseColorId))
                    light.propertyBlock.SetColor(BaseColorId, color);
                else if (mat != null && mat.HasProperty(ColorId))
                    light.propertyBlock.SetColor(ColorId, color);

                if (mat != null && mat.HasProperty(EmissionColorId))
                    light.propertyBlock.SetColor(EmissionColorId, color * emissionIntensity);

                light.renderer.SetPropertyBlock(light.propertyBlock);
            }

            if (light.pointLight != null)
            {
                light.pointLight.color = color;
                light.pointLight.enabled = emissionIntensity > 0.01f;
            }
        }
    }
}
