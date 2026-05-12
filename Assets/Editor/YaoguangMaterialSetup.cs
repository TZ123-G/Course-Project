using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class YaoguangMaterialSetup
{
    private const string Root = "Assets/Models/Yaoguang";
    private const string ModelPath = Root + "/Yaoguang.fbx";
    private const string MaterialFolder = Root + "/Materials";
    private const string StandardBackupFolder = Root + "/Materials_StandardBackup";

    private static readonly Dictionary<string, string> MaterialTextures = new()
    {
        { "顏", "颜.png" },
        { "顏+", "颜赤.tga" },
        { "眉睫", "颜.png" },
        { "口", "颜.png" },
        { "舌", "颜.png" },
        { "齒", "颜.png" },
        { "白目", "颜.png" },
        { "目", "颜.png" },
        { "目光", "颜.png" },
        { "衣1", "衣.png" },
        { "衣2", "衣.png" },
        { "裙银饰", "衣.png" },
        { "裙擺", "衣.png" },
        { "裙擺+", "衣.png" },
        { "衣1+", "衣.png" },
        { "毛肩", "衣2.png" },
        { "腿金飾", "衣2.png" },
        { "手", "衣.png" },
        { "肌", "衣.png" },
        { "肌2", "衣.png" },
        { "足", "衣2.png" },
        { "足1", "衣2.png" },
        { "足2", "衣2.png" },
        { "腕", "衣.png" },
        { "內著+", "衣2N.png" },
        { "披肩帶+", "衣N.png" },
        { "手银饰+", "衣N.png" },
        { "手套+", "衣N.png" },
        { "上衣边+", "衣N.png" },
        { "足金屬+", "衣2N.png" },
        { "腕银饰", "衣.png" },
        { "鞋", "衣2.png" },
        { "髪", "髪.png" },
        { "腕金屬", "衣.png" },
        { "辮金飾", "衣2.png" },
        { "項鏈", "衣2.png" },
        { "耳環", "衣2.png" },
        { "耳環流苏", "衣2.png" },
        { "裙擺金屬", "衣2.png" },
        { "指甲", "衣.png" },
        { "手银饰2", "衣.png" },
        { "髪羽", "衣.png" },
        { "髪羽+", "衣.png" },
        { "biaoq", "bq.png" },
        { "目影", "黑.jpg" },
        { "羽", "武器.png" },
    };

    private static readonly HashSet<string> CutoutMaterials = new()
    {
        "眉睫",
        "目光",
        "髪",
        "髪羽",
        "髪羽+",
        "biaoq",
        "目影",
        "耳環流苏",
        "羽",
    };

    private static readonly HashSet<string> FaceMaterials = new()
    {
        "顏",
        "顏+",
        "眉睫",
        "口",
        "舌",
        "齒",
        "白目",
        "目",
        "目光",
        "目影",
    };

    private static readonly HashSet<string> SkinMaterials = new()
    {
        "手",
        "肌",
        "肌2",
        "腕",
        "足",
        "足1",
        "足2",
    };

    private static readonly HashSet<string> HairMaterials = new()
    {
        "髪",
        "髪羽",
        "髪羽+",
        "羽",
    };

    private static readonly HashSet<string> EmissiveMaterials = new()
    {
        "目光",
        "biaoq",
    };

    private static readonly HashSet<string> MetalMaterials = new()
    {
        "裙银饰",
        "腿金飾",
        "手银饰+",
        "足金屬+",
        "腕银饰",
        "腕金屬",
        "辮金飾",
        "項鏈",
        "耳環",
        "裙擺金屬",
        "手银饰2",
    };

    [InitializeOnLoadMethod]
    private static void AutoSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (File.Exists(ModelPath) && IsMaterialSetMissing())
            {
                SetupMaterialsAndRemap();
            }
        };
    }

    [MenuItem("Tools/Yaoguang/Setup Materials And Remap")]
    public static void SetupMaterialsAndRemap()
    {
        if (!Directory.Exists(MaterialFolder))
        {
            Directory.CreateDirectory(MaterialFolder);
        }

        ConfigureTextureImports();
        AssetDatabase.Refresh();

        var materials = CreateOrUpdateMaterials();
        RemapModelMaterials(materials);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Yaoguang materials created and remapped.");
    }

    [MenuItem("Tools/Yaoguang/Setup UTS Materials")]
    public static void SetupUnityToonShaderMaterials()
    {
        var toonShader = Shader.Find("Toon") ?? Shader.Find("Toon/Toon");
        if (toonShader == null)
        {
            Debug.LogError("Unity Toon Shader was not found. Install com.unity.toonshader before running this setup.");
            return;
        }

        if (!Directory.Exists(MaterialFolder))
        {
            Directory.CreateDirectory(MaterialFolder);
        }

        ConfigureTextureImports();
        AssetDatabase.Refresh();

        var materials = CreateOrUpdateMaterials();
        BackupStandardMaterials(materials);

        var metalMatCap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/SP0d_20190820_005614.bmp");
        var softMatCap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/2.bmp");

        foreach (var pair in materials)
        {
            ConfigureUnityToonMaterial(pair.Value, pair.Key, toonShader, metalMatCap, softMatCap);
            EditorUtility.SetDirty(pair.Value);
        }

        RemapModelMaterials(materials);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Yaoguang UTS materials created and remapped.");
    }

    private static void ConfigureTextureImports()
    {
        foreach (var textureName in new HashSet<string>(MaterialTextures.Values))
        {
            var texturePath = $"{Root}/{textureName}";
            var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"Yaoguang texture not found or not imported yet: {texturePath}");
                continue;
            }

            var changed = false;
            if (importer.textureType != TextureImporterType.Default)
            {
                importer.textureType = TextureImporterType.Default;
                changed = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            if (!importer.sRGBTexture)
            {
                importer.sRGBTexture = true;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }
    }

    private static Dictionary<string, Material> CreateOrUpdateMaterials()
    {
        var materials = new Dictionary<string, Material>();

        foreach (var pair in MaterialTextures)
        {
            var materialName = pair.Key;
            var texturePath = $"{Root}/{pair.Value}";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null)
            {
                Debug.LogWarning($"Cannot create Yaoguang material '{materialName}' because texture is missing: {texturePath}");
                continue;
            }

            var materialPath = $"{MaterialFolder}/{SanitizeAssetName(materialName)}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            else if (material.shader == null || material.shader.name != "Standard")
            {
                material.shader = Shader.Find("Standard");
            }

            material.name = materialName;
            material.SetTexture("_MainTex", texture);
            material.SetColor("_Color", Color.white);

            if (CutoutMaterials.Contains(materialName))
            {
                ConfigureCutout(material);
            }
            else
            {
                ConfigureOpaque(material);
            }

            EditorUtility.SetDirty(material);
            materials[materialName] = material;
        }

        return materials;
    }

    private static void RemapModelMaterials(Dictionary<string, Material> materials)
    {
        var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
        if (importer == null)
        {
            Debug.LogWarning($"Yaoguang FBX importer not found: {ModelPath}");
            return;
        }

        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
        importer.materialSearch = ModelImporterMaterialSearch.Local;

        foreach (var pair in materials)
        {
            var identifier = new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key);
            importer.AddRemap(identifier, pair.Value);
        }

        EditorUtility.SetDirty(importer);
        importer.SaveAndReimport();
    }

    private static void ConfigureOpaque(Material material)
    {
        material.SetOverrideTag("RenderType", string.Empty);
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
        material.SetInt("_ZWrite", 1);
        material.DisableKeyword("_ALPHATEST_ON");
        material.DisableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = -1;
    }

    private static void ConfigureCutout(Material material)
    {
        material.SetOverrideTag("RenderType", "TransparentCutout");
        material.SetFloat("_Mode", 1f);
        material.SetFloat("_Cutoff", 0.35f);
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
        material.SetInt("_ZWrite", 1);
        material.EnableKeyword("_ALPHATEST_ON");
        material.DisableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
    }

    private static void BackupStandardMaterials(Dictionary<string, Material> materials)
    {
        if (!Directory.Exists(StandardBackupFolder))
        {
            Directory.CreateDirectory(StandardBackupFolder);
            AssetDatabase.Refresh();
        }

        foreach (var materialName in materials.Keys)
        {
            var assetName = SanitizeAssetName(materialName);
            var source = $"{MaterialFolder}/{assetName}.mat";
            var destination = $"{StandardBackupFolder}/{assetName}.mat";
            if (!File.Exists(destination))
            {
                AssetDatabase.CopyAsset(source, destination);
            }
        }
    }

    private static void ConfigureUnityToonMaterial(
        Material material,
        string materialName,
        Shader toonShader,
        Texture2D metalMatCap,
        Texture2D softMatCap)
    {
        var baseTexture = material.GetTexture("_MainTex") as Texture2D;
        material.shader = toonShader;

        SetTextureIfHas(material, "_MainTex", baseTexture);
        SetTextureIfHas(material, "_BaseMap", baseTexture);
        SetTextureIfHas(material, "_1st_ShadeMap", baseTexture);
        SetTextureIfHas(material, "_2nd_ShadeMap", baseTexture);
        SetColorIfHas(material, "_Color", Color.white);
        SetColorIfHas(material, "_BaseColor", Color.white);

        ConfigureUnityToonClipping(material, CutoutMaterials.Contains(materialName));

        if (FaceMaterials.Contains(materialName))
        {
            ConfigureUnityToonLook(
                material,
                new Color(0.88f, 0.82f, 0.78f, 1f),
                new Color(0.62f, 0.54f, 0.52f, 1f),
                0.54f,
                0.12f,
                0.0f,
                new Color(0.20f, 0.16f, 0.16f, 1f));
            ConfigureUnityToonRim(material, false, Color.white, 0.0f);
            ConfigureUnityToonMatCap(material, false, null, Color.white);
            ConfigureUnityToonHighlight(material, false, Color.white, 0.0f);
        }
        else if (SkinMaterials.Contains(materialName))
        {
            ConfigureUnityToonLook(
                material,
                new Color(0.86f, 0.78f, 0.72f, 1f),
                new Color(0.58f, 0.48f, 0.45f, 1f),
                0.52f,
                0.10f,
                0.0012f,
                new Color(0.18f, 0.13f, 0.13f, 1f));
            ConfigureUnityToonRim(material, true, new Color(0.60f, 0.78f, 1.0f, 1f), 0.18f);
            ConfigureUnityToonMatCap(material, false, null, Color.white);
            ConfigureUnityToonHighlight(material, false, Color.white, 0.0f);
        }
        else if (HairMaterials.Contains(materialName))
        {
            ConfigureUnityToonLook(
                material,
                new Color(0.72f, 0.72f, 0.82f, 1f),
                new Color(0.42f, 0.42f, 0.55f, 1f),
                0.50f,
                0.045f,
                0.0030f,
                new Color(0.10f, 0.09f, 0.14f, 1f));
            ConfigureUnityToonRim(material, true, new Color(0.48f, 0.72f, 1.0f, 1f), 0.34f);
            ConfigureUnityToonMatCap(material, true, softMatCap, new Color(0.72f, 0.80f, 1.0f, 1f));
            ConfigureUnityToonHighlight(material, true, new Color(0.88f, 0.92f, 1.0f, 1f), 0.18f);
        }
        else if (MetalMaterials.Contains(materialName) || LooksMetallic(materialName))
        {
            ConfigureUnityToonLook(
                material,
                new Color(0.78f, 0.78f, 0.84f, 1f),
                new Color(0.42f, 0.40f, 0.48f, 1f),
                0.46f,
                0.035f,
                0.0022f,
                new Color(0.06f, 0.05f, 0.08f, 1f));
            ConfigureUnityToonRim(material, true, new Color(0.70f, 0.86f, 1.0f, 1f), 0.28f);
            ConfigureUnityToonMatCap(material, true, metalMatCap, Color.white);
            ConfigureUnityToonHighlight(material, true, new Color(1.0f, 0.96f, 0.82f, 1f), 0.38f);
        }
        else
        {
            ConfigureUnityToonLook(
                material,
                new Color(0.70f, 0.70f, 0.78f, 1f),
                new Color(0.38f, 0.38f, 0.48f, 1f),
                0.48f,
                0.04f,
                0.0020f,
                new Color(0.08f, 0.07f, 0.12f, 1f));
            ConfigureUnityToonRim(material, true, new Color(0.50f, 0.72f, 1.0f, 1f), 0.22f);
            ConfigureUnityToonMatCap(material, false, null, Color.white);
            ConfigureUnityToonHighlight(material, true, new Color(0.82f, 0.86f, 1.0f, 1f), 0.10f);
        }

        ConfigureUnityToonEmission(material, materialName, baseTexture);
    }

    private static void ConfigureUnityToonLook(
        Material material,
        Color firstShade,
        Color secondShade,
        float shadeStep,
        float shadeFeather,
        float outlineWidth,
        Color outlineColor)
    {
        SetFloatIfHas(material, "_BaseColor_Step", 0.55f);
        SetColorIfHas(material, "_1st_ShadeColor", firstShade);
        SetColorIfHas(material, "_2nd_ShadeColor", secondShade);
        SetFloatIfHas(material, "_Is_LightColor_1st_Shade", 0f);
        SetFloatIfHas(material, "_Is_LightColor_2nd_Shade", 0f);
        SetFloatIfHas(material, "_1st_ShadeColor_Step", shadeStep);
        SetFloatIfHas(material, "_1st_ShadeColor_Feather", shadeFeather);
        SetFloatIfHas(material, "_2nd_ShadeColor_Step", 0.18f);
        SetFloatIfHas(material, "_2nd_ShadeColor_Feather", 0.02f);
        SetFloatIfHas(material, "_Outline_Width", outlineWidth);
        SetColorIfHas(material, "_Outline_Color", outlineColor);
        SetFloatIfHas(material, "_Is_LightColor_Outline", 0f);
        SetFloatIfHas(material, "_OUTLINE", 0f);
        material.EnableKeyword("_OUTLINE_NML");
        material.DisableKeyword("_OUTLINE_POS");
    }

    private static void ConfigureUnityToonClipping(Material material, bool isCutout)
    {
        if (isCutout)
        {
            SetFloatIfHas(material, "_ClippingMode", 1f);
            SetFloatIfHas(material, "_Clipping_Level", 0.35f);
            SetFloatIfHas(material, "_Cutoff", 0.35f);
            material.EnableKeyword("_IS_CLIPPING_MODE");
            material.DisableKeyword("_IS_CLIPPING_OFF");
            material.DisableKeyword("_IS_CLIPPING_TRANSMODE");
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }
        else
        {
            SetFloatIfHas(material, "_ClippingMode", 0f);
            SetFloatIfHas(material, "_Clipping_Level", 0f);
            material.EnableKeyword("_IS_CLIPPING_OFF");
            material.DisableKeyword("_IS_CLIPPING_MODE");
            material.DisableKeyword("_IS_CLIPPING_TRANSMODE");
            material.SetOverrideTag("RenderType", string.Empty);
            material.renderQueue = -1;
        }

        SetFloatIfHas(material, "_CullMode", 2f);
        SetFloatIfHas(material, "_ZWriteMode", 1f);
        SetFloatIfHas(material, "_ZWrite", 1f);
        SetFloatIfHas(material, "_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
        SetFloatIfHas(material, "_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
    }

    private static void ConfigureUnityToonRim(Material material, bool enabled, Color color, float power)
    {
        SetFloatIfHas(material, "_RimLight", enabled ? 1f : 0f);
        SetColorIfHas(material, "_RimLightColor", color);
        SetFloatIfHas(material, "_Is_LightColor_RimLight", 0f);
        SetFloatIfHas(material, "_RimLight_Power", power);
        SetFloatIfHas(material, "_RimLight_InsideMask", enabled ? 0.45f : 1f);
        SetFloatIfHas(material, "_RimLight_FeatherOff", 0f);
    }

    private static void ConfigureUnityToonMatCap(Material material, bool enabled, Texture2D matCap, Color color)
    {
        SetFloatIfHas(material, "_MatCap", enabled ? 1f : 0f);
        SetTextureIfHas(material, "_MatCap_Sampler", matCap);
        SetColorIfHas(material, "_MatCapColor", color);
        SetFloatIfHas(material, "_Is_LightColor_MatCap", 0f);
        SetFloatIfHas(material, "_Tweak_MatcapMaskLevel", enabled ? 0.15f : 0f);
    }

    private static void ConfigureUnityToonHighlight(Material material, bool enabled, Color color, float power)
    {
        SetColorIfHas(material, "_HighColor", color);
        SetFloatIfHas(material, "_Is_LightColor_HighColor", 0f);
        SetFloatIfHas(material, "_HighColor_Power", enabled ? power : 0f);
    }

    private static void ConfigureUnityToonEmission(Material material, string materialName, Texture2D baseTexture)
    {
        var enabled = EmissiveMaterials.Contains(materialName);
        var emissionColor = materialName == "目光"
            ? new Color(0.38f, 0.58f, 1.0f, 1f)
            : new Color(0.18f, 0.30f, 0.55f, 1f);

        SetFloatIfHas(material, "_EMISSIVE", 0f);
        SetTextureIfHas(material, "_Emissive_Tex", enabled ? baseTexture : null);
        SetColorIfHas(material, "_Emissive_Color", enabled ? emissionColor : Color.black);
        SetColorIfHas(material, "_EmissionColor", enabled ? emissionColor : Color.black);

        if (enabled)
        {
            material.EnableKeyword("_EMISSIVE_SIMPLE");
        }
        else
        {
            material.DisableKeyword("_EMISSIVE_SIMPLE");
            material.DisableKeyword("_EMISSIVE_ANIMATION");
        }
    }

    private static bool LooksMetallic(string materialName)
    {
        return materialName.Contains("金")
            || materialName.Contains("银")
            || materialName.Contains("銀")
            || materialName.Contains("屬")
            || materialName.Contains("饰")
            || materialName.Contains("飾")
            || materialName.Contains("環")
            || materialName.Contains("鏈");
    }

    private static void SetTextureIfHas(Material material, string propertyName, Texture texture)
    {
        if (material.HasProperty(propertyName))
        {
            material.SetTexture(propertyName, texture);
        }
    }

    private static void SetColorIfHas(Material material, string propertyName, Color color)
    {
        if (material.HasProperty(propertyName))
        {
            material.SetColor(propertyName, color);
        }
    }

    private static void SetFloatIfHas(Material material, string propertyName, float value)
    {
        if (material.HasProperty(propertyName))
        {
            material.SetFloat(propertyName, value);
        }
    }

    private static string SanitizeAssetName(string name)
    {
        foreach (var invalidCharacter in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(invalidCharacter, '_');
        }

        return name;
    }

    private static bool IsMaterialSetMissing()
    {
        foreach (var materialName in MaterialTextures.Keys)
        {
            if (!File.Exists($"{MaterialFolder}/{SanitizeAssetName(materialName)}.mat"))
            {
                return true;
            }
        }

        return false;
    }
}
