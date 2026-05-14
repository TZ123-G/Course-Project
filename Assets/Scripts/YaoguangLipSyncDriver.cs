using System;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
[DisallowMultipleComponent]
public sealed class YaoguangLipSyncDriver : MonoBehaviour
{
    public enum LipSyncMode
    {
        OfflineClip,
        Microphone,
        ExternalAudioSource
    }

    [Header("Mode")]
    [SerializeField] private LipSyncMode mode;
    [SerializeField] private AudioClip offlineClip;
    [SerializeField] private AudioSource externalAudioSource;
    [SerializeField] private bool playOnStart;

    [Header("Face")]
    [SerializeField] private YaoguangFaceController faceController;
    [SerializeField, Range(0.1f, 2f)] private float mouthIntensity = 1f;
    [SerializeField, Range(1f, 30f)] private float smoothing = 14f;
    [SerializeField, Range(0.01f, 0.35f)] private float speakingThreshold = 0.06f;
    [SerializeField, Range(1f, 20f)] private float speechSmoothing = 8f;

    [Header("Microphone")]
    [SerializeField] private int microphoneLengthSeconds = 2;
    [SerializeField] private int microphoneFrequency = 16000;

    private readonly float[] samples = new float[512];
    private readonly float[] spectrum = new float[256];

    private AudioSource localAudioSource;
    private string currentMicrophone;
    private VisemeShapes visemes;
    private VisemeState current;
    private bool activeSourceIsPlaying;

    public bool IsSpeaking => activeSourceIsPlaying && SmoothedSpeechAmount >= speakingThreshold;

    public float SpeechLoudness { get; private set; }

    public float SmoothedSpeechAmount { get; private set; }

    public LipSyncMode Mode
    {
        get => mode;
        set => mode = value;
    }

    public bool IsMicrophoneRunning => !string.IsNullOrEmpty(currentMicrophone) && Microphone.IsRecording(currentMicrophone);

    private void Awake()
    {
        localAudioSource = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
        if (faceController == null)
        {
            faceController = GetComponent<YaoguangFaceController>() ?? GetComponentInChildren<YaoguangFaceController>();
        }
    }

    private void Start()
    {
        ResolveVisemes();

        if (!playOnStart)
        {
            return;
        }

        if (mode == LipSyncMode.Microphone)
        {
            StartMicrophone();
        }
        else if (mode == LipSyncMode.OfflineClip)
        {
            PlayOffline();
        }
    }

    private void Update()
    {
        var source = GetActiveAudioSource();
        activeSourceIsPlaying = source != null && source.isPlaying;
        var target = activeSourceIsPlaying ? AnalyzeAudio(source) : default;
        SpeechLoudness = target.Loudness;
        SmoothedSpeechAmount = Mathf.Lerp(SmoothedSpeechAmount, SpeechLoudness, Time.deltaTime * speechSmoothing);
        current = VisemeState.Lerp(current, target, Time.deltaTime * smoothing);
        ApplyVisemes(current);
    }

    private void OnDisable()
    {
        StopMicrophone();
        faceController?.ClearLipWeights();
        faceController?.Apply();
    }

    public void PlayOffline()
    {
        mode = LipSyncMode.OfflineClip;
        StopMicrophone();

        localAudioSource.clip = offlineClip != null ? offlineClip : CreateDemoClip();
        localAudioSource.loop = false;
        localAudioSource.Play();
    }

    public void StartMicrophone()
    {
        mode = LipSyncMode.Microphone;
        StopMicrophone();

        if (Microphone.devices.Length == 0)
        {
            Debug.LogWarning("No microphone device was found. Lip sync will stay in silent mode.", this);
            return;
        }

        currentMicrophone = Microphone.devices[0];
        localAudioSource.clip = Microphone.Start(currentMicrophone, true, microphoneLengthSeconds, microphoneFrequency);
        localAudioSource.loop = true;
        localAudioSource.Play();
    }

    public void StopMicrophone()
    {
        if (!string.IsNullOrEmpty(currentMicrophone) && Microphone.IsRecording(currentMicrophone))
        {
            Microphone.End(currentMicrophone);
        }

        currentMicrophone = string.Empty;
        if (localAudioSource != null && mode == LipSyncMode.Microphone)
        {
            localAudioSource.Stop();
        }
    }

    public void BindExternalAudioSource(AudioSource source)
    {
        StopMicrophone();
        externalAudioSource = source;
        mode = LipSyncMode.ExternalAudioSource;
    }

    private AudioSource GetActiveAudioSource()
    {
        return mode == LipSyncMode.ExternalAudioSource && externalAudioSource != null
            ? externalAudioSource
            : localAudioSource;
    }

