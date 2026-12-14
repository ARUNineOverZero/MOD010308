using System;
using UnityEngine;

namespace EscapeCube.Audio
{
    public enum SoundType
    {
        Beep,
        Click,
        Swoosh,
        DoorSlide,
        HatchCreak,
        UnlockChime,
        ErrorBuzz,
        PageFlip,
        Hum,
        Pop
    }

    public enum Waveform
    {
        Sine,
        Triangle,
        Square,
        Sawtooth,
        Noise
    }

    [Serializable]
    public class SoundSettings
    {
        public string name = "Sound";
        public SoundType soundType = SoundType.Beep;

        [Header("Length & Volume")]
        [Range(0.02f, 5f)] public float duration = 0.2f;
        [Range(0f, 1f)] public float volume = 0.5f;
        [Range(0f, 0.5f)] public float attack = 0.05f;
        [Range(0.05f, 1f)] public float decay = 0.35f;

        [Header("Tone & Shaping")]
        public Waveform waveform = Waveform.Sine;
        [Range(40f, 4000f)] public float startFrequency = 800f;
        [Range(40f, 4000f)] public float endFrequency = 800f;
        [Range(0f, 1f)] public float noiseMix = 0f;
        [Range(0.02f, 1f)] public float filterCutoff = 0.5f;
        [Range(0f, 0.25f)] public float pitchVariation = 0.03f;

        [NonSerialized] public AudioClip cachedClip;

        public void ApplyDefaultsForType(SoundType type)
        {
            soundType = type;
            name = type.ToString();

            switch (type)
            {
                case SoundType.Beep:
                    duration = 0.15f;
                    volume = 0.45f;
                    attack = 0.05f;
                    decay = 0.25f;
                    waveform = Waveform.Sine;
                    startFrequency = 880f;
                    endFrequency = 880f;
                    noiseMix = 0f;
                    filterCutoff = 0.85f;
                    pitchVariation = 0.01f;
                    break;

                case SoundType.Click:
                    duration = 0.06f;
                    volume = 0.6f;
                    attack = 0.02f;
                    decay = 0.85f;
                    waveform = Waveform.Triangle;
                    startFrequency = 1600f;
                    endFrequency = 420f;
                    noiseMix = 0.45f;
                    filterCutoff = 0.7f;
                    pitchVariation = 0.06f;
                    break;

                case SoundType.Swoosh:
                    duration = 0.4f;
                    volume = 0.5f;
                    attack = 0.35f;
                    decay = 0.5f;
                    waveform = Waveform.Noise;
                    startFrequency = 300f;
                    endFrequency = 1200f;
                    noiseMix = 1f;
                    filterCutoff = 0.35f;
                    pitchVariation = 0.05f;
                    break;

                case SoundType.DoorSlide:
                    duration = 0.9f;
                    volume = 0.55f;
                    attack = 0.15f;
                    decay = 0.25f;
                    waveform = Waveform.Triangle;
                    startFrequency = 95f;
                    endFrequency = 75f;
                    noiseMix = 0.65f;
                    filterCutoff = 0.14f;
                    pitchVariation = 0.03f;
                    break;

                case SoundType.HatchCreak:
                    duration = 0.55f;
                    volume = 0.5f;
                    attack = 0.1f;
                    decay = 0.35f;
                    waveform = Waveform.Sawtooth;
                    startFrequency = 240f;
                    endFrequency = 360f;
                    noiseMix = 0.2f;
                    filterCutoff = 0.25f;
                    pitchVariation = 0.05f;
                    break;

                case SoundType.UnlockChime:
                    duration = 0.65f;
                    volume = 0.55f;
                    attack = 0.03f;
                    decay = 0.5f;
                    waveform = Waveform.Sine;
                    startFrequency = 523.25f; // C5
                    endFrequency = 783.99f;   // G5
                    noiseMix = 0f;
                    filterCutoff = 0.9f;
                    pitchVariation = 0f;
                    break;

                case SoundType.ErrorBuzz:
                    duration = 0.38f;
                    volume = 0.5f;
                    attack = 0.04f;
                    decay = 0.3f;
                    waveform = Waveform.Sawtooth;
                    startFrequency = 185f;
                    endFrequency = 135f;
                    noiseMix = 0.1f;
                    filterCutoff = 0.35f;
                    pitchVariation = 0.02f;
                    break;

                case SoundType.PageFlip:
                    duration = 0.22f;
                    volume = 0.45f;
                    attack = 0.12f;
                    decay = 0.6f;
                    waveform = Waveform.Noise;
                    startFrequency = 900f;
                    endFrequency = 2200f;
                    noiseMix = 1f;
                    filterCutoff = 0.55f;
                    pitchVariation = 0.08f;
                    break;

                case SoundType.Hum:
                    duration = 1.0f;
                    volume = 0.35f;
                    attack = 0.15f;
                    decay = 0.15f;
                    waveform = Waveform.Sine;
                    startFrequency = 110f;
                    endFrequency = 110f;
                    noiseMix = 0.08f;
                    filterCutoff = 0.2f;
                    pitchVariation = 0f;
                    break;

                case SoundType.Pop:
                    duration = 0.12f;
                    volume = 0.55f;
                    attack = 0.04f;
                    decay = 0.75f;
                    waveform = Waveform.Sine;
                    startFrequency = 180f;
                    endFrequency = 760f;
                    noiseMix = 0.05f;
                    filterCutoff = 0.8f;
                    pitchVariation = 0.06f;
                    break;
            }
        }
    }

