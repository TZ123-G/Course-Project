using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class YaoguangProceduralActionController : MonoBehaviour
{
    private enum ActionState
    {
        Idle,
        Wave,
        Nod,
        Bow
    }

    private enum IdleGesture
    {
        None,
        HeadTilt,
        MiniNod,
        HandFlutter
    }

    [Header("Rig")]
    [SerializeField] private Animator animator;
    [SerializeField, Range(1f, 12f)] private float actionBlendSpeed = 7f;

    [Header("Lively Idle")]
    [SerializeField] private bool enableLivelyIdle = true;
    [SerializeField, Range(0f, 2f)] private float breathingAmount = 1f;
    [SerializeField, Range(0f, 2f)] private float swayAmount = 1f;
    [SerializeField] private Vector2 idleGestureInterval = new Vector2(2.4f, 5.5f);
    [SerializeField] private Vector2 idleGestureDuration = new Vector2(0.9f, 1.8f);

    private readonly Dictionary<Transform, Quaternion> restRotations = new Dictionary<Transform, Quaternion>();
    private Transform hips;
    private Transform spine;
    private Transform chest;
    private Transform head;
    private Transform rightUpperArm;
    private Transform rightLowerArm;
    private Transform rightHand;

    private ActionState state;
    private IdleGesture idleGesture;
    private float actionTime;
    private float idleTime;
    private float gestureClock;
    private float currentGestureDuration;
    private float nextGestureTime;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>() ?? FindObjectOfType<Animator>();
        }

        CacheHumanoidBones();
        ScheduleNextIdleGesture();
    }

    private void LateUpdate()
    {
        idleTime += Time.deltaTime;
        actionTime += Time.deltaTime;

        UpdateIdleGesture();
        ApplyPose();
    }

    public void Execute(string actionId)
    {
        switch (actionId.ToLowerInvariant())
        {
            case "wave":
                Wave();
                break;
            case "nod":
                Nod();
                break;
            case "bow":
                Bow();
                break;
            case "stop":
                StopAction();
                break;
        }
    }

    public void Wave()
    {
        StartAction(ActionState.Wave);
    }

    public void Nod()
    {
        StartAction(ActionState.Nod);
    }

    public void Bow()
    {
        StartAction(ActionState.Bow);
    }

    public void StopAction()
    {
        StartAction(ActionState.Idle);
    }

    private void StartAction(ActionState nextState)
    {
        state = nextState;
        actionTime = 0f;
        if (nextState != ActionState.Idle)
        {
            idleGesture = IdleGesture.None;
            gestureClock = 0f;
        }
    }

    private void CacheHumanoidBones()
    {
        if (animator == null || !animator.isHuman)
        {
            Debug.LogWarning("Yaoguang action controller could not find a humanoid Animator. Procedural actions will be limited.", this);
            return;
        }

        hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        spine = animator.GetBoneTransform(HumanBodyBones.Spine);
        chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        head = animator.GetBoneTransform(HumanBodyBones.Head);
        rightUpperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        rightLowerArm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);

        RememberRest(hips);
        RememberRest(spine);
        RememberRest(chest);
        RememberRest(head);
        RememberRest(rightUpperArm);
        RememberRest(rightLowerArm);
        RememberRest(rightHand);
    }

    private void RememberRest(Transform bone)
    {
        if (bone != null && !restRotations.ContainsKey(bone))
        {
            restRotations.Add(bone, bone.localRotation);
        }
    }

    private void UpdateIdleGesture()
    {
        if (!enableLivelyIdle || state != ActionState.Idle)
        {
            return;
        }

        if (idleGesture == IdleGesture.None)
        {
            if (idleTime >= nextGestureTime)
            {
                idleGesture = (IdleGesture)Random.Range(1, 4);
                currentGestureDuration = Random.Range(idleGestureDuration.x, idleGestureDuration.y);
                gestureClock = 0f;
            }

            return;
        }

        gestureClock += Time.deltaTime;
        if (gestureClock >= currentGestureDuration)
        {
            idleGesture = IdleGesture.None;
            idleTime = 0f;
            gestureClock = 0f;
            ScheduleNextIdleGesture();
        }
    }

    private void ScheduleNextIdleGesture()
    {
        nextGestureTime = Random.Range(idleGestureInterval.x, idleGestureInterval.y);
    }

    private void ApplyPose()
    {
        var hipsOffset = Quaternion.identity;
        var spineOffset = Quaternion.identity;
        var chestOffset = Quaternion.identity;
        var headOffset = Quaternion.identity;
        var upperArmOffset = Quaternion.identity;
        var lowerArmOffset = Quaternion.identity;
        var handOffset = Quaternion.identity;

        if (enableLivelyIdle)
        {
            ApplyIdleOffsets(ref hipsOffset, ref spineOffset, ref chestOffset, ref headOffset, ref upperArmOffset, ref lowerArmOffset, ref handOffset);
        }

        switch (state)
        {
            case ActionState.Wave:
                ApplyWaveOffsets(ref upperArmOffset, ref lowerArmOffset, ref handOffset);
                break;
            case ActionState.Nod:
                ApplyNodOffsets(ref headOffset);
                break;
            case ActionState.Bow:
                ApplyBowOffsets(ref spineOffset, ref chestOffset, ref headOffset);
                break;
        }

        ApplyRotation(hips, hipsOffset);
        ApplyRotation(spine, spineOffset);
        ApplyRotation(chest, chestOffset);
        ApplyRotation(head, headOffset);
        ApplyRotation(rightUpperArm, upperArmOffset);
        ApplyRotation(rightLowerArm, lowerArmOffset);
        ApplyRotation(rightHand, handOffset);
    }

    private void ApplyIdleOffsets(
        ref Quaternion hipsOffset,
        ref Quaternion spineOffset,
        ref Quaternion chestOffset,
        ref Quaternion headOffset,
        ref Quaternion upperArmOffset,
        ref Quaternion lowerArmOffset,
        ref Quaternion handOffset)
    {
        var breath = Mathf.Sin(idleTime * 2.1f) * breathingAmount;
        var sway = Mathf.Sin(idleTime * 1.25f) * swayAmount;
        var counterSway = Mathf.Sin(idleTime * 1.25f + Mathf.PI * 0.55f) * swayAmount;
        var headBob = Mathf.Sin(idleTime * 1.8f + 0.4f) * breathingAmount;

        hipsOffset *= Quaternion.Euler(0f, sway * 1.2f, -sway * 1.6f);
        spineOffset *= Quaternion.Euler(breath * 1.4f, sway * 0.8f, sway * 1.5f);
        chestOffset *= Quaternion.Euler(breath * 2.2f, counterSway * 1.1f, -sway * 1.2f);
        headOffset *= Quaternion.Euler(headBob * 1.0f, counterSway * 1.8f, -sway * 1.5f);
        upperArmOffset *= Quaternion.Euler(breath * 0.7f, 0f, sway * 1.1f);
        lowerArmOffset *= Quaternion.Euler(0f, 0f, Mathf.Sin(idleTime * 1.6f) * 1.6f);
        handOffset *= Quaternion.Euler(0f, Mathf.Sin(idleTime * 1.9f) * 2.0f, 0f);

        var gestureStrength = GetGestureStrength();
        switch (idleGesture)
        {
            case IdleGesture.HeadTilt:
                headOffset *= Quaternion.Euler(-5f * gestureStrength, 8f * gestureStrength, 10f * gestureStrength);
                chestOffset *= Quaternion.Euler(1.5f * gestureStrength, -3f * gestureStrength, -3f * gestureStrength);
                break;
            case IdleGesture.MiniNod:
                headOffset *= Quaternion.Euler(Mathf.Sin(gestureClock * 9f) * 7f * gestureStrength, 0f, 0f);
                break;
            case IdleGesture.HandFlutter:
                upperArmOffset *= Quaternion.Euler(-4f * gestureStrength, 0f, -10f * gestureStrength);
                lowerArmOffset *= Quaternion.Euler(-12f * gestureStrength, Mathf.Sin(gestureClock * 12f) * 8f * gestureStrength, 0f);
                handOffset *= Quaternion.Euler(0f, Mathf.Sin(gestureClock * 16f) * 12f * gestureStrength, 0f);
                break;
        }
    }

    private float GetGestureStrength()
    {
        if (idleGesture == IdleGesture.None || currentGestureDuration <= 0f)
        {
            return 0f;
        }

        var normalized = Mathf.Clamp01(gestureClock / currentGestureDuration);
        return Mathf.Sin(normalized * Mathf.PI);
    }

    private void ApplyWaveOffsets(ref Quaternion upperArmOffset, ref Quaternion lowerArmOffset, ref Quaternion handOffset)
    {
        var wave = Mathf.Sin(actionTime * 8f) * 18f;
        upperArmOffset *= Quaternion.Euler(-18f, 0f, -72f);
        lowerArmOffset *= Quaternion.Euler(-82f, wave, 0f);
        handOffset *= Quaternion.Euler(0f, wave * 1.4f, 0f);
    }

    private void ApplyNodOffsets(ref Quaternion headOffset)
    {
        var nod = Mathf.Sin(actionTime * 6f) * 13f;
        headOffset *= Quaternion.Euler(nod, 0f, 0f);
    }

    private void ApplyBowOffsets(ref Quaternion spineOffset, ref Quaternion chestOffset, ref Quaternion headOffset)
    {
        var amount = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(actionTime * 0.65f, 1f));
        spineOffset *= Quaternion.Euler(18f * amount, 0f, 0f);
        chestOffset *= Quaternion.Euler(10f * amount, 0f, 0f);
        headOffset *= Quaternion.Euler(-8f * amount, 0f, 0f);
    }

    private void ApplyRotation(Transform bone, Quaternion offset)
    {
        if (bone == null || !restRotations.TryGetValue(bone, out var restRotation))
        {
            return;
        }

        var target = restRotation * offset;
        bone.localRotation = Quaternion.Slerp(bone.localRotation, target, Time.deltaTime * actionBlendSpeed);
    }
}
