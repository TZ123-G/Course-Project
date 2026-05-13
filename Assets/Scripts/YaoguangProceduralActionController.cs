using System;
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

    private sealed class PoseBone
    {
        public Transform Transform;
        public Quaternion RestLocalRotation;
        public Quaternion BaseDelta = Quaternion.identity;
        public Quaternion WaveDelta = Quaternion.identity;
    }

    [Header("Rig")]
    [SerializeField] private Transform characterRoot;
    [SerializeField] private Animator animator;
    [SerializeField, Range(1f, 12f)] private float actionBlendSpeed = 7f;

    [Header("Natural Standing Pose")]
    [SerializeField, Range(0f, 1f)] private float naturalPoseWeight = 1f;
    [SerializeField, Range(0f, 1f)] private float armRelaxAmount = 0.92f;
    [SerializeField] private bool forceNaturalArmPose = true;

    [Header("Lively Idle")]
    [SerializeField] private bool enableLivelyIdle = true;
    [SerializeField, Range(0f, 2f)] private float breathingAmount = 1f;
    [SerializeField, Range(0f, 2f)] private float swayAmount = 1f;
    [SerializeField] private Vector2 idleGestureInterval = new Vector2(2.4f, 5.5f);
    [SerializeField] private Vector2 idleGestureDuration = new Vector2(0.9f, 1.8f);

    private readonly Dictionary<Transform, PoseBone> poseBones = new Dictionary<Transform, PoseBone>();
    private PoseBone hips;
    private PoseBone spine;
    private PoseBone chest;
    private PoseBone neck;
    private PoseBone head;
    private PoseBone leftShoulder;
    private PoseBone rightShoulder;
    private PoseBone leftUpperArm;
    private PoseBone rightUpperArm;
    private PoseBone leftLowerArm;
    private PoseBone rightLowerArm;
    private PoseBone leftHand;
    private PoseBone rightHand;

    private ActionState state;
    private IdleGesture idleGesture;
    private float actionTime;
    private float idleTime;
    private float gestureClock;
    private float currentGestureDuration;
    private float nextGestureTime;
    private bool hasAnyBones;

    private void Awake()
    {
        ResolveCharacterRoot();
        ResolveAnimator();
        CacheRigBones();
        BuildNaturalPose();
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
        if (string.IsNullOrWhiteSpace(actionId))
        {
            return;
        }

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

    public void BindCharacterRoot(Transform root)
    {
        characterRoot = root;
        animator = characterRoot != null ? characterRoot.GetComponentInChildren<Animator>() : animator;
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

    private void ResolveCharacterRoot()
    {
        if (characterRoot != null)
        {
            return;
        }

        var ownRenderer = GetComponentInChildren<SkinnedMeshRenderer>();
        if (ownRenderer != null)
        {
            characterRoot = ownRenderer.rootBone != null ? ownRenderer.rootBone.root : ownRenderer.transform.root;
            return;
        }

        var namedCharacter = GameObject.Find("Yaoguang") ?? GameObject.Find("Yaoguang Course Character");
        if (namedCharacter != null)
        {
            characterRoot = namedCharacter.transform;
            return;
        }

        var renderer = FindObjectOfType<SkinnedMeshRenderer>();
        if (renderer != null)
        {
            characterRoot = renderer.rootBone != null ? renderer.rootBone.root : renderer.transform.root;
        }
    }

    private void ResolveAnimator()
    {
        if (animator != null)
        {
            return;
        }

        if (characterRoot != null)
        {
            animator = characterRoot.GetComponentInChildren<Animator>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>() ?? FindObjectOfType<Animator>();
        }
    }

    private void CacheRigBones()
    {
        if (animator != null && animator.isHuman)
        {
            CacheHumanoidBones();
        }

        CacheNamedMmdBones();
        hasAnyBones = head != null || spine != null || rightUpperArm != null || leftUpperArm != null;

        if (!hasAnyBones)
        {
            Debug.LogWarning("Yaoguang action controller could not bind pose bones. Check the character root or imported rig.", this);
        }
    }

    private void CacheHumanoidBones()
    {
        hips = Register(animator.GetBoneTransform(HumanBodyBones.Hips));
        spine = Register(animator.GetBoneTransform(HumanBodyBones.Spine));
        chest = Register(animator.GetBoneTransform(HumanBodyBones.Chest));
        neck = Register(animator.GetBoneTransform(HumanBodyBones.Neck));
        head = Register(animator.GetBoneTransform(HumanBodyBones.Head));
        leftShoulder = Register(animator.GetBoneTransform(HumanBodyBones.LeftShoulder));
        rightShoulder = Register(animator.GetBoneTransform(HumanBodyBones.RightShoulder));
        leftUpperArm = Register(animator.GetBoneTransform(HumanBodyBones.LeftUpperArm));
        rightUpperArm = Register(animator.GetBoneTransform(HumanBodyBones.RightUpperArm));
        leftLowerArm = Register(animator.GetBoneTransform(HumanBodyBones.LeftLowerArm));
        rightLowerArm = Register(animator.GetBoneTransform(HumanBodyBones.RightLowerArm));
        leftHand = Register(animator.GetBoneTransform(HumanBodyBones.LeftHand));
        rightHand = Register(animator.GetBoneTransform(HumanBodyBones.RightHand));
    }

    private void CacheNamedMmdBones()
    {
        var root = characterRoot != null ? characterRoot : transform;
        var transforms = root.GetComponentsInChildren<Transform>(true);

        hips = hips ?? Register(FindByName(transforms, "\u30bb\u30f3\u30bf\u30fc"));
        spine = spine ?? Register(FindByName(transforms, "\u4e0a\u534a\u8eab"));
        chest = chest ?? Register(FindByName(transforms, "\u4e0a\u534a\u8eab2", "\u4e0a\u534a\u8eab1"));
        neck = neck ?? Register(FindByName(transforms, "\u9996"));
        head = head ?? Register(FindByName(transforms, "\u982d"));

        leftShoulder = leftShoulder ?? Register(FindByName(transforms, "\u80a9.L", "\u80a9C.L", "\u80a9P.L"));
        rightShoulder = rightShoulder ?? Register(FindByName(transforms, "\u80a9.R", "\u80a9C.R", "\u80a9P.R"));
        leftUpperArm = leftUpperArm ?? Register(FindByName(transforms, "\u8155.L"));
        rightUpperArm = rightUpperArm ?? Register(FindByName(transforms, "\u8155.R"));
        leftLowerArm = leftLowerArm ?? Register(FindByName(transforms, "\u3072\u3058.L"));
        rightLowerArm = rightLowerArm ?? Register(FindByName(transforms, "\u3072\u3058.R"));
        leftHand = leftHand ?? Register(FindByName(transforms, "\u624b\u9996.L"));
        rightHand = rightHand ?? Register(FindByName(transforms, "\u624b\u9996.R"));
    }

    private static Transform FindByName(IEnumerable<Transform> transforms, params string[] names)
    {
        foreach (var wantedName in names)
        {
            foreach (var item in transforms)
            {
                if (item.name.Equals(wantedName, StringComparison.Ordinal))
                {
                    return item;
                }
            }
        }

        foreach (var wantedName in names)
        {
            foreach (var item in transforms)
            {
                if (item.name.EndsWith(wantedName, StringComparison.Ordinal))
                {
                    return item;
                }
            }
        }

        return null;
    }

    private PoseBone Register(Transform bone)
    {
        if (bone == null)
        {
            return null;
        }

        if (poseBones.TryGetValue(bone, out var existing))
        {
            return existing;
        }

        var poseBone = new PoseBone
        {
            Transform = bone,
            RestLocalRotation = bone.localRotation
        };

        poseBones.Add(bone, poseBone);
        return poseBone;
    }

    private void BuildNaturalPose()
    {
        if (!forceNaturalArmPose)
        {
            return;
        }

        ApplyBaseAim(leftUpperArm, leftLowerArm, new Vector3(-0.28f, -0.96f, 0.05f));
        ApplyBaseAim(rightUpperArm, rightLowerArm, new Vector3(0.28f, -0.96f, 0.05f));
        ApplyBaseAim(leftLowerArm, leftHand, new Vector3(-0.12f, -0.98f, -0.12f));
        ApplyBaseAim(rightLowerArm, rightHand, new Vector3(0.12f, -0.98f, -0.12f));

        ApplyWaveAim(rightUpperArm, rightLowerArm, new Vector3(0.75f, 0.28f, 0.06f));
        ApplyWaveAim(rightLowerArm, rightHand, new Vector3(0.2f, 0.98f, 0.05f));
    }

    private void ApplyBaseAim(PoseBone bone, PoseBone child, Vector3 targetDirectionInCharacterSpace)
    {
        if (bone == null || child == null)
        {
            return;
        }

        bone.BaseDelta = BuildAimDelta(bone.Transform, child.Transform, targetDirectionInCharacterSpace, armRelaxAmount);
    }

    private void ApplyWaveAim(PoseBone bone, PoseBone child, Vector3 targetDirectionInCharacterSpace)
    {
        if (bone == null || child == null)
        {
            return;
        }

        bone.WaveDelta = BuildAimDelta(bone.Transform, child.Transform, targetDirectionInCharacterSpace, 1f);
    }

    private Quaternion BuildAimDelta(Transform bone, Transform child, Vector3 targetDirectionInCharacterSpace, float amount)
    {
        if (bone.parent == null || characterRoot == null)
        {
            return Quaternion.identity;
        }

        var restDirection = child.position - bone.position;
        if (restDirection.sqrMagnitude <= 0.000001f)
        {
            return Quaternion.identity;
        }

        var parentRestDirection = bone.parent.InverseTransformDirection(restDirection.normalized);
        var worldTargetDirection = characterRoot.TransformDirection(targetDirectionInCharacterSpace.normalized);
        var parentTargetDirection = bone.parent.InverseTransformDirection(worldTargetDirection).normalized;
        var fullDelta = Quaternion.FromToRotation(parentRestDirection, parentTargetDirection);
        return Quaternion.Slerp(Quaternion.identity, fullDelta, Mathf.Clamp01(amount));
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
                idleGesture = (IdleGesture)UnityEngine.Random.Range(1, 4);
                currentGestureDuration = UnityEngine.Random.Range(idleGestureDuration.x, idleGestureDuration.y);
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
        nextGestureTime = UnityEngine.Random.Range(idleGestureInterval.x, idleGestureInterval.y);
    }

    private void ApplyPose()
    {
        if (!hasAnyBones)
        {
            return;
        }

        var hipsOffset = Quaternion.identity;
        var spineOffset = Quaternion.identity;
        var chestOffset = Quaternion.identity;
        var neckOffset = Quaternion.identity;
        var headOffset = Quaternion.identity;
        var leftShoulderOffset = Quaternion.identity;
        var rightShoulderOffset = Quaternion.identity;
        var leftUpperArmOffset = Quaternion.identity;
        var rightUpperArmOffset = Quaternion.identity;
        var leftLowerArmOffset = Quaternion.identity;
        var rightLowerArmOffset = Quaternion.identity;
        var leftHandOffset = Quaternion.identity;
        var rightHandOffset = Quaternion.identity;

        if (enableLivelyIdle)
        {
            ApplyIdleOffsets(
                ref hipsOffset,
                ref spineOffset,
                ref chestOffset,
                ref neckOffset,
                ref headOffset,
                ref leftShoulderOffset,
                ref rightShoulderOffset,
                ref leftUpperArmOffset,
                ref rightUpperArmOffset,
                ref leftLowerArmOffset,
                ref rightLowerArmOffset,
                ref leftHandOffset,
                ref rightHandOffset);
        }

        var rightUpperBase = rightUpperArm != null ? rightUpperArm.BaseDelta : Quaternion.identity;
        var rightLowerBase = rightLowerArm != null ? rightLowerArm.BaseDelta : Quaternion.identity;

        switch (state)
        {
            case ActionState.Wave:
                ApplyWaveOffsets(
                    ref chestOffset,
                    ref headOffset,
                    ref rightUpperArmOffset,
                    ref rightLowerArmOffset,
                    ref rightHandOffset,
                    ref rightUpperBase,
                    ref rightLowerBase);
                break;
            case ActionState.Nod:
                ApplyNodOffsets(ref neckOffset, ref headOffset);
                break;
            case ActionState.Bow:
                ApplyBowOffsets(ref spineOffset, ref chestOffset, ref neckOffset, ref headOffset);
                break;
        }

        ApplyRotation(hips, hips != null ? hips.BaseDelta : Quaternion.identity, hipsOffset);
        ApplyRotation(spine, spine != null ? spine.BaseDelta : Quaternion.identity, spineOffset);
        ApplyRotation(chest, chest != null ? chest.BaseDelta : Quaternion.identity, chestOffset);
        ApplyRotation(neck, neck != null ? neck.BaseDelta : Quaternion.identity, neckOffset);
        ApplyRotation(head, head != null ? head.BaseDelta : Quaternion.identity, headOffset);
        ApplyRotation(leftShoulder, leftShoulder != null ? leftShoulder.BaseDelta : Quaternion.identity, leftShoulderOffset);
        ApplyRotation(rightShoulder, rightShoulder != null ? rightShoulder.BaseDelta : Quaternion.identity, rightShoulderOffset);
        ApplyRotation(leftUpperArm, leftUpperArm != null ? leftUpperArm.BaseDelta : Quaternion.identity, leftUpperArmOffset);
        ApplyRotation(rightUpperArm, rightUpperBase, rightUpperArmOffset);
        ApplyRotation(leftLowerArm, leftLowerArm != null ? leftLowerArm.BaseDelta : Quaternion.identity, leftLowerArmOffset);
        ApplyRotation(rightLowerArm, rightLowerBase, rightLowerArmOffset);
        ApplyRotation(leftHand, leftHand != null ? leftHand.BaseDelta : Quaternion.identity, leftHandOffset);
        ApplyRotation(rightHand, rightHand != null ? rightHand.BaseDelta : Quaternion.identity, rightHandOffset);
    }

    private void ApplyIdleOffsets(
        ref Quaternion hipsOffset,
        ref Quaternion spineOffset,
        ref Quaternion chestOffset,
        ref Quaternion neckOffset,
        ref Quaternion headOffset,
        ref Quaternion leftShoulderOffset,
        ref Quaternion rightShoulderOffset,
        ref Quaternion leftUpperArmOffset,
        ref Quaternion rightUpperArmOffset,
        ref Quaternion leftLowerArmOffset,
        ref Quaternion rightLowerArmOffset,
        ref Quaternion leftHandOffset,
        ref Quaternion rightHandOffset)
    {
        var breath = Mathf.Sin(idleTime * 2.1f) * breathingAmount;
        var sway = Mathf.Sin(idleTime * 1.25f) * swayAmount;
        var counterSway = Mathf.Sin(idleTime * 1.25f + Mathf.PI * 0.55f) * swayAmount;
        var headBob = Mathf.Sin(idleTime * 1.8f + 0.4f) * breathingAmount;

        hipsOffset *= Quaternion.Euler(0f, sway * 1.0f, -sway * 1.3f);
        spineOffset *= Quaternion.Euler(breath * 1.1f, sway * 0.6f, sway * 1.2f);
        chestOffset *= Quaternion.Euler(breath * 1.8f, counterSway * 0.9f, -sway * 1.0f);
        neckOffset *= Quaternion.Euler(headBob * 0.6f, counterSway * 0.9f, -sway * 0.8f);
        headOffset *= Quaternion.Euler(headBob * 0.8f, counterSway * 1.4f, -sway * 1.2f);
        leftShoulderOffset *= Quaternion.Euler(breath * 0.5f, 0f, -sway * 0.4f);
        rightShoulderOffset *= Quaternion.Euler(breath * 0.5f, 0f, sway * 0.4f);
        leftUpperArmOffset *= Quaternion.Euler(breath * 0.35f, 0f, -sway * 0.45f);
        rightUpperArmOffset *= Quaternion.Euler(breath * 0.35f, 0f, sway * 0.45f);
        leftLowerArmOffset *= Quaternion.Euler(0f, 0f, Mathf.Sin(idleTime * 1.6f + 0.5f) * 0.9f);
        rightLowerArmOffset *= Quaternion.Euler(0f, 0f, Mathf.Sin(idleTime * 1.6f) * 0.9f);
        leftHandOffset *= Quaternion.Euler(0f, Mathf.Sin(idleTime * 1.9f + 0.2f) * 1.4f, 0f);
        rightHandOffset *= Quaternion.Euler(0f, Mathf.Sin(idleTime * 1.9f) * 1.4f, 0f);

        var gestureStrength = GetGestureStrength();
        switch (idleGesture)
        {
            case IdleGesture.HeadTilt:
                headOffset *= Quaternion.Euler(-4.5f * gestureStrength, 7f * gestureStrength, 9f * gestureStrength);
                neckOffset *= Quaternion.Euler(-1.5f * gestureStrength, 2f * gestureStrength, 3f * gestureStrength);
                chestOffset *= Quaternion.Euler(1.2f * gestureStrength, -2.5f * gestureStrength, -2.5f * gestureStrength);
                break;
            case IdleGesture.MiniNod:
                headOffset *= Quaternion.Euler(Mathf.Sin(gestureClock * 9f) * 6f * gestureStrength, 0f, 0f);
                break;
            case IdleGesture.HandFlutter:
                rightUpperArmOffset *= Quaternion.Euler(-2.5f * gestureStrength, 0f, -5f * gestureStrength);
                rightLowerArmOffset *= Quaternion.Euler(-7f * gestureStrength, Mathf.Sin(gestureClock * 12f) * 5f * gestureStrength, 0f);
                rightHandOffset *= Quaternion.Euler(0f, Mathf.Sin(gestureClock * 16f) * 9f * gestureStrength, 0f);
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

    private void ApplyWaveOffsets(
        ref Quaternion chestOffset,
        ref Quaternion headOffset,
        ref Quaternion upperArmOffset,
        ref Quaternion lowerArmOffset,
        ref Quaternion handOffset,
        ref Quaternion upperArmBase,
        ref Quaternion lowerArmBase)
    {
        var lift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(actionTime * 3.2f));
        var wave = Mathf.Sin(actionTime * 8f) * 18f * lift;

        if (rightUpperArm != null)
        {
            upperArmBase = Quaternion.Slerp(rightUpperArm.BaseDelta, rightUpperArm.WaveDelta, lift);
        }

        if (rightLowerArm != null)
        {
            lowerArmBase = Quaternion.Slerp(rightLowerArm.BaseDelta, rightLowerArm.WaveDelta, lift);
        }

        chestOffset *= Quaternion.Euler(0f, -3f * lift, -2f * lift);
        headOffset *= Quaternion.Euler(0f, -5f * lift, 2f * lift);
        upperArmOffset *= Quaternion.Euler(0f, 0f, Mathf.Sin(actionTime * 4f) * 4f * lift);
        lowerArmOffset *= Quaternion.Euler(0f, wave, 0f);
        handOffset *= Quaternion.Euler(0f, wave * 1.4f, 0f);
    }

    private void ApplyNodOffsets(ref Quaternion neckOffset, ref Quaternion headOffset)
    {
        var nod = Mathf.Sin(actionTime * 6f) * 10f;
        neckOffset *= Quaternion.Euler(nod * 0.35f, 0f, 0f);
        headOffset *= Quaternion.Euler(nod, 0f, 0f);
    }

    private void ApplyBowOffsets(ref Quaternion spineOffset, ref Quaternion chestOffset, ref Quaternion neckOffset, ref Quaternion headOffset)
    {
        var amount = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(actionTime * 0.65f, 1f));
        spineOffset *= Quaternion.Euler(14f * amount, 0f, 0f);
        chestOffset *= Quaternion.Euler(10f * amount, 0f, 0f);
        neckOffset *= Quaternion.Euler(-3f * amount, 0f, 0f);
        headOffset *= Quaternion.Euler(-8f * amount, 0f, 0f);
    }

    private void ApplyRotation(PoseBone bone, Quaternion baseDelta, Quaternion overlayOffset)
    {
        if (bone == null || bone.Transform == null)
        {
            return;
        }

        var weightedBase = Quaternion.Slerp(Quaternion.identity, baseDelta, naturalPoseWeight);
        var target = weightedBase * bone.RestLocalRotation * overlayOffset;
        bone.Transform.localRotation = Quaternion.Slerp(bone.Transform.localRotation, target, Time.deltaTime * actionBlendSpeed);
    }
}
