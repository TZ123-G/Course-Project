using System;
using System.Reflection;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ConvaiVoiceBridge : MonoBehaviour
{
    [Header("Convai")]
    [SerializeField] private MonoBehaviour convaiCharacterComponent;
    [SerializeField] private AudioSource convaiResponseAudioSource;

    [Header("Custom Voice Hook")]
    [SerializeField] private string voiceProvider = "ElevenLabs";
    [SerializeField] private string customVoiceId;
    [SerializeField] private string convaiCharacterId;

    [Header("Local Fallbacks")]
    [SerializeField] private YaoguangLipSyncDriver lipSyncDriver;
    [SerializeField] private YaoguangExpressionController expressionController;
    [SerializeField] private YaoguangProceduralActionController actionController;

    public string VoiceProvider
    {
        get => voiceProvider;
        set => voiceProvider = value;
    }

    public string CustomVoiceId
    {
        get => customVoiceId;
        set => customVoiceId = value;
    }

    public string ConvaiCharacterId
    {
        get => convaiCharacterId;
        set => convaiCharacterId = value;
    }

    private void Awake()
    {
        if (lipSyncDriver == null)
        {
            lipSyncDriver = GetComponent<YaoguangLipSyncDriver>() ?? GetComponentInChildren<YaoguangLipSyncDriver>();
        }

        if (expressionController == null)
        {
            expressionController = GetComponent<YaoguangExpressionController>() ?? GetComponentInChildren<YaoguangExpressionController>();
        }

        if (actionController == null)
        {
            actionController = GetComponent<YaoguangProceduralActionController>() ?? GetComponentInChildren<YaoguangProceduralActionController>();
        }

        AutoBindConvaiAudio();
    }

    public void BindConvaiResponseAudioSource(AudioSource source)
    {
        convaiResponseAudioSource = source;
        lipSyncDriver?.BindExternalAudioSource(source);
    }

    public void ApplyCustomVoiceSettings()
    {
        if (convaiCharacterComponent == null)
        {
            Debug.Log("Convai SDK component is not assigned yet. Configure the voice in Convai Playground, then assign the component here if runtime updates are needed.", this);
            return;
        }

        TrySetStringMember(convaiCharacterComponent, "voiceProvider", voiceProvider);
        TrySetStringMember(convaiCharacterComponent, "customVoiceId", customVoiceId);
        TrySetStringMember(convaiCharacterComponent, "voiceId", customVoiceId);
        TrySetStringMember(convaiCharacterComponent, "characterID", convaiCharacterId);
        TrySetStringMember(convaiCharacterComponent, "characterId", convaiCharacterId);

        Debug.Log("Custom voice fields were offered to the Convai component. If the SDK ignores them, set the ElevenLabs custom voice in Convai Playground.", this);
    }

    public void DoAction(string actionName)
    {
        actionController?.Execute(actionName);
    }

    public void OnConvaiAction(string actionName)
    {
        DoAction(actionName);
    }

    public void SetEmotion(string emotionName)
    {
        expressionController?.SetExpression(emotionName);
    }

    public void OnConvaiEmotion(string emotionName)
    {
        SetEmotion(emotionName);
    }

    private void AutoBindConvaiAudio()
    {
        if (convaiResponseAudioSource != null)
        {
            lipSyncDriver?.BindExternalAudioSource(convaiResponseAudioSource);
            return;
        }

        if (convaiCharacterComponent == null)
        {
            return;
        }

        convaiResponseAudioSource = convaiCharacterComponent.GetComponent<AudioSource>();
        if (convaiResponseAudioSource != null)
        {
            lipSyncDriver?.BindExternalAudioSource(convaiResponseAudioSource);
        }
    }

    private static void TrySetStringMember(MonoBehaviour component, string memberName, string value)
    {
        if (component == null || string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var type = component.GetType();
        var field = type.GetField(memberName, flags);
        if (field != null && field.FieldType == typeof(string))
        {
            field.SetValue(component, value);
            return;
        }

        var property = type.GetProperty(memberName, flags);
        if (property != null && property.CanWrite && property.PropertyType == typeof(string))
        {
            property.SetValue(component, value);
        }
    }
}
