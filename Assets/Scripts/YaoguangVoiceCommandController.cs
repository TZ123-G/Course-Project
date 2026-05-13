using System.Collections.Generic;
using UnityEngine;

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using UnityEngine.Windows.Speech;
#endif

[DisallowMultipleComponent]
public sealed class YaoguangVoiceCommandController : MonoBehaviour
{
    [SerializeField] private YaoguangExpressionController expressionController;
    [SerializeField] private YaoguangProceduralActionController actionController;
    [SerializeField] private bool startListeningOnEnable = true;
    [SerializeField] private bool fallbackKeyboardEnabled = true;

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private KeywordRecognizer keywordRecognizer;
#endif

    private readonly Dictionary<string, System.Action> commands = new Dictionary<string, System.Action>();

    private void Awake()
    {
        if (expressionController == null)
        {
            expressionController = GetComponent<YaoguangExpressionController>() ?? GetComponentInChildren<YaoguangExpressionController>();
        }

        if (actionController == null)
        {
            actionController = GetComponent<YaoguangProceduralActionController>() ?? GetComponentInChildren<YaoguangProceduralActionController>();
        }

        BuildCommands();
    }

    private void OnEnable()
    {
        if (startListeningOnEnable)
        {
            StartListening();
        }
    }

    private void OnDisable()
    {
        StopListening();
    }

    private void Update()
    {
        if (!fallbackKeyboardEnabled)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Alpha1)) ExecuteCommand("开心");
        if (Input.GetKeyDown(KeyCode.Alpha2)) ExecuteCommand("生气");
        if (Input.GetKeyDown(KeyCode.Alpha3)) ExecuteCommand("伤心");
        if (Input.GetKeyDown(KeyCode.Alpha4)) ExecuteCommand("惊讶");
        if (Input.GetKeyDown(KeyCode.Alpha5)) ExecuteCommand("害羞");
        if (Input.GetKeyDown(KeyCode.W)) ExecuteCommand("挥手");
        if (Input.GetKeyDown(KeyCode.N)) ExecuteCommand("点头");
        if (Input.GetKeyDown(KeyCode.B)) ExecuteCommand("鞠躬");
        if (Input.GetKeyDown(KeyCode.S)) ExecuteCommand("停止");
    }

    public void StartListening()
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        if (keywordRecognizer != null || commands.Count == 0)
        {
            return;
        }

        keywordRecognizer = new KeywordRecognizer(new List<string>(commands.Keys).ToArray());
        keywordRecognizer.OnPhraseRecognized += OnPhraseRecognized;
        keywordRecognizer.Start();
#else
        Debug.Log("Keyword speech recognition is only available on Windows builds. Keyboard/UI fallback remains available.", this);
#endif
    }

    public void StopListening()
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        if (keywordRecognizer == null)
        {
            return;
        }

        keywordRecognizer.OnPhraseRecognized -= OnPhraseRecognized;
        if (keywordRecognizer.IsRunning)
        {
            keywordRecognizer.Stop();
        }

        keywordRecognizer.Dispose();
        keywordRecognizer = null;
#endif
    }

    public void ExecuteCommand(string phrase)
    {
        if (string.IsNullOrWhiteSpace(phrase))
        {
            return;
        }

        if (commands.TryGetValue(phrase.Trim(), out var action))
        {
            action.Invoke();
        }
        else
        {
            Debug.Log($"No Yaoguang voice command is mapped for '{phrase}'.", this);
        }
    }

    private void BuildCommands()
    {
        commands.Clear();
        AddExpressionCommand(YaoguangExpressionController.Expression.Happy, "开心", "高兴", "笑一下", "微笑");
        AddExpressionCommand(YaoguangExpressionController.Expression.Angry, "生气", "愤怒");
        AddExpressionCommand(YaoguangExpressionController.Expression.Sad, "伤心", "难过", "悲伤");
        AddExpressionCommand(YaoguangExpressionController.Expression.Surprised, "惊讶", "吃惊");
        AddExpressionCommand(YaoguangExpressionController.Expression.Shy, "害羞", "脸红");
        AddExpressionCommand(YaoguangExpressionController.Expression.Neutral, "普通", "恢复表情");

        AddActionCommand("wave", "挥手", "打招呼");
        AddActionCommand("nod", "点头");
        AddActionCommand("bow", "鞠躬");
        AddActionCommand("stop", "停止", "停下");
    }

    private void AddExpressionCommand(YaoguangExpressionController.Expression expression, params string[] phrases)
    {
        foreach (var phrase in phrases)
        {
            commands[phrase] = () => expressionController?.SetExpression(expression);
        }
    }

    private void AddActionCommand(string actionId, params string[] phrases)
    {
        foreach (var phrase in phrases)
        {
            commands[phrase] = () => actionController?.Execute(actionId);
        }
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private void OnPhraseRecognized(PhraseRecognizedEventArgs args)
    {
        ExecuteCommand(args.text);
    }
#endif
}
