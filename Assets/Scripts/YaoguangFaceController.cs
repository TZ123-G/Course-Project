using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class YaoguangFaceController : MonoBehaviour
{
    private const float MaxWeight = 100f;

    [SerializeField] private Transform rendererRoot;
    [SerializeField] private bool logAvailableBlendShapes;

    private readonly Dictionary<string, BlendShapeBinding> bindings = new Dictionary<string, BlendShapeBinding>();
    private readonly Dictionary<string, float> lipWeights = new Dictionary<string, float>();
    private readonly Dictionary<string, float> expressionWeights = new Dictionary<string, float>();
    private readonly Dictionary<string, float> blinkWeights = new Dictionary<string, float>();

    public IReadOnlyDictionary<string, BlendShapeBinding> Bindings => bindings;

    private void Awake()
    {
        RebuildBindings();
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            RebuildBindings();
        }
    }

    public void RebuildBindings()
    {
        bindings.Clear();
        var root = rendererRoot != null ? rendererRoot : transform;
        var renderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if (renderers.Length == 0)
        {
            renderers = FindObjectsOfType<SkinnedMeshRenderer>(true);
        }

        foreach (var skinnedMeshRenderer in renderers)
        {
            var mesh = skinnedMeshRenderer.sharedMesh;
            if (mesh == null)
            {
                continue;
            }

            for (var i = 0; i < mesh.blendShapeCount; i++)
            {
                var shapeName = mesh.GetBlendShapeName(i);
                if (!bindings.ContainsKey(shapeName))
                {
                    bindings.Add(shapeName, new BlendShapeBinding(skinnedMeshRenderer, i));
                }
            }
        }

        if (logAvailableBlendShapes && bindings.Count > 0)
        {
            Debug.Log($"Yaoguang blend shapes: {string.Join(", ", bindings.Keys)}", this);
        }
    }

    public bool HasShape(string shapeName)
    {
        EnsureBindings();
        return bindings.ContainsKey(shapeName);
    }

    public string FindFirstAvailable(params string[] candidates)
    {
        EnsureBindings();

        foreach (var candidate in candidates)
        {
            if (bindings.ContainsKey(candidate))
            {
                return candidate;
            }
        }

        foreach (var candidate in candidates)
        {
            foreach (var availableName in bindings.Keys)
            {
                if (availableName.IndexOf(candidate, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return availableName;
                }
            }
        }

        return string.Empty;
    }

    public void SetLipWeight(string shapeName, float weight)
    {
        SetLayerWeight(lipWeights, shapeName, weight);
    }

    public void SetExpressionWeight(string shapeName, float weight)
    {
        SetLayerWeight(expressionWeights, shapeName, weight);
    }

    public void SetBlinkWeight(string shapeName, float weight)
    {
        SetLayerWeight(blinkWeights, shapeName, weight);
    }

    public void ClearLipWeights()
    {
        lipWeights.Clear();
    }

    public void ClearExpressionWeights()
    {
        expressionWeights.Clear();
    }

    public void ClearBlinkWeights()
    {
        blinkWeights.Clear();
    }

    public void Apply()
    {
        EnsureBindings();

        foreach (var pair in bindings)
        {
            var targetWeight = 0f;
            targetWeight = Mathf.Max(targetWeight, GetLayerWeight(expressionWeights, pair.Key));
            targetWeight = Mathf.Max(targetWeight, GetLayerWeight(lipWeights, pair.Key));
            targetWeight = Mathf.Max(targetWeight, GetLayerWeight(blinkWeights, pair.Key));
            pair.Value.Renderer.SetBlendShapeWeight(pair.Value.Index, Mathf.Clamp(targetWeight, 0f, MaxWeight));
        }
    }

    public void ResetFace()
    {
        lipWeights.Clear();
        expressionWeights.Clear();
        blinkWeights.Clear();
        Apply();
    }

    private void EnsureBindings()
    {
        if (bindings.Count == 0)
        {
            RebuildBindings();
        }
    }

    private static void SetLayerWeight(IDictionary<string, float> layer, string shapeName, float weight)
    {
        if (string.IsNullOrWhiteSpace(shapeName))
        {
            return;
        }

        layer[shapeName] = Mathf.Clamp(weight, 0f, MaxWeight);
    }

    private static float GetLayerWeight(IReadOnlyDictionary<string, float> layer, string shapeName)
    {
        return layer.TryGetValue(shapeName, out var weight) ? weight : 0f;
    }

    public readonly struct BlendShapeBinding
    {
        public BlendShapeBinding(SkinnedMeshRenderer renderer, int index)
        {
            Renderer = renderer;
            Index = index;
        }

        public SkinnedMeshRenderer Renderer { get; }
        public int Index { get; }
    }
}
