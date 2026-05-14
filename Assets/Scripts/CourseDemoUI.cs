using UnityEngine;

[DisallowMultipleComponent]
public sealed class CourseDemoUI : MonoBehaviour
{
    private const int PanelWidth = 226;
    private const int ButtonWidth = 210;
    private const int ButtonHeight = 32;
    private const int Gap = 8;
    private const int ButtonCount = 16;
    private const int SectionGapCount = 3;
    private const int PanelHeight = 44 + ButtonCount * ButtonHeight + (ButtonCount - 1) * Gap + SectionGapCount * Gap + 16;

    [SerializeField] private YaoguangLipSyncDriver lipSyncDriver;
    [SerializeField] private YaoguangExpressionController expressionController;
    [SerializeField] private YaoguangProceduralActionController actionController;
    [SerializeField] private ConvaiVoiceBridge convaiVoiceBridge;
    [SerializeField] private CourseCameraViewController cameraViewController;
    [SerializeField] private YaoguangConversationLogUI conversationLogUI;

    private Rect panelRect = new Rect(4f, 26f, PanelWidth, PanelHeight);
    private bool convaiTalkHeld;

    private void Awake()
    {
        if (lipSyncDriver == null) lipSyncDriver = FindObjectOfType<YaoguangLipSyncDriver>();
        if (expressionController == null) expressionController = FindObjectOfType<YaoguangExpressionController>();
        if (actionController == null) actionController = FindObjectOfType<YaoguangProceduralActionController>();
        if (convaiVoiceBridge == null) convaiVoiceBridge = FindObjectOfType<ConvaiVoiceBridge>();
        if (cameraViewController == null) cameraViewController = FindObjectOfType<CourseCameraViewController>();
        if (conversationLogUI == null) conversationLogUI = FindObjectOfType<YaoguangConversationLogUI>();
        if (conversationLogUI == null) conversationLogUI = gameObject.AddComponent<YaoguangConversationLogUI>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            convaiVoiceBridge?.BeginConvaiTalk();
            convaiTalkHeld = true;
        }

        if (Input.GetKeyUp(KeyCode.T))
        {
            convaiVoiceBridge?.EndConvaiTalk();
            convaiTalkHeld = false;
        }
    }

    private void OnDisable()
    {
        if (convaiTalkHeld)
        {
            convaiVoiceBridge?.EndConvaiTalk();
            convaiTalkHeld = false;
        }
    }

    private void OnGUI()
    {
        ClampPanelToScreen();
        panelRect = GUI.Window(GetInstanceID(), panelRect, DrawPanel, "Course Demo");
    }

    private void DrawPanel(int windowId)
    {
        var x = 8;
        var y = 34;

        if (GUI.Button(new Rect(x, y, ButtonWidth, ButtonHeight), "Offline Voice")) lipSyncDriver?.PlayOffline();
        y += ButtonHeight + Gap;
        if (GUI.Button(new Rect(x, y, ButtonWidth, ButtonHeight), "Microphone")) lipSyncDriver?.StartMicrophone();
        y += ButtonHeight + Gap;
        if (GUI.Button(new Rect(x, y, ButtonWidth, ButtonHeight), "Stop Mic")) lipSyncDriver?.StopMicrophone();
        y += ButtonHeight + Gap * 2;

        if (GUI.Button(new Rect(x, y, ButtonWidth, ButtonHeight), "Happy")) expressionController?.SetExpression(YaoguangExpressionController.Expression.Happy);
        y += ButtonHeight + Gap;
        if (GUI.Button(new Rect(x, y, ButtonWidth, ButtonHeight), "Angry")) expressionController?.SetExpression(YaoguangExpressionController.Expression.Angry);
        y += ButtonHeight + Gap;
        if (GUI.Button(new Rect(x, y, ButtonWidth, ButtonHeight), "Sad")) expressionController?.SetExpression(YaoguangExpressionController.Expression.Sad);
        y += ButtonHeight + Gap;
        if (GUI.Button(new Rect(x, y, ButtonWidth, ButtonHeight), "Surprised")) expressionController?.SetExpression(YaoguangExpressionController.Expression.Surprised);
        y += ButtonHeight + Gap;
        if (GUI.Button(new Rect(x, y, ButtonWidth, ButtonHeight), "Shy")) expressionController?.SetExpression(YaoguangExpressionController.Expression.Shy);
        y += ButtonHeight + Gap;
        if (GUI.Button(new Rect(x, y, ButtonWidth, ButtonHeight), "Neutral")) expressionController?.SetExpression(YaoguangExpressionController.Expression.Neutral);
        y += ButtonHeight + Gap * 2;

        if (GUI.Button(new Rect(x, y, ButtonWidth, ButtonHeight), "Wave")) actionController?.Wave();
        y += ButtonHeight + Gap;
        if (GUI.Button(new Rect(x, y, ButtonWidth, ButtonHeight), "Nod")) actionController?.Nod();
        y += ButtonHeight + Gap;
        if (GUI.Button(new Rect(x, y, ButtonWidth, ButtonHeight), "Bow")) actionController?.Bow();
        y += ButtonHeight + Gap;
        if (GUI.Button(new Rect(x, y, ButtonWidth, ButtonHeight), "Stop Action")) actionController?.StopAction();
        y += ButtonHeight + Gap * 2;

        if (GUI.Button(new Rect(x, y, ButtonWidth, ButtonHeight), "Toggle View")) cameraViewController?.ToggleView();
        y += ButtonHeight + Gap;
        if (GUI.Button(new Rect(x, y, ButtonWidth, ButtonHeight), "Apply Voice Hook")) convaiVoiceBridge?.ApplyCustomVoiceSettings();
        y += ButtonHeight + Gap;
        DrawConvaiTalkButton(new Rect(x, y, ButtonWidth, ButtonHeight));

        GUI.DragWindow(new Rect(0f, 0f, panelRect.width, 28f));
    }

    private void DrawConvaiTalkButton(Rect rect)
    {
        var currentEvent = Event.current;
        var mouseOverButton = rect.Contains(currentEvent.mousePosition);
        if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0 && mouseOverButton)
        {
            convaiVoiceBridge?.BeginConvaiTalk();
            convaiTalkHeld = true;
            currentEvent.Use();
        }
        else if (convaiTalkHeld && currentEvent.type == EventType.MouseUp && currentEvent.button == 0)
        {
            convaiVoiceBridge?.EndConvaiTalk();
            convaiTalkHeld = false;
            currentEvent.Use();
        }

        GUI.Button(rect, convaiTalkHeld ? "Recording... Release" : "Hold Convai Talk");
    }

    private void ClampPanelToScreen()
    {
        var maxX = Mathf.Max(0f, Screen.width - panelRect.width);
        var maxY = Mathf.Max(0f, Screen.height - panelRect.height);
        panelRect.x = Mathf.Clamp(panelRect.x, 0f, maxX);
        panelRect.y = Mathf.Clamp(panelRect.y, 0f, maxY);
    }
}