    [RequireComponent(typeof(AudioSource))]
    public class ProceduralSoundGenerator : MonoBehaviour
    {
        private const int SampleRate = 44100;

        [Header("Primary Sound")]
        [SerializeField] private SoundSettings _sound = new SoundSettings();

        [Header("Additional Sounds (Optional - PlayIndex / PlayByName)")]
        [SerializeField] private SoundSettings[] _additionalSounds;

        [Header("Spatial")]
        [SerializeField, Range(0f, 1f)] private float _spatialBlend = 1f;
        [SerializeField] private float _minDistance = 1f;
        [SerializeField] private float _maxDistance = 20f;
        [SerializeField] private AudioRolloffMode _rolloffMode = AudioRolloffMode.Linear;
        [SerializeField] private AudioSource _audioSource;

        private bool _clipsDirty = true;

        private void Awake()
        {
            if (_audioSource == null)
                _audioSource = GetComponent<AudioSource>();

            SetupAudioSource();
            RebuildAllClips();
        }

        private void OnDestroy()
        {
            DisposeClips();
        }

        private void OnValidate()
        {
            _clipsDirty = true;

            if (Application.isPlaying && _audioSource != null)
            {
                SetupAudioSource();
                RebuildAllClips();
            }
        }

        private void SetupAudioSource()
        {
            if (_audioSource == null) return;

            _audioSource.playOnAwake = false;
            _audioSource.loop = false;
            _audioSource.spatialBlend = _spatialBlend;
            _audioSource.minDistance = _minDistance;
            _audioSource.maxDistance = _maxDistance;
            _audioSource.rolloffMode = _rolloffMode;
            _audioSource.volume = 1f;
        }

        public void Play() => PlaySettings(_sound);

        public void PlayIndex(int index)
        {
            if (_additionalSounds == null || index < 0 || index >= _additionalSounds.Length)
                return;

            PlaySettings(_additionalSounds[index]);
        }

        public void PlayByName(string soundName)
        {
            if (string.IsNullOrEmpty(soundName))
                return;

            if (_sound != null && string.Equals(_sound.name, soundName, StringComparison.OrdinalIgnoreCase))
            {
                PlaySettings(_sound);
                return;
            }

            if (_additionalSounds == null)
                return;

            foreach (SoundSettings entry in _additionalSounds)
            {
                if (entry != null && string.Equals(entry.name, soundName, StringComparison.OrdinalIgnoreCase))
                {
                    PlaySettings(entry);
                    return;
                }
            }
        }

        public void PlayLooping()
        {
            if (_audioSource == null || _sound == null) return;

            EnsureClipsBuilt();
            if (_sound.cachedClip == null) return;

            _audioSource.loop = true;
            _audioSource.clip = _sound.cachedClip;
            _audioSource.volume = _sound.volume;
            _audioSource.pitch = 1f;

            if (!_audioSource.isPlaying)
                _audioSource.Play();
        }

        public void Stop()
        {
            if (_audioSource == null) return;

            _audioSource.loop = false;
            _audioSource.Stop();
            _audioSource.volume = 1f;
        }

