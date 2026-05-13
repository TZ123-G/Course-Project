using UnityEngine;

[DisallowMultipleComponent]
public sealed class CourseDemoUI : MonoBehaviour
{
    [SerializeField] private YaoguangLipSyncDriver lipSyncDriver;
    [SerializeField] private YaoguangExpressionController expressionController;
    [SerializeField] private YaoguangProceduralActionController actionController;
    [SerializeField] private ConvaiVoiceBridge convaiVoiceBridge;
    [SerializeField] private CourseCameraViewController cameraViewController;

    private void Awake()
    {
        if (lipSyncDriver == null) lipSyncDriver = FindObjectOfType<YaoguangLipSyncDriver>();
        if (expressionController == null) expressionController = FindObjectOfType<YaoguangExpressionController>();
        if (actionController == null) actionController = FindObjectOfType<YaoguangProceduralActionController>();
        if (convaiVoiceBridge == null) convaiVoiceBridge = FindObjectOfType<ConvaiVoiceBridge>();
        if (cameraViewController == null) cameraViewController = FindObjectOfType<CourseCameraViewController>();
    }

    private void OnGUI()
    {
        const int width = 160;
        const int height = 32;
        const int gap = 8;
        const int buttonCount = 15;
        const int sectionGapCount = 3;
        var x = 20;
        var y = 44;
        var panelHeight = 44 + buttonCount * height + (buttonCount - 1) * gap + sectionGapCount * gap + 16;

        GUI.Box(new Rect(x - 10, 10, width + 20, panelHeight), "Course Demo");

        if (GUI.Button(new Rect(x, y, width, height), "Offline Voice")) lipSyncDriver?.PlayOffline();
        y += height + gap;
        if (GUI.Button(new Rect(x, y, width, height), "Microphone")) lipSyncDriver?.StartMicrophone();
        y += height + gap;
        if (GUI.Button(new Rect(x, y, width, height), "Stop Mic")) lipSyncDriver?.StopMicrophone();
        y += height + gap * 2;

        if (GUI.Button(new Rect(x, y, width, height), "Happy")) expressionController?.SetExpression(YaoguangExpressionController.Expression.Happy);
        y += height + gap;
        if (GUI.Button(new Rect(x, y, width, height), "Angry")) expressionController?.SetExpression(YaoguangExpressionController.Expression.Angry);
        y += height + gap;
        if (GUI.Button(new Rect(x, y, width, height), "Sad")) expressionController?.SetExpression(YaoguangExpressionController.Expression.Sad);
        y += height + gap;
        if (GUI.Button(new Rect(x, y, width, height), "Surprised")) expressionController?.SetExpression(YaoguangExpressionController.Expression.Surprised);
        y += height + gap;
        if (GUI.Button(new Rect(x, y, width, height), "Shy")) expressionController?.SetExpression(YaoguangExpressionController.Expression.Shy);
        y += height + gap;
        if (GUI.Button(new Rect(x, y, width, height), "Neutral")) expressionController?.SetExpression(YaoguangExpressionController.Expression.Neutral);
        y += height + gap * 2;

        if (GUI.Button(new Rect(x, y, width, height), "Wave")) actionController?.Wave();
        y += height + gap;
        if (GUI.Button(new Rect(x, y, width, height), "Nod")) actionController?.Nod();
        y += height + gap;
        if (GUI.Button(new Rect(x, y, width, height), "Bow")) actionController?.Bow();
        y += height + gap;
        if (GUI.Button(new Rect(x, y, width, height), "Stop Action")) actionController?.StopAction();
        y += height + gap * 2;

        if (GUI.Button(new Rect(x, y, width, height), "Toggle View")) cameraViewController?.ToggleView();
        y += height + gap;
        if (GUI.Button(new Rect(x, y, width, height), "Apply Voice Hook")) convaiVoiceBridge?.ApplyCustomVoiceSettings();
    }
}
