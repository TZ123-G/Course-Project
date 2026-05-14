using System;
using System.Linq;
using System.Reflection;
using Convai.Scripts;
using Convai.Scripts.Utils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class ConvaiYaoguangSetupWindow : EditorWindow
{
    private const string CharacterName = "爻老板";

    private string characterId;
    private Vector2 scrollPosition;

    [MenuItem("Tools/Course Design/Convai Setup Helper")]
    public static void ShowWindow()
    {
        GetWindow<ConvaiYaoguangSetupWindow>("Convai Setup");
    }

    private void OnGUI()
    {
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        EditorGUILayout.LabelField("Convai Setup Helper", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "先导入兼容 Unity 2022.3 的 Convai SDK，并在 Convai 菜单里输入 API Key。这里不会保存 API Key，只负责把角色组件接到本地桥接层。",
            MessageType.Info);

        DrawStatus();

        EditorGUILayout.Space(8f);
        characterId = EditorGUILayout.TextField("Character ID", characterId);

        using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(characterId)))
        {
            if (GUILayout.Button("Prepare Course Scene For Convai"))
            {
                PrepareCourseScene();
            }

            if (GUILayout.Button("Bind Selected Convai Object To Yaoguang"))
            {
                BindSelectedObject();
            }
        }

        if (GUILayout.Button("Select Yaoguang Character"))
        {
            var bridge = FindObjectOfType<ConvaiVoiceBridge>();
            if (bridge != null)
            {
                Selection.activeObject = bridge.gameObject;
            }
        }

        EditorGUILayout.Space(8f);
        EditorGUILayout.HelpBox(
            "用法：1) 在 Convai 菜单里填写 API Key；2) 打开 CourseDesignScene；3) 粘贴 Character ID；4) 点击 Prepare Course Scene For Convai。",
            MessageType.None);
        EditorGUILayout.EndScrollView();
    }

    private void DrawStatus()
    {
        var sdkDetected = TypeCache.GetTypesDerivedFrom<MonoBehaviour>()
            .Any(IsExternalConvaiType);
        var bridge = FindObjectOfType<ConvaiVoiceBridge>();
        var selectedObject = Selection.activeGameObject;
        var selectedConvaiComponent = selectedObject != null
            ? selectedObject.GetComponentsInChildren<MonoBehaviour>(true).FirstOrDefault(IsExternalConvaiComponent)
            : null;

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Status", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Convai SDK", sdkDetected ? "Detected" : "Not detected");
        EditorGUILayout.LabelField("Yaoguang Bridge", bridge != null ? bridge.name : "Missing");
        EditorGUILayout.LabelField("Selected Object", selectedObject != null ? selectedObject.name : "None");
        EditorGUILayout.LabelField("Selected Convai Component", selectedConvaiComponent != null ? selectedConvaiComponent.GetType().Name : "None");
    }

    private void BindSelectedObject()
    {
        var bridge = FindObjectOfType<ConvaiVoiceBridge>();
        if (bridge == null)
        {
            EditorUtility.DisplayDialog("Convai Setup", "场景里没有找到 ConvaiVoiceBridge。请先打开 CourseDesignScene。", "OK");
            return;
        }

        var selectedObject = Selection.activeGameObject;
        if (selectedObject == null)
        {
            EditorUtility.DisplayDialog("Convai Setup", "请先在 Hierarchy 里选中 ConvaiNPC 或带 Convai 组件的对象。", "OK");
            return;
        }

        var convaiComponent = selectedObject.GetComponentsInChildren<MonoBehaviour>(true)
            .FirstOrDefault(IsExternalConvaiComponent);
        if (convaiComponent == null)
        {
            EditorUtility.DisplayDialog("Convai Setup", "选中的对象上没有检测到 Convai 组件。请先导入 SDK 并添加 ConvaiNPC/角色组件。", "OK");
            return;
        }

        Undo.RecordObject(bridge, "Bind Convai to Yaoguang");
        SetPrivateField(bridge, "convaiCharacterComponent", convaiComponent);
        SetPrivateField(bridge, "convaiCharacterId", characterId.Trim());

        var responseAudioSource = convaiComponent.GetComponent<AudioSource>()
            ?? convaiComponent.GetComponentInChildren<AudioSource>(true)
            ?? selectedObject.GetComponent<AudioSource>()
            ?? selectedObject.GetComponentInChildren<AudioSource>(true);
        if (responseAudioSource != null)
        {
            SetPrivateField(bridge, "convaiResponseAudioSource", responseAudioSource);
        }

        TrySetStringMember(convaiComponent, "characterID", characterId.Trim());
        TrySetStringMember(convaiComponent, "characterId", characterId.Trim());
        TrySetStringMember(convaiComponent, "CharacterID", characterId.Trim());
        TrySetStringMember(convaiComponent, "characterName", CharacterName);
        TrySetStringMember(convaiComponent, "CharacterName", CharacterName);

        var convaiRuntimeRoot = EnsureConvaiBaseScenePrefab() ?? bridge.gameObject;
        EnsureConvaiInputManagerPrefab();
        var selectedConvaiNpc = convaiComponent as ConvaiNPC ?? selectedObject.GetComponentInChildren<ConvaiNPC>(true);
        var runtimeManager = EnsureConvaiRuntimeServices(convaiRuntimeRoot, selectedConvaiNpc);

        EditorUtility.SetDirty(bridge);
        EditorUtility.SetDirty(convaiComponent);
        if (runtimeManager != null) EditorUtility.SetDirty(runtimeManager);
        if (!Application.isPlaying)
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(bridge.gameObject.scene);
        }

        EditorUtility.DisplayDialog(
            "Convai Setup",
            responseAudioSource != null
                ? "已绑定 Convai 组件、Character ID 和 AudioSource。"
                : "已绑定 Convai 组件和 Character ID。没有找到 AudioSource，运行时会继续尝试自动绑定。",
            "OK");
    }

    private void PrepareCourseScene()
    {
        var bridge = FindObjectOfType<ConvaiVoiceBridge>();
        if (bridge == null)
        {
            EditorUtility.DisplayDialog("Convai Setup", "场景里没有找到 ConvaiVoiceBridge。请先打开 CourseDesignScene。", "OK");
            return;
        }

        var convaiRuntimeRoot = EnsureConvaiBaseScenePrefab();
        EnsureConvaiInputManagerPrefab();

        var characterObject = bridge.gameObject;
        Undo.RegisterFullObjectHierarchyUndo(characterObject, "Prepare Yaoguang Convai NPC");

        var audioSource = characterObject.GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = Undo.AddComponent<AudioSource>(characterObject);
        }

        audioSource.playOnAwake = false;

        var animator = characterObject.GetComponentInChildren<Animator>();
        if (animator != null && characterObject.GetComponent<Animator>() == null)
        {
            Debug.Log("ConvaiNPC expects an Animator on the same GameObject. Yaoguang already has one in children; if Convai reports a missing Animator, add or move an Animator onto the root object.", characterObject);
        }

        var collider = characterObject.GetComponent<Collider>();
        if (collider == null)
        {
            var capsule = Undo.AddComponent<CapsuleCollider>(characterObject);
            capsule.center = new Vector3(0f, 1f, 0f);
            capsule.height = 2.1f;
            capsule.radius = 0.45f;
        }

        var convaiNPC = characterObject.GetComponent<ConvaiNPC>();
        if (convaiNPC == null)
        {
            convaiNPC = Undo.AddComponent<ConvaiNPC>(characterObject);
        }

        convaiNPC.characterName = CharacterName;
        convaiNPC.characterID = characterId.Trim();
        convaiNPC.isCharacterActive = true;

        var manager = EnsureConvaiRuntimeServices(convaiRuntimeRoot ?? characterObject, convaiNPC);

        var chatUIHandler = FindObjectOfType<ConvaiChatUIHandler>();
        if (chatUIHandler != null)
        {
            chatUIHandler.playerName = "我";
            chatUIHandler.UpdateCharacterList();
        }

        SetPrivateField(bridge, "convaiCharacterComponent", convaiNPC);
        SetPrivateField(bridge, "convaiCharacterId", characterId.Trim());
        SetPrivateField(bridge, "convaiResponseAudioSource", audioSource);

        EditorUtility.SetDirty(bridge);
        EditorUtility.SetDirty(convaiNPC);
        if (manager != null) EditorUtility.SetDirty(manager);
        if (chatUIHandler != null) EditorUtility.SetDirty(chatUIHandler);
        EditorSceneManager.MarkSceneDirty(characterObject.scene);

        EditorUtility.DisplayDialog(
            "Convai Setup",
            "已准备课程场景：Convai 基础运行时、爻老板 ConvaiNPC、Character ID、AudioSource 和本地桥接都已接好。请确认 Convai API Key 已在 Convai > Setup 中填写。",
            "OK");
    }

    public static void EnsureConvaiRuntimeServicesInCourseDesignScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/CourseDesignScene.unity", OpenSceneMode.Single);
        var bridge = FindObjectOfType<ConvaiVoiceBridge>();
        var convaiRuntimeRoot = EnsureConvaiBaseScenePrefab() ?? (bridge != null ? bridge.gameObject : null);
        EnsureConvaiInputManagerPrefab();
        var convaiNPC = bridge != null ? bridge.GetComponent<ConvaiNPC>() : FindObjectOfType<ConvaiNPC>();

        if (convaiRuntimeRoot == null)
        {
            Debug.LogWarning("No Convai runtime root was found or created.");
            return;
        }

        EnsureConvaiRuntimeServices(convaiRuntimeRoot, convaiNPC);

        var speechPerformance = FindObjectOfType<YaoguangSpeechPerformanceController>();
        if (speechPerformance != null)
        {
            SerializedObject serializedObject = new SerializedObject(speechPerformance);
            serializedObject.FindProperty("smileDuration").floatValue = 2f;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(speechPerformance);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static GameObject EnsureConvaiBaseScenePrefab()
    {
        var existing = GameObject.Find("CONVAI Base Scene Prefab");
        if (existing != null)
        {
            DisableDemoChild(existing.transform, "Convai NPC Amelia");
            DisableDemoChild(existing.transform, "Convai Player Character");
            DisableDemoChild(existing.transform, "Convai Interactable Box");
            DisableDemoChild(existing.transform, "Convai Interactable Ball");
            return existing;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Convai/Prefabs/CONVAI Base Scene Prefab.prefab");
        if (prefab == null)
        {
            Debug.LogWarning("Convai base scene prefab was not found. The Convai SDK may not be fully imported.");
            return null;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (instance == null)
        {
            return null;
        }

        instance.name = "CONVAI Base Scene Prefab";
        DisableDemoChild(instance.transform, "Convai NPC Amelia");
        DisableDemoChild(instance.transform, "Convai Player Character");
        DisableDemoChild(instance.transform, "Convai Interactable Box");
        DisableDemoChild(instance.transform, "Convai Interactable Ball");
        EditorSceneManager.MarkSceneDirty(instance.scene);
        return instance;
    }

    private static GameObject EnsureConvaiInputManagerPrefab()
    {
        if (FindObjectOfType<ConvaiInputManager>() != null)
        {
            return FindObjectOfType<ConvaiInputManager>().gameObject;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Convai/Prefabs/Convai Input Manager.prefab");
        if (prefab == null)
        {
            Debug.LogWarning("Convai Input Manager prefab was not found. T-key voice input will not work until it is present.");
            return null;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (instance == null)
        {
            return null;
        }

        instance.name = "Convai Input Manager";
        EditorSceneManager.MarkSceneDirty(instance.scene);
        return instance;
    }

    private static ConvaiNPCManager EnsureConvaiRuntimeServices(GameObject runtimeRoot, ConvaiNPC activeNpc)
    {
        if (runtimeRoot == null)
        {
            return null;
        }

        var manager = runtimeRoot.GetComponent<ConvaiNPCManager>();
        if (manager == null)
        {
            manager = Undo.AddComponent<ConvaiNPCManager>(runtimeRoot);
        }

        var grpcApi = runtimeRoot.GetComponent<ConvaiGRPCAPI>();
        if (grpcApi == null)
        {
            grpcApi = Undo.AddComponent<ConvaiGRPCAPI>(runtimeRoot);
        }

        if (activeNpc != null)
        {
            manager.activeConvaiNPC = activeNpc;
        }

        EditorUtility.SetDirty(runtimeRoot);
        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(grpcApi);
        return manager;
    }

    private static void DisableDemoChild(Transform root, string childName)
    {
        var child = FindDeepChild(root, childName);
        if (child != null)
        {
            child.gameObject.SetActive(false);
        }
    }

    private static Transform FindDeepChild(Transform root, string childName)
    {
        if (root.name == childName)
        {
            return root;
        }

        foreach (Transform child in root)
        {
            var result = FindDeepChild(child, childName);
            if (result != null)
            {
                return result;
            }
        }

        return null;
    }

    private static bool IsExternalConvaiComponent(MonoBehaviour component)
    {
        return component != null && IsExternalConvaiType(component.GetType());
    }

    private static bool IsExternalConvaiType(Type type)
    {
        if (type == null)
        {
            return false;
        }

        var fullName = type.FullName ?? type.Name;
        return fullName.IndexOf("Convai", StringComparison.OrdinalIgnoreCase) >= 0
            && type != typeof(ConvaiVoiceBridge);
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        field?.SetValue(target, value);
    }

    private static void TrySetStringMember(MonoBehaviour component, string memberName, string value)
    {
        if (component == null || string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var type = component.GetType();
        var field = type.GetField(memberName, flags);
        if (field != null && field.FieldType == typeof(string))
        {
            field.SetValue(component, value);
            return;
        }

        var property = type.GetProperty(memberName, flags);
        if (property != null && property.CanWrite && property.PropertyType == typeof(string))
        {
            property.SetValue(component, value);
        }
    }
}
