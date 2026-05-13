using UnityEngine;

[DisallowMultipleComponent]
public sealed class CourseRenderQualityBootstrap : MonoBehaviour
{
    [SerializeField] private int targetWidth = 1920;
    [SerializeField] private int targetHeight = 1080;
    [SerializeField] private int targetFrameRate = 60;
    [SerializeField] private bool setStandaloneResolution = true;

    public static string Diagnostics
    {
        get
        {
            var qualityName = QualitySettings.names.Length > QualitySettings.GetQualityLevel()
                ? QualitySettings.names[QualitySettings.GetQualityLevel()]
                : "Unknown";

            return $"{Screen.width}x{Screen.height} | {qualityName} | MSAA {QualitySettings.antiAliasing}x";
        }
    }

    private void Awake()
    {
        ApplyQualitySettings();
    }

    private void Start()
    {
        ApplyQualitySettings();
    }

    public void ApplyQualitySettings()
    {
        if (QualitySettings.names.Length > 0)
        {
            QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1, true);
        }

        QualitySettings.antiAliasing = 8;
#if UNITY_2022_2_OR_NEWER
        QualitySettings.globalTextureMipmapLimit = 0;
#else
        QualitySettings.masterTextureLimit = 0;
#endif
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        QualitySettings.lodBias = 2f;
        QualitySettings.maximumLODLevel = 0;
        QualitySettings.vSyncCount = 1;

        Application.targetFrameRate = targetFrameRate;

        foreach (var camera in FindObjectsOfType<Camera>())
        {
            camera.allowMSAA = true;
            camera.allowDynamicResolution = false;
            camera.targetTexture = null;
        }

#if !UNITY_EDITOR
        if (setStandaloneResolution)
        {
            Screen.SetResolution(targetWidth, targetHeight, FullScreenMode.FullScreenWindow);
        }
#endif
    }
}
