using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CourseProjectSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/CourseDesignScene.unity";
    private const string CharacterPath = "Assets/Models/Yaoguang/Yaoguang.fbx";

    [MenuItem("Tools/Course Design/Build Demo Scene")]
    public static void BuildDemoScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "CourseDesignScene";

        var characterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPath);
        if (characterPrefab == null)
        {
            Debug.LogError($"Character model was not found at {CharacterPath}.");
            return;
        }

        var character = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab, scene);
        character.name = "Yaoguang Course Character";
        character.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
        character.transform.localScale = Vector3.one;

        EnsureComponent<AudioSource>(character).playOnAwake = false;
        EnsureComponent<YaoguangFaceController>(character);
        EnsureComponent<YaoguangLipSyncDriver>(character);
        EnsureComponent<YaoguangExpressionController>(character);
        EnsureComponent<YaoguangProceduralActionController>(character).BindCharacterRoot(character.transform);
        EnsureComponent<YaoguangVoiceCommandController>(character);
        EnsureComponent<ConvaiVoiceBridge>(character);
        EnsureComponent<YaoguangSpeechPerformanceController>(character);

        CreateMainCamera();
        CreateFaceCamera();
        CreateLighting();
        CreateGround();
        var runtime = new GameObject("Course Runtime");
        runtime.AddComponent<CourseRenderQualityBootstrap>();
        runtime.AddComponent<CourseCameraViewController>();
        runtime.AddComponent<CourseDemoUI>();
        runtime.AddComponent<YaoguangConversationLogUI>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Course design demo scene was generated at {ScenePath}.");
    }

    private static T EnsureComponent<T>(GameObject target) where T : Component
    {
        return target.GetComponent<T>() ?? target.AddComponent<T>();
    }

    private static void CreateMainCamera()
    {
        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 1.28f, -4.35f), Quaternion.identity);

        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.fieldOfView = 32f;
        camera.nearClipPlane = 0.05f;
        camera.farClipPlane = 100f;
        camera.depth = 0f;
        cameraObject.AddComponent<AudioListener>();
    }

    private static void CreateFaceCamera()
    {
        var cameraObject = new GameObject("Face Camera");
        cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 1.55f, -1.45f), Quaternion.identity);

        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.Depth;
        camera.backgroundColor = new Color(0.12f, 0.15f, 0.18f, 1f);
        camera.fieldOfView = 18f;
        camera.nearClipPlane = 0.03f;
        camera.farClipPlane = 20f;
        camera.depth = 1f;
        camera.rect = new Rect(0.71f, 0.64f, 0.27f, 0.32f);
    }

    private static void CreateLighting()
    {
        var keyLight = new GameObject("Key Light");
        keyLight.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
        var light = keyLight.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.15f;
        light.color = new Color(1f, 0.96f, 0.9f);

        var fillLight = new GameObject("Fill Light");
        fillLight.transform.SetPositionAndRotation(new Vector3(-2f, 2.2f, -3f), Quaternion.identity);
        var fill = fillLight.AddComponent<Light>();
        fill.type = LightType.Point;
        fill.intensity = 1.4f;
        fill.range = 8f;
        fill.color = new Color(0.55f, 0.72f, 1f);
    }

    private static void CreateGround()
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Simple Stage";
        ground.transform.position = new Vector3(0f, -0.02f, 0f);
        ground.transform.localScale = new Vector3(2.4f, 1f, 2.4f);

        var renderer = ground.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = new Material(Shader.Find("Standard"))
        {
            name = "Runtime Stage Material",
            color = new Color(0.18f, 0.19f, 0.21f)
        };
    }

    private static void AddSceneToBuildSettings(string path)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(existing => existing.path == path))
        {
            return;
        }

        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
