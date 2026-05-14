using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class YaoguangExpressionController : MonoBehaviour
{
    public enum Expression
    {
        Neutral,
        Happy,
        Angry,
        Sad,
        Surprised,
        Shy
    }

    [SerializeField] private YaoguangFaceController faceController;
    [SerializeField] private Expression defaultExpression = Expression.Neutral;
    [SerializeField, Range(1f, 20f)] private float transitionSpeed = 8f;
    [SerializeField] private bool enableAutoBlink = true;
    [SerializeField] private Vector2 blinkInterval = new Vector2(2.4f, 5.2f);
    [SerializeField, Range(0.03f, 0.25f)] private float blinkDuration = 0.09f;

    private readonly Dictionary<string, float> currentWeights = new Dictionary<string, float>();
    private readonly Dictionary<string, float> targetWeights = new Dictionary<string, float>();
    private readonly Dictionary<string, float> performanceHappyWeights = new Dictionary<string, float>();
    private Expression currentExpression;
    private string blinkShape;
    private float blinkClock;
    private float nextBlinkTime;
    private float currentPerformanceHappyWeight;
    private float targetPerformanceHappyWeight;

    public Expression CurrentExpression => currentExpression;

    private void Awake()
    {
        if (faceController == null)
        {
            faceController = GetComponent<YaoguangFaceController>() ?? GetComponentInChildren<YaoguangFaceController>();
        }

        ResolveBlinkShape();
        SetExpression(defaultExpression);
        ScheduleNextBlink();
    }

    private void Update()
    {
        UpdateExpressionWeights();
        UpdateBlink();
        faceController?.Apply();
    }

    public void SetExpression(string expressionId)
    {
        if (Enum.TryParse(expressionId, true, out Expression expression))
        {
            SetExpression(expression);
            return;
        }

        Debug.LogWarning($"Unknown Yaoguang expression '{expressionId}'.", this);
    }

    public void SetExpression(Expression expression)
    {
        currentExpression = expression;
        targetWeights.Clear();

        switch (expression)
        {
            case Expression.Happy:
                AddHappyTargets(targetWeights, 1f);
                break;
            case Expression.Angry:
                AddTarget(95f, "怒り", "怒った", "怒った2", "怒");
                AddTarget(45f, "ムッ");
                break;
            case Expression.Sad:
                AddTarget(85f, "悲しい", "困る", "心配する", "心配する2");
                AddTarget(45f, "口角下げ", "口角下げ2");
                break;
            case Expression.Surprised:
                AddTarget(90f, "びっくり", "驚かす", "！", "！！");
                AddTarget(55f, "大口", "あ");
                break;
            case Expression.Shy:
                AddTarget(80f, "慈愛", "慈愛2", "なごみ", "はぁと");
                AddTarget(75f, "脸红", "顔赤", "頬染め");
                AddTarget(35f, "にやり", "笑い");
                break;
            case Expression.Neutral:
            default:
                break;
        }
    }

    public void ClearExpression()
    {
        SetExpression(Expression.Neutral);
    }

    public void SetPerformanceHappyWeight(float weight)
    {
        targetPerformanceHappyWeight = Mathf.Clamp(weight, 0f, 100f);
    }

    private void UpdateExpressionWeights()
    {
        if (faceController == null)
        {
            return;
        }

        foreach (var shapeName in SnapshotKeys(currentWeights, targetWeights))
        {
            targetWeights.TryGetValue(shapeName, out var target);
            currentWeights.TryGetValue(shapeName, out var current);
            var next = Mathf.Lerp(current, target, Time.deltaTime * transitionSpeed);

            if (next <= 0.01f && target <= 0.01f)
            {
                currentWeights.Remove(shapeName);
                faceController.SetExpressionWeight(shapeName, 0f);
                continue;
            }

            currentWeights[shapeName] = next;
        }

        currentPerformanceHappyWeight = Mathf.Lerp(
            currentPerformanceHappyWeight,
            targetPerformanceHappyWeight,
            Time.deltaTime * transitionSpeed);
        RebuildPerformanceHappyWeights();
        ApplyExpressionLayers();
    }

    private void UpdateBlink()
    {
        if (!enableAutoBlink || faceController == null || string.IsNullOrEmpty(blinkShape))
        {
            return;
        }

        blinkClock += Time.deltaTime;
        var blinkWeight = 0f;

        if (blinkClock >= nextBlinkTime)
        {
            var t = Mathf.Clamp01((blinkClock - nextBlinkTime) / blinkDuration);
            blinkWeight = Mathf.Sin(t * Mathf.PI) * 100f;

            if (t >= 1f)
            {
                blinkClock = 0f;
                ScheduleNextBlink();
            }
        }

        faceController.SetBlinkWeight(blinkShape, blinkWeight);
    }

    private void AddTarget(float weight, params string[] candidates)
    {
        AddTarget(targetWeights, weight, candidates);
    }

    private void AddHappyTargets(IDictionary<string, float> layer, float scale)
    {
        AddTarget(layer, 90f * scale, "笑い", "笑い2", "喜び", "喜び2", "にやり");
        AddTarget(layer, 35f * scale, "口角上げ");
    }

    private void AddTarget(IDictionary<string, float> layer, float weight, params string[] candidates)
    {
        if (faceController == null)
        {
            return;
        }

        var shapeName = faceController.FindFirstAvailable(candidates);
        if (!string.IsNullOrEmpty(shapeName))
        {
            layer[shapeName] = weight;
        }
    }

    private void RebuildPerformanceHappyWeights()
    {
        performanceHappyWeights.Clear();
        AddHappyTargets(performanceHappyWeights, currentPerformanceHappyWeight / 100f);
    }

    private void ApplyExpressionLayers()
    {
        foreach (var shapeName in SnapshotKeys(currentWeights, performanceHappyWeights))
        {
            currentWeights.TryGetValue(shapeName, out var expressionWeight);
            performanceHappyWeights.TryGetValue(shapeName, out var performanceWeight);
            faceController.SetExpressionWeight(shapeName, Mathf.Max(expressionWeight, performanceWeight));
        }
    }

    private void ResolveBlinkShape()
    {
        if (faceController == null)
        {
            return;
        }

        blinkShape = faceController.FindFirstAvailable("まばたき", "ウィンク", "Blink");
    }

    private void ScheduleNextBlink()
    {
        nextBlinkTime = UnityEngine.Random.Range(blinkInterval.x, blinkInterval.y);
    }

    private static IEnumerable<string> SnapshotKeys(
        IReadOnlyDictionary<string, float> first,
        IReadOnlyDictionary<string, float> second)
    {
        var keys = new HashSet<string>(first.Keys);
        keys.UnionWith(second.Keys);
        return keys;
    }
}
