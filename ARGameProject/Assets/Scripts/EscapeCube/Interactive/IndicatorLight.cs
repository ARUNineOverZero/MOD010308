using UnityEngine;

namespace EscapeCube.Interactive
{
    public enum IndicatorLightState
    {
        Red,
        Amber,
        Green
    }

    public class IndicatorLight : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Renderer _renderer;
        [SerializeField] private Light _pointLight;

        [Header("Initial State")]
        [SerializeField] private IndicatorLightState _initialState = IndicatorLightState.Red;

        [Header("Colors & Emission")]
        [SerializeField] private Color _redColor = Color.red;
        [SerializeField] private float _redEmissionIntensity = 0.25f;

        [SerializeField] private Color _amberColor = new Color(1f, 0.55f, 0f);
        [SerializeField] private float _amberEmissionIntensity = 2f;

        [SerializeField] private Color _greenColor = Color.green;
        [SerializeField] private float _greenEmissionIntensity = 2f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private MaterialPropertyBlock _propertyBlock;
        private IndicatorLightState _currentState;
        private bool _initialized;
        private bool _hasExplicitState;

        public IndicatorLightState CurrentState => _currentState;

        private void Awake()
        {
            Initialize();
            SetState(_hasExplicitState ? _currentState : _initialState);
        }

        private void OnEnable()
        {
            if (_initialized)
                ApplyCurrentState();
        }

        private void Initialize()
        {
            if (_initialized)
                return;

            _initialized = true;

            if (_renderer == null)
                _renderer = GetComponentInChildren<Renderer>();

            if (_pointLight == null)
                _pointLight = GetComponentInChildren<Light>();

            _propertyBlock = new MaterialPropertyBlock();

            if (_renderer != null && _renderer.sharedMaterial != null)
                _renderer.material.EnableKeyword("_EMISSION");
        }

        [ContextMenu("Set Red")]
        public void SetRed() => SetState(IndicatorLightState.Red);

        [ContextMenu("Set Amber")]
        public void SetAmber() => SetState(IndicatorLightState.Amber);

        [ContextMenu("Set Green")]
        public void SetGreen() => SetState(IndicatorLightState.Green);

        public void SetState(IndicatorLightState state)
        {
            _hasExplicitState = true;
            _currentState = state;

            if (!_initialized && gameObject.activeInHierarchy)
                Initialize();

            if (_initialized)
                ApplyCurrentState();
        }

        private void ApplyCurrentState()
        {
            switch (_currentState)
            {
                case IndicatorLightState.Amber:
                    ApplyColor(_amberColor, _amberEmissionIntensity);
                    break;

                case IndicatorLightState.Green:
                    ApplyColor(_greenColor, _greenEmissionIntensity);
                    break;

                default:
                    ApplyColor(_redColor, _redEmissionIntensity);
                    break;
            }
        }

        private void ApplyColor(Color color, float emissionIntensity)
        {
            if (_renderer != null)
            {
                if (_propertyBlock == null)
                    _propertyBlock = new MaterialPropertyBlock();

                _renderer.GetPropertyBlock(_propertyBlock);

                Material mat = _renderer.sharedMaterial;
                if (mat != null && mat.HasProperty(BaseColorId))
                    _propertyBlock.SetColor(BaseColorId, color);
                else if (mat != null && mat.HasProperty(ColorId))
                    _propertyBlock.SetColor(ColorId, color);

                if (mat != null && mat.HasProperty(EmissionColorId))
                    _propertyBlock.SetColor(EmissionColorId, color * emissionIntensity);

                _renderer.SetPropertyBlock(_propertyBlock);
            }

            if (_pointLight != null)
            {
                _pointLight.color = color;
                _pointLight.enabled = emissionIntensity > 0.01f;
            }
        }
    }
}
