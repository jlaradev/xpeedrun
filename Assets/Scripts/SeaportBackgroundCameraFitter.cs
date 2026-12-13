using UnityEngine;

[RequireComponent(typeof(Camera))]
public class SeaportBackgroundCameraFitter : MonoBehaviour
{
    private const string BackgroundObjectName = "Seaport Background";

    private Camera sceneCamera;
    private SpriteRenderer backgroundRenderer;
    private int previousScreenWidth = -1;
    private int previousScreenHeight = -1;

    private void Awake()
    {
        sceneCamera = GetComponent<Camera>();
        var background = GameObject.Find(BackgroundObjectName);
        if (background != null)
        {
            backgroundRenderer = background.GetComponent<SpriteRenderer>();
        }

        FitBackground();
    }

    private void LateUpdate()
    {
        if (Screen.width != previousScreenWidth || Screen.height != previousScreenHeight)
        {
            FitBackground();
        }
    }

    private void FitBackground()
    {
        if (sceneCamera == null || !sceneCamera.orthographic || backgroundRenderer == null ||
            Screen.width <= 0 || Screen.height <= 0)
        {
            return;
        }

        sceneCamera.rect = new Rect(0f, 0f, 1f, 1f);
        var aspect = (float)Screen.width / Screen.height;
        var bounds = backgroundRenderer.bounds;
        sceneCamera.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.x / aspect);
        previousScreenWidth = Screen.width;
        previousScreenHeight = Screen.height;
    }
}