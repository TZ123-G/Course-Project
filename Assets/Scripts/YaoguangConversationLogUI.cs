using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class YaoguangConversationLogUI : MonoBehaviour
{
    [Serializable]
    private struct ConversationMessage
    {
        public string Speaker;
        public string Text;
    }

    private const int WindowWidth = 380;
    private const int WindowHeight = 260;
    private const int Padding = 10;
    private const int HeaderHeight = 30;
    private const int FooterHeight = 34;

    [SerializeField] private string userSpeakerName = "我";
    [SerializeField] private string characterSpeakerName = "爻老板";
    [SerializeField, Min(5)] private int maxMessages = 80;
    [SerializeField] private bool visible = true;

    private readonly List<ConversationMessage> messages = new List<ConversationMessage>();
    private Rect windowRect = new Rect(250f, 26f, WindowWidth, WindowHeight);
    private Vector2 scrollPosition;
    private GUIStyle speakerStyle;
    private GUIStyle messageStyle;
    private GUIStyle emptyStyle;
    private bool placedDefaultWindow;
    private bool scrollToBottom;

    private void OnGUI()
    {
        if (!visible)
        {
            return;
        }

        EnsureStyles();
        PlaceDefaultWindow();
        ClampWindowToScreen();
        windowRect = GUI.Window(GetInstanceID(), windowRect, DrawWindow, "Conversation");
    }

    public void AddUserMessage(string text)
    {
        AddMessage(userSpeakerName, text);
    }

    public void AddCharacterMessage(string text)
    {
        AddMessage(characterSpeakerName, text);
    }

    public void ClearMessages()
    {
        messages.Clear();
        scrollPosition = Vector2.zero;
    }

    public void SetVisible(bool nextVisible)
    {
        visible = nextVisible;
    }

    [ContextMenu("Add Demo Conversation")]
    private void AddDemoConversation()
    {
        AddUserMessage("你好");
        AddCharacterMessage("你好，我是爻老板。");
    }

    private void AddMessage(string speaker, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var nextSpeaker = string.IsNullOrWhiteSpace(speaker) ? characterSpeakerName : speaker.Trim();
        var nextText = text.Trim();
        if (messages.Count > 0)
        {
            var last = messages[messages.Count - 1];
            if (last.Speaker == nextSpeaker && last.Text == nextText)
            {
                return;
            }
        }

        messages.Add(new ConversationMessage
        {
            Speaker = nextSpeaker,
            Text = nextText
        });

        while (messages.Count > maxMessages)
        {
            messages.RemoveAt(0);
        }

        scrollToBottom = true;
    }

    private void DrawWindow(int windowId)
    {
        var contentRect = new Rect(
            Padding,
            HeaderHeight,
            windowRect.width - Padding * 2f,
            windowRect.height - HeaderHeight - FooterHeight);

        GUILayout.BeginArea(contentRect);
        scrollPosition = GUILayout.BeginScrollView(scrollPosition, false, true);

        if (messages.Count == 0)
        {
            GUILayout.Label("等待 Convai 对话内容...", emptyStyle);
        }
        else
        {
            foreach (var message in messages)
            {
                GUILayout.Label(message.Speaker + "：", speakerStyle);
                GUILayout.Label(message.Text, messageStyle);
                GUILayout.Space(8f);
            }
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();

        if (scrollToBottom && Event.current.type == EventType.Repaint)
        {
            scrollPosition.y = float.MaxValue;
            scrollToBottom = false;
        }

        var clearRect = new Rect(
            windowRect.width - 88f,
            windowRect.height - 30f,
            76f,
            24f);

        if (GUI.Button(clearRect, "Clear"))
        {
            ClearMessages();
        }

        GUI.DragWindow(new Rect(0f, 0f, windowRect.width, 28f));
    }

    private void EnsureStyles()
    {
        if (messageStyle != null)
        {
            return;
        }

        speakerStyle = new GUIStyle(GUI.skin.label)
        {
            fontStyle = FontStyle.Bold,
            wordWrap = true
        };

        messageStyle = new GUIStyle(GUI.skin.label)
        {
            wordWrap = true,
            richText = false
        };

        emptyStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Italic,
            wordWrap = true
        };
    }

    private void PlaceDefaultWindow()
    {
        if (placedDefaultWindow || Screen.width <= 0 || Screen.height <= 0)
        {
            return;
        }

        windowRect.x = Mathf.Max(8f, Screen.width - WindowWidth - 18f);
        windowRect.y = Mathf.Max(8f, Screen.height - WindowHeight - 18f);
        placedDefaultWindow = true;
    }

    private void ClampWindowToScreen()
    {
        var maxX = Mathf.Max(0f, Screen.width - windowRect.width);
        var maxY = Mathf.Max(0f, Screen.height - windowRect.height);
        windowRect.x = Mathf.Clamp(windowRect.x, 0f, maxX);
        windowRect.y = Mathf.Clamp(windowRect.y, 0f, maxY);
    }
}
