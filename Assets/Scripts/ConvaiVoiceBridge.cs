using System;
using System.Reflection;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ConvaiVoiceBridge : MonoBehaviour
{
    private const float DuplicateMessageWindowSeconds = 1.5f;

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
    [SerializeField] private YaoguangConversationLogUI conversationLogUI;

    private bool convaiListening;
    private string lastCharacterResponse;
    private float lastCharacterResponseTime = -100f;
    private string lastUserTranscript;
    private float lastUserTranscriptTime = -100f;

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

        if (conversationLogUI == null)
        {
            conversationLogUI = FindObjectOfType<YaoguangConversationLogUI>();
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
        EnsureConvaiCharacterComponent();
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

    public void BeginConvaiTalk()
    {
        EnsureConvaiCharacterComponent();
        if (convaiCharacterComponent == null)
        {
            Debug.LogWarning("Convai character component is not assigned. Run Tools > Course Design > Convai Setup Helper first.", this);
            return;
        }

        if (convaiListening)
        {
            return;
        }

        TrySetBoolMember(convaiCharacterComponent, "isCharacterActive", true);
        if (TryInvokeMethod(convaiCharacterComponent, "StartListening"))
        {
            convaiListening = true;
        }
    }

    public void EndConvaiTalk()
    {
        EnsureConvaiCharacterComponent();
        if (convaiCharacterComponent == null || !convaiListening)
        {
            return;
        }

        if (TryInvokeMethod(convaiCharacterComponent, "StopListening"))
        {
            convaiListening = false;
        }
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

    public void OnUserTranscript(string text)
    {
        if (ShouldSkipDuplicate(text, ref lastUserTranscript, ref lastUserTranscriptTime))
        {
            return;
        }

        GetConversationLogUI()?.AddUserMessage(text);
    }

    public void OnCharacterResponse(string text)
    {
        if (ShouldSkipDuplicate(text, ref lastCharacterResponse, ref lastCharacterResponseTime))
        {
            return;
        }

        GetConversationLogUI()?.AddCharacterMessage(text);
    }

    private void AutoBindConvaiAudio()
    {
        EnsureConvaiCharacterComponent();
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

    private void EnsureConvaiCharacterComponent()
    {
        if (convaiCharacterComponent != null)
        {
            return;
        }

        foreach (var component in GetComponents<MonoBehaviour>())
        {
            if (component != null && component.GetType().Name == "ConvaiNPC")
            {
                convaiCharacterComponent = component;
                break;
            }
        }
    }

    private YaoguangConversationLogUI GetConversationLogUI()
    {
        if (conversationLogUI == null)
        {
            conversationLogUI = FindObjectOfType<YaoguangConversationLogUI>();
        }

        if (conversationLogUI == null)
        {
            var logObject = new GameObject("Yaoguang Conversation Log UI");
            conversationLogUI = logObject.AddComponent<YaoguangConversationLogUI>();
        }

        return conversationLogUI;
    }

    private static bool ShouldSkipDuplicate(string text, ref string lastText, ref float lastTime)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        string normalizedText = text.Trim();
        float now = Time.unscaledTime;
        if (lastText == normalizedText && now - lastTime <= DuplicateMessageWindowSeconds)
        {
            return true;
        }

        lastText = normalizedText;
        lastTime = now;
        return false;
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

    private static void TrySetBoolMember(MonoBehaviour component, string memberName, bool value)
    {
        if (component == null)
        {
            return;
        }

        var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var type = component.GetType();
        var field = type.GetField(memberName, flags);
        if (field != null && field.FieldType == typeof(bool))
        {
            field.SetValue(component, value);
            return;
        }

        var property = type.GetProperty(memberName, flags);
        if (property != null && property.CanWrite && property.PropertyType == typeof(bool))
        {
            property.SetValue(component, value);
        }
    }

    private static bool TryInvokeMethod(MonoBehaviour component, string methodName)
    {
        if (component == null)
        {
            return false;
        }

        var method = component.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (method == null || method.GetParameters().Length != 0)
        {
            return false;
        }

        try
        {
            method.Invoke(component, null);
        }
        catch (TargetInvocationException exception)
        {
            Debug.LogException(exception.InnerException ?? exception, component);
            return false;
        }

        return true;
    }
}
