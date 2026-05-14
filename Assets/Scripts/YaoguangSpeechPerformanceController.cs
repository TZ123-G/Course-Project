using UnityEngine;

[DisallowMultipleComponent]
public sealed class YaoguangSpeechPerformanceController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private YaoguangLipSyncDriver lipSyncDriver;
    [SerializeField] private YaoguangExpressionController expressionController;

    [Header("Happy Smile")]
    [SerializeField] private Vector2 firstSmileDelay = new Vector2(0.8f, 1.6f);
    [SerializeField, Range(0.1f, 5f)] private float smileDuration = 2f;
    [SerializeField] private Vector2 smileWeight = new Vector2(100f, 100f);

    private bool smileActive;
    private float speechClock;
    private float smileClock;
    private float nextSmileTime;
    private float currentSmileDuration;
    private float currentSmileWeight;

    private void Awake()
    {
        ResolveReferences();
        ScheduleNextSmile();
    }

    private void Update()
    {
        ResolveReferences();

        var speakingAmount = lipSyncDriver != null && lipSyncDriver.IsSpeaking
            ? Mathf.Clamp01(lipSyncDriver.SmoothedSpeechAmount)
            : 0f;

        UpdateHappySmile(speakingAmount);
    }

    private void OnDisable()
    {
        expressionController?.SetPerformanceHappyWeight(0f);
    }

    private void ResolveReferences()
    {
        if (lipSyncDriver == null)
        {
            lipSyncDriver = GetComponent<YaoguangLipSyncDriver>() ?? FindObjectOfType<YaoguangLipSyncDriver>();
        }

        if (expressionController == null)
        {
            expressionController = GetComponent<YaoguangExpressionController>() ?? FindObjectOfType<YaoguangExpressionController>();
        }

    }

    private void UpdateHappySmile(float speakingAmount)
    {
        if (expressionController == null)
        {
            return;
        }

        if (speakingAmount <= 0.05f)
        {
            speechClock = 0f;
            smileClock = 0f;
            smileActive = false;
            expressionController.SetPerformanceHappyWeight(0f);
            return;
        }

        speechClock += Time.deltaTime;
        var targetWeight = 0f;

        if (!smileActive && speechClock >= nextSmileTime)
        {
            smileActive = true;
            smileClock = 0f;
            currentSmileDuration = smileDuration;
            currentSmileWeight = UnityEngine.Random.Range(smileWeight.x, smileWeight.y);
        }

        if (smileActive)
        {
            smileClock += Time.deltaTime;
            var normalized = Mathf.Clamp01(smileClock / Mathf.Max(currentSmileDuration, 0.01f));
            targetWeight = Mathf.Sin(normalized * Mathf.PI) * currentSmileWeight;

            if (normalized >= 1f)
            {
                smileActive = false;
                speechClock = 0f;
                smileClock = 0f;
                ScheduleNextSmile();
            }
        }

        expressionController.SetPerformanceHappyWeight(targetWeight);
    }

    private void ScheduleNextSmile()
    {
        nextSmileTime = UnityEngine.Random.Range(firstSmileDelay.x, firstSmileDelay.y);
    }
}