        public void PlayPreset(SoundType type, float durationOverride = -1f)
        {
            var temp = new SoundSettings();
            temp.ApplyDefaultsForType(type);
            if (durationOverride > 0f)
                temp.duration = Mathf.Clamp(durationOverride, 0.02f, 5f);

            AudioClip clip = GenerateClip(temp);
            if (clip == null || _audioSource == null) return;

            ApplyPitchVariation(temp.pitchVariation);
            _audioSource.PlayOneShot(clip, temp.volume);
            Destroy(clip, temp.duration + 0.5f);
        }

        public void PlayBeep() => PlayPreset(SoundType.Beep);
        public void PlayClick() => PlayPreset(SoundType.Click);
        public void PlaySwoosh() => PlayPreset(SoundType.Swoosh);
        public void PlayDoorSlide() => PlayPreset(SoundType.DoorSlide);
        public void PlayHatchCreak() => PlayPreset(SoundType.HatchCreak);
        public void PlayUnlockChime() => PlayPreset(SoundType.UnlockChime);
        public void PlayErrorBuzz() => PlayPreset(SoundType.ErrorBuzz);
        public void PlayPageFlip() => PlayPreset(SoundType.PageFlip);
        public void PlayPop() => PlayPreset(SoundType.Pop);

        [ContextMenu("Apply Preset Defaults To Primary Sound")]
        private void ApplyPresetDefaultsToPrimary()
        {
            if (_sound == null) _sound = new SoundSettings();
            _sound.ApplyDefaultsForType(_sound.soundType);
            _clipsDirty = true;

            if (Application.isPlaying)
                RebuildAllClips();
        }

        [ContextMenu("Apply Preset Defaults To All Additional Sounds")]
        private void ApplyPresetDefaultsToAdditional()
        {
            if (_additionalSounds == null) return;
            foreach (SoundSettings entry in _additionalSounds)
                entry?.ApplyDefaultsForType(entry.soundType);

            _clipsDirty = true;
            if (Application.isPlaying)
                RebuildAllClips();
        }

        [ContextMenu("Preview Primary Sound (Play Mode)")]
        private void PreviewPrimarySound()
        {
            if (!Application.isPlaying) return;
            RebuildAllClips();
            Play();
        }

        private void PlaySettings(SoundSettings settings)
        {
            if (settings == null || _audioSource == null)
                return;

            EnsureClipsBuilt();
            if (settings.cachedClip == null)
                return;

            _audioSource.loop = false;
            _audioSource.volume = 1f;
            ApplyPitchVariation(settings.pitchVariation);
            _audioSource.PlayOneShot(settings.cachedClip, settings.volume);
        }

        private void ApplyPitchVariation(float variation)
        {
            if (_audioSource == null) return;
            _audioSource.pitch = variation > 0f
                ? 1f + UnityEngine.Random.Range(-variation, variation)
                : 1f;
        }

        private void EnsureClipsBuilt()
        {
            if (_clipsDirty)
                RebuildAllClips();
        }

        public void RebuildAllClips()
        {
            DisposeClips();

            if (_sound != null)
                _sound.cachedClip = GenerateClip(_sound);

            if (_additionalSounds != null)
            {
                foreach (SoundSettings entry in _additionalSounds)
                {
                    if (entry != null)
                        entry.cachedClip = GenerateClip(entry);
                }
            }

            _clipsDirty = false;
        }

        private void DisposeClips()
        {
            if (_sound != null && _sound.cachedClip != null)
            {
                Destroy(_sound.cachedClip);
                _sound.cachedClip = null;
            }

            if (_additionalSounds != null)
            {
                foreach (SoundSettings entry in _additionalSounds)
                {
                    if (entry != null && entry.cachedClip != null)
                    {
                        Destroy(entry.cachedClip);
                        entry.cachedClip = null;
                    }
                }
            }
        }