    private void ResolveVisemes()
    {
        if (faceController == null)
        {
            return;
        }

        visemes = new VisemeShapes
        {
            A = faceController.FindFirstAvailable("あ", "大口", "口"),
            I = faceController.FindFirstAvailable("い", "い2", "口横広げ"),
            U = faceController.FindFirstAvailable("う", "ムッ", "口横縮め"),
            E = faceController.FindFirstAvailable("え", "え2", "え3"),
            O = faceController.FindFirstAvailable("お", "お2", "ワ", "ワ1", "ワ2"),
            N = faceController.FindFirstAvailable("ん", "口", "口下")
        };
    }

    private VisemeState AnalyzeAudio(AudioSource source)
    {
        source.GetOutputData(samples, 0);
        source.GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris);

        var rms = 0f;
        for (var i = 0; i < samples.Length; i++)
        {
            rms += samples[i] * samples[i];
        }

        rms = Mathf.Sqrt(rms / samples.Length);
        var loudness = Mathf.Clamp01(rms * 18f * mouthIntensity);
        if (loudness <= 0.015f)
        {
            return default;
        }

        var low = BandEnergy(0, 8);
        var mid = BandEnergy(8, 36);
        var high = BandEnergy(36, 120);
        var total = Mathf.Max(low + mid + high, 0.0001f);

        low /= total;
        mid /= total;
        high /= total;

        return new VisemeState
        {
            Loudness = loudness,
            A = loudness * Mathf.Clamp01(0.55f + low * 0.75f - high * 0.25f),
            I = loudness * Mathf.Clamp01(high * 1.15f),
            U = loudness * Mathf.Clamp01(low * 0.95f),
            E = loudness * Mathf.Clamp01(mid * 0.95f + high * 0.25f),
            O = loudness * Mathf.Clamp01(low * 0.75f + mid * 0.25f),
            N = loudness * 0.25f
        };
    }

    private float BandEnergy(int startInclusive, int endExclusive)
    {
        var result = 0f;
        var cappedEnd = Mathf.Min(endExclusive, spectrum.Length);
        for (var i = startInclusive; i < cappedEnd; i++)
        {
            result += spectrum[i];
        }

        return result;
    }

    private void ApplyVisemes(VisemeState state)
    {
        if (faceController == null)
        {
            return;
        }

        faceController.ClearLipWeights();
        faceController.SetLipWeight(visemes.A, state.A * 100f);
        faceController.SetLipWeight(visemes.I, state.I * 100f);
        faceController.SetLipWeight(visemes.U, state.U * 100f);
        faceController.SetLipWeight(visemes.E, state.E * 100f);
        faceController.SetLipWeight(visemes.O, state.O * 100f);
        faceController.SetLipWeight(visemes.N, state.N * 100f);
        faceController.Apply();
    }

    private static AudioClip CreateDemoClip()
    {
        const int frequency = 16000;
        const float duration = 2.8f;
        var sampleCount = Mathf.RoundToInt(frequency * duration);
        var data = new float[sampleCount];

        for (var i = 0; i < sampleCount; i++)
        {
            var time = i / (float)frequency;
            var envelope = Mathf.PingPong(time * 3.2f, 1f);
            envelope = Mathf.SmoothStep(0.05f, 1f, envelope);
            data[i] = Mathf.Sin(time * Mathf.PI * 2f * (180f + Mathf.Sin(time * 8f) * 55f)) * envelope * 0.18f;
        }

        var clip = AudioClip.Create("Generated Course Demo Voice", sampleCount, 1, frequency, false);
        clip.SetData(data, 0);
        return clip;
    }

    [Serializable]
    private struct VisemeShapes
    {
        public string A;
        public string I;
        public string U;
        public string E;
        public string O;
        public string N;
    }

    private struct VisemeState
    {
        public float Loudness;
        public float A;
        public float I;
        public float U;
        public float E;
        public float O;
        public float N;

        public static VisemeState Lerp(VisemeState from, VisemeState to, float t)
        {
            return new VisemeState
            {
                Loudness = Mathf.Lerp(from.Loudness, to.Loudness, t),
                A = Mathf.Lerp(from.A, to.A, t),
                I = Mathf.Lerp(from.I, to.I, t),
                U = Mathf.Lerp(from.U, to.U, t),
                E = Mathf.Lerp(from.E, to.E, t),
                O = Mathf.Lerp(from.O, to.O, t),
                N = Mathf.Lerp(from.N, to.N, t)
            };
        }
    }
}
