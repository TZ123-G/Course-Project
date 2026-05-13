using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class YaoguangMaterialSetup
{
    private const string Root = "Assets/Models/Yaoguang";
    private const string ModelPath = Root + "/Yaoguang.fbx";
    private const string MaterialFolder = Root + "/Materials";

    [MenuItem("Tools/Yaoguang/Remap Existing Materials")]
    public static void RemapExistingMaterials()
    {
        var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
        if (importer == null)
        {
            Debug.LogWarning($"Yaoguang FBX importer was not found at {ModelPath}.");
            return;
        }

        var materials = LoadMaterials();
        if (materials.Count == 0)
        {
            Debug.LogWarning($"No Yaoguang materials were found in {MaterialFolder}.");
            return;
        }

        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
        importer.materialSearch = ModelImporterMaterialSearch.Local;

        foreach (var pair in materials)
        {
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
        }

        EditorUtility.SetDirty(importer);
        importer.SaveAndReimport();
        AssetDatabase.SaveAssets();
        Debug.Log($"Remapped {materials.Count} Yaoguang materials.");
    }

    [MenuItem("Tools/Yaoguang/Configure Texture Imports")]
    public static void ConfigureTextureImports()
    {
        var textureGuids = AssetDatabase.FindAssets("t:Texture", new[] { Root });
        var changedCount = 0;

        foreach (var guid in textureGuids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                continue;
            }

            var changed = false;
            if (importer.textureType != TextureImporterType.Default)
            {
                importer.textureType = TextureImporterType.Default;
                changed = true;
            }

            if (!importer.sRGBTexture)
            {
                importer.sRGBTexture = true;
                changed = true;
            }

            if (Path.GetFileNameWithoutExtension(path).Contains("bq") && !importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            if (!changed)
            {
                continue;
            }

            importer.SaveAndReimport();
            changedCount++;
        }

        Debug.Log($"Configured {changedCount} Yaoguang texture import settings.");
    }

    private static Dictionary<string, Material> LoadMaterials()
    {
        var materials = new Dictionary<string, Material>();
        var guids = AssetDatabase.FindAssets("t:Material", new[] { MaterialFolder });

        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                continue;
            }

            materials[material.name] = material;
            materials[Path.GetFileNameWithoutExtension(path)] = material;
        }

        return materials;
    }
}