        private static AudioClip GenerateClip(SoundSettings s)
        {
            float duration = Mathf.Clamp(s.duration, 0.02f, 5f);
            int sampleCount = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[sampleCount];

            var rng = new System.Random(1337 + (int)s.soundType * 97);
            double phase = 0.0;
            double phase2 = 0.0;
            float lpState = 0f;
            float prevSample = 0f;

            float attackSamples = Mathf.Max(16f, sampleCount * Mathf.Clamp(s.attack, 0.005f, 0.5f));
            float decaySamples = Mathf.Max(16f, sampleCount * Mathf.Clamp(s.decay, 0.05f, 1f));

            for (int i = 0; i < sampleCount; i++)
            {
                float normT = (float)i / (sampleCount - 1);
                float t = (float)i / SampleRate;
                float freq = Mathf.Lerp(s.startFrequency, s.endFrequency, normT);
                float whiteNoise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float sample;

                switch (s.soundType)
                {
                    case SoundType.Click:
                    {
                        float clickFreq = Mathf.Lerp(s.startFrequency, s.endFrequency, Mathf.Sqrt(normT));
                        phase += 2.0 * Math.PI * clickFreq / SampleRate;
                        float osc = SampleWaveform(s.waveform, phase, whiteNoise);
                        float env = Mathf.Exp(-normT * 24f);
                        sample = Mathf.Lerp(osc, whiteNoise, s.noiseMix) * env;
                        lpState += Mathf.Clamp01(s.filterCutoff) * (sample - lpState);
                        sample = lpState;
                        break;
                    }

                    case SoundType.Swoosh:
                    {
                        float swell = Mathf.Sin(normT * Mathf.PI);
                        float dynamicCutoff = Mathf.Clamp(s.filterCutoff * (0.15f + swell * 1.4f), 0.01f, 0.98f);
                        lpState += dynamicCutoff * (whiteNoise - lpState);
                        float airy = lpState;
                        phase += 2.0 * Math.PI * freq / SampleRate;
                        float tonal = SampleWaveform(Waveform.Sine, phase, whiteNoise);
                        sample = Mathf.Lerp(tonal, airy, Mathf.Max(0.5f, s.noiseMix)) * swell;
                        break;
                    }

                    case SoundType.DoorSlide:
                    {
                        phase += 2.0 * Math.PI * freq / SampleRate;
                        float rumbleOsc = SampleWaveform(s.waveform, phase, whiteNoise);
                        float cutoff = Mathf.Clamp(s.filterCutoff, 0.01f, 0.9f);
                        lpState += cutoff * (whiteNoise - lpState);
                        float grit = lpState * (0.75f + 0.25f * Mathf.Sin(t * 28f));
                        sample = Mathf.Lerp(rumbleOsc * 0.6f, grit, s.noiseMix);
                        break;
                    }

                    case SoundType.HatchCreak:
                    {
                        float wobble = 1f + 0.12f * Mathf.Sin(t * 26f) + 0.05f * Mathf.Sin(t * 61f);
                        float creakFreq = freq * wobble;
                        phase += 2.0 * Math.PI * creakFreq / SampleRate;
                        phase2 += 2.0 * Math.PI * (creakFreq * 2.03f) / SampleRate;
                        float tone = SampleWaveform(s.waveform, phase, whiteNoise) * 0.7f
                                   + SampleWaveform(Waveform.Sine, phase2, whiteNoise) * 0.3f;
                        float mixed = Mathf.Lerp(tone, whiteNoise * 0.5f, s.noiseMix);
                        lpState += Mathf.Clamp(s.filterCutoff, 0.02f, 0.95f) * (mixed - lpState);
                        sample = lpState;
                        break;
                    }

                    case SoundType.UnlockChime:
                    {
                        int step = normT < 0.33f ? 0 : (normT < 0.66f ? 1 : 2);
                        float stepLocalT = (normT - step * 0.33f) / 0.34f;
                        float noteFreq = step == 0
                            ? s.startFrequency
                            : step == 1
                                ? Mathf.Lerp(s.startFrequency, s.endFrequency, 0.5f)
                                : s.endFrequency;

                        phase += 2.0 * Math.PI * noteFreq / SampleRate;
                        phase2 += 2.0 * Math.PI * (noteFreq * 2f) / SampleRate;
                        float noteEnv = Mathf.Exp(-Mathf.Clamp01(stepLocalT) * 4.5f);
                        float bell = SampleWaveform(s.waveform, phase, whiteNoise) * 0.75f
                                   + SampleWaveform(Waveform.Sine, phase2, whiteNoise) * 0.25f;
                        sample = bell * noteEnv;
                        break;
                    }

                    case SoundType.ErrorBuzz:
                    {
                        phase += 2.0 * Math.PI * freq / SampleRate;
                        phase2 += 2.0 * Math.PI * (freq * 0.93f) / SampleRate;
                        float pulseGate = (normT > 0.42f && normT < 0.52f) ? 0.15f : 1f;
                        float buzz = (SampleWaveform(s.waveform, phase, whiteNoise)
                                    + SampleWaveform(Waveform.Square, phase2, whiteNoise) * 0.5f) * 0.65f;
                        float mixed = Mathf.Lerp(buzz, whiteNoise * 0.4f, s.noiseMix);
                        lpState += Mathf.Clamp(s.filterCutoff, 0.03f, 0.95f) * (mixed - lpState);
                        sample = lpState * pulseGate;
                        break;
                    }

                    case SoundType.PageFlip:
                    {
                        float flutter = 0.6f + 0.4f * Mathf.Sin(normT * Mathf.PI * 6f);
                        lpState += Mathf.Clamp(s.filterCutoff, 0.05f, 0.95f) * (whiteNoise - lpState);
                        // High-pass emphasis for crisp paper rustle
                        float crisp = lpState - prevSample * 0.65f;
                        prevSample = lpState;
                        sample = crisp * flutter * Mathf.Sin(normT * Mathf.PI);
                        break;
                    }

                    case SoundType.Hum:
                    {
                        float lfo = 0.9f + 0.1f * Mathf.Sin(t * 6f);
                        phase += 2.0 * Math.PI * freq / SampleRate;
                        phase2 += 2.0 * Math.PI * (freq * 2f) / SampleRate;
                        float hum = SampleWaveform(s.waveform, phase, whiteNoise) * 0.7f
                                  + SampleWaveform(Waveform.Sine, phase2, whiteNoise) * 0.3f;
                        lpState += Mathf.Clamp(s.filterCutoff, 0.02f, 0.95f) * (Mathf.Lerp(hum, whiteNoise, s.noiseMix) - lpState);
                        sample = lpState * lfo;
                        break;
                    }

                    case SoundType.Pop:
                    {
                        float popFreq = Mathf.Lerp(s.startFrequency, s.endFrequency, normT * normT);
                        phase += 2.0 * Math.PI * popFreq / SampleRate;
                        float popEnv = Mathf.Sin(normT * Mathf.PI) * Mathf.Exp(-normT * 3.5f);
                        sample = Mathf.Lerp(SampleWaveform(s.waveform, phase, whiteNoise), whiteNoise, s.noiseMix) * popEnv;
                        break;
                    }

                    default: // Beep
                    {
                        phase += 2.0 * Math.PI * freq / SampleRate;
                        float osc = SampleWaveform(s.waveform, phase, whiteNoise);
                        float mixed = Mathf.Lerp(osc, whiteNoise, s.noiseMix);
                        lpState += Mathf.Clamp(s.filterCutoff, 0.02f, 1f) * (mixed - lpState);
                        sample = lpState;
                        break;
                    }
                }

                // Smooth attack/decay envelope + anti-click fade at boundaries
                float envAttack = i < attackSamples ? i / attackSamples : 1f;
                int samplesFromEnd = sampleCount - 1 - i;
                float envDecay = samplesFromEnd < decaySamples ? samplesFromEnd / decaySamples : 1f;
                float envelope = Mathf.Min(envAttack, envDecay);

                data[i] = Mathf.Clamp(sample * envelope, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create($"Procedural_{s.soundType}", sampleCount, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float SampleWaveform(Waveform waveform, double phase, float noise)
        {
            double normalized = (phase / (2.0 * Math.PI)) % 1.0;
            if (normalized < 0.0) normalized += 1.0;

            switch (waveform)
            {
                case Waveform.Sine:
                    return (float)Math.Sin(phase);
                case Waveform.Square:
                    return Math.Sin(phase) >= 0.0 ? 1f : -1f;
                case Waveform.Triangle:
                    return (float)(4.0 * Math.Abs(normalized - 0.5) - 1.0);
                case Waveform.Sawtooth:
                    return (float)(2.0 * normalized - 1.0);
                case Waveform.Noise:
                    return noise;
                default:
                    return (float)Math.Sin(phase);
            }
        }
    }
}
