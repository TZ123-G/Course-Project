using UnityEngine;

[DisallowMultipleComponent]
public sealed class CourseCameraViewController : MonoBehaviour
{
    private enum ViewMode
    {
        BodyWithFaceInset,
        FaceCloseup
    }

    [SerializeField] private Camera mainCamera;
    [SerializeField] private Camera faceCamera;
    [SerializeField] private KeyCode toggleKey = KeyCode.V;

    private ViewMode viewMode = ViewMode.BodyWithFaceInset;

    private void Awake()
    {
        if (mainCamera == null)
        {
            var mainCameraObject = GameObject.FindWithTag("MainCamera");
            if (mainCameraObject != null)
            {
                mainCamera = mainCameraObject.GetComponent<Camera>();
            }
        }

        if (faceCamera == null)
        {
            var faceCameraObject = GameObject.Find("Face Camera");
            if (faceCameraObject != null)
            {
                faceCamera = faceCameraObject.GetComponent<Camera>();
            }
        }

        ApplyViewMode();
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            ToggleView();
        }
    }

    public void ToggleView()
    {
        viewMode = viewMode == ViewMode.BodyWithFaceInset
            ? ViewMode.FaceCloseup
            : ViewMode.BodyWithFaceInset;
        ApplyViewMode();
    }

    private void ApplyViewMode()
    {
        if (mainCamera == null)
        {
            return;
        }

        if (viewMode == ViewMode.FaceCloseup)
        {
            mainCamera.transform.SetPositionAndRotation(new Vector3(0f, 1.55f, -1.45f), Quaternion.identity);
            mainCamera.fieldOfView = 18f;
            mainCamera.nearClipPlane = 0.03f;

            if (faceCamera != null)
            {
                faceCamera.enabled = false;
            }

            return;
        }

        mainCamera.transform.SetPositionAndRotation(new Vector3(0f, 1.28f, -4.35f), Quaternion.identity);
        mainCamera.fieldOfView = 32f;
        mainCamera.nearClipPlane = 0.05f;

        if (faceCamera != null)
        {
            faceCamera.enabled = true;
            faceCamera.rect = new Rect(0.71f, 0.64f, 0.27f, 0.32f);
        }
    }
}
