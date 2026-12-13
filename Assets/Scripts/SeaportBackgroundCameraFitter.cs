using UnityEngine;

[DefaultExecutionOrder(1000)]
[RequireComponent(typeof(Camera))]
public class SeaportBackgroundCameraFitter : MonoBehaviour
{
    private const string BackgroundObjectName = "Seaport Background";
    private const string BossBackgroundObjectName = "Seaport Boss Background";

    private Camera sceneCamera;
    private SeaportRoomCamera roomCamera;
    private SpriteRenderer backgroundRenderer;
    private SpriteRenderer bossBackgroundRenderer;
    private int previousScreenWidth = -1;
    private int previousScreenHeight = -1;

    private void Awake()
    {
        sceneCamera = GetComponent<Camera>();
        roomCamera = GetComponent<SeaportRoomCamera>();
        backgroundRenderer = FindBackgroundRenderer(BackgroundObjectName);
        bossBackgroundRenderer = FindBackgroundRenderer(BossBackgroundObjectName);

        FitBackground();
    }

    private void LateUpdate()
    {
        if (roomCamera == null)
        {
            roomCamera = GetComponent<SeaportRoomCamera>();
        }

        if (roomCamera != null)
        {
            FollowActiveRoomBackground();
            return;
        }

        if (Screen.width != previousScreenWidth || Screen.height != previousScreenHeight)
        {
            FitBackground();
        }
    }

    private void FollowActiveRoomBackground()
    {
        if (backgroundRenderer == null)
        {
            backgroundRenderer = FindBackgroundRenderer(BackgroundObjectName);
        }

        if (bossBackgroundRenderer == null)
        {
            bossBackgroundRenderer = FindBackgroundRenderer(BossBackgroundObjectName);
        }

        var isBossRoomActive = roomCamera.IsBossRoomActive;
        if (backgroundRenderer != null)
        {
            backgroundRenderer.enabled = !isBossRoomActive;
        }

        if (bossBackgroundRenderer != null)
        {
            bossBackgroundRenderer.enabled = isBossRoomActive;
        }

        var activeBackground = isBossRoomActive ? bossBackgroundRenderer : backgroundRenderer;
        if (activeBackground == null)
        {
            return;
        }

        FitBackgroundToCamera(activeBackground);

        var backgroundTransform = activeBackground.transform;
        var backgroundPosition = backgroundTransform.position;
        var backgroundCenter = activeBackground.bounds.center;
        backgroundPosition.x += sceneCamera.transform.position.x - backgroundCenter.x;
        backgroundPosition.y += sceneCamera.transform.position.y - backgroundCenter.y;
        backgroundTransform.position = backgroundPosition;
    }

    private void FitBackgroundToCamera(SpriteRenderer renderer)
    {
        if (!sceneCamera.orthographic || renderer.sprite == null)
        {
            return;
        }

        var spriteSize = renderer.sprite.bounds.size;
        if (spriteSize.x <= 0f || spriteSize.y <= 0f)
        {
            return;
        }

        var visibleHeight = sceneCamera.orthographicSize * 2f;
        var visibleWidth = visibleHeight * sceneCamera.aspect;
        var parentScale = renderer.transform.parent != null
            ? renderer.transform.parent.lossyScale
            : Vector3.one;
        var scaleX = Mathf.Max(0.0001f, Mathf.Abs(parentScale.x));
        var scaleY = Mathf.Max(0.0001f, Mathf.Abs(parentScale.y));
        var worldScale = Mathf.Max(visibleWidth / spriteSize.x, visibleHeight / spriteSize.y);
        var localScale = renderer.transform.localScale;
        localScale.x = worldScale / scaleX;
        localScale.y = worldScale / scaleY;
        renderer.transform.localScale = localScale;
    }

    private static SpriteRenderer FindBackgroundRenderer(string objectName)
    {
        var background = GameObject.Find(objectName);
        return background != null ? background.GetComponent<SpriteRenderer>() : null;
    }

    private void FitBackground()
    {
        if (sceneCamera != null && sceneCamera.GetComponent<SeaportRoomCamera>() != null)
        {
            previousScreenWidth = Screen.width;
            previousScreenHeight = Screen.height;
            return;
        }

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