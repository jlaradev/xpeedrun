using UnityEngine;

[RequireComponent(typeof(Camera))]
public class SeaportRoomCamera : MonoBehaviour
{
    private const float MainRoomZoomMultiplier = 1.2f;
    private const float CameraBoundsInset = 0.02f;
    private const float MainRoomUpperMovementLimitOffset = 0.5f;

    [SerializeField] private float followSmoothTime = 0.18f;
    [SerializeField] private float verticalTargetOffset = 1f;
    [SerializeField, Min(0.01f)] private float roomTransitionSmoothTime = 0.75f;

    private Camera sceneCamera;
    private Transform target;
    private Bounds mainRoomBounds;
    private Bounds bossRoomBounds;
    private Bounds bossZoomBounds;
    private Bounds activeRoomBounds;
    private Vector3 followVelocity;
    private float mainRoomOrthographicSize;
    private float bossRoomOrthographicSize;
    private float orthographicSizeVelocity;
    private bool isBossRoomActive;
    private float previousCameraAspect;

    public bool IsBossRoomActive => isBossRoomActive;

    private void Awake()
    {
        sceneCamera = GetComponent<Camera>();
        sceneCamera.eventMask = 0;
    }

    public void Initialize(Transform followTarget, Bounds mainBounds, Bounds bossBounds, Bounds bossZoomBounds)
    {
        target = followTarget;
        mainRoomBounds = mainBounds;
        bossRoomBounds = bossBounds;
        this.bossZoomBounds = bossZoomBounds;
        activeRoomBounds = mainRoomBounds;
        sceneCamera.orthographic = true;
        sceneCamera.rect = new Rect(0f, 0f, 1f, 1f);
        UpdateOrthographicSizes();
        previousCameraAspect = sceneCamera.aspect;
        sceneCamera.orthographicSize = mainRoomOrthographicSize;
        SnapToTarget();
    }

    public void SetBossRoom(bool active)
    {
        if (isBossRoomActive == active)
        {
            return;
        }

        isBossRoomActive = active;
        activeRoomBounds = active ? bossRoomBounds : mainRoomBounds;
        followVelocity = Vector3.zero;
        orthographicSizeVelocity = 0f;
    }

    private void LateUpdate()
    {
        if (!Mathf.Approximately(previousCameraAspect, sceneCamera.aspect))
        {
            previousCameraAspect = sceneCamera.aspect;
            UpdateOrthographicSizes();
            sceneCamera.orthographicSize = isBossRoomActive ? bossRoomOrthographicSize : mainRoomOrthographicSize;
            var resizedPosition = ClampCameraCenter(transform.position);
            resizedPosition.z = transform.position.z;
            transform.position = resizedPosition;
            followVelocity = Vector3.zero;
        }

        if (isBossRoomActive)
        {
            var bossPosition = ClampCameraCenter(bossRoomBounds.center);
            bossPosition.z = transform.position.z;
            transform.position = Vector3.SmoothDamp(transform.position, bossPosition, ref followVelocity,
                roomTransitionSmoothTime);
            sceneCamera.orthographicSize = Mathf.SmoothDamp(sceneCamera.orthographicSize,
                bossRoomOrthographicSize, ref orthographicSizeVelocity, roomTransitionSmoothTime);
            return;
        }

        sceneCamera.orthographicSize = Mathf.SmoothDamp(sceneCamera.orthographicSize, mainRoomOrthographicSize,
            ref orthographicSizeVelocity, roomTransitionSmoothTime);

        if (target == null)
        {
            return;
        }

        var targetPosition = GetClampedCameraPosition(target.position);
        var smoothTime = Mathf.Max(0.01f, followSmoothTime);
        var nextPosition = Vector3.SmoothDamp(transform.position, targetPosition, ref followVelocity, smoothTime);
        nextPosition = ClampCameraCenter(nextPosition);
        nextPosition.z = transform.position.z;
        transform.position = nextPosition;
    }

    private void SnapToTarget()
    {
        Vector3 position;
        if (isBossRoomActive)
        {
            position = ClampCameraCenter(bossRoomBounds.center);
        }
        else
        {
            if (target == null)
            {
                return;
            }

            position = GetClampedCameraPosition(target.position);
        }

        position.z = transform.position.z;
        transform.position = position;
        followVelocity = Vector3.zero;
    }

    private Vector3 GetClampedCameraPosition(Vector3 targetPosition)
    {
        targetPosition.y += verticalTargetOffset;
        return ClampCameraCenter(targetPosition);
    }

    private Vector3 ClampCameraCenter(Vector3 position)
    {
        var halfHeight = sceneCamera.orthographicSize;
        var halfWidth = halfHeight * sceneCamera.aspect;
        var roomMin = activeRoomBounds.min;
        var roomMax = activeRoomBounds.max;
        roomMin.x += CameraBoundsInset;
        roomMin.y += CameraBoundsInset;
        roomMax.x -= CameraBoundsInset;
        roomMax.y -= CameraBoundsInset;
        if (!isBossRoomActive)
        {
            roomMax.y -= MainRoomUpperMovementLimitOffset;
        }

        var x = roomMax.x - roomMin.x <= halfWidth * 2f
            ? activeRoomBounds.center.x
            : Mathf.Clamp(position.x, roomMin.x + halfWidth, roomMax.x - halfWidth);
        var y = roomMax.y - roomMin.y <= halfHeight * 2f
            ? activeRoomBounds.center.y
            : Mathf.Clamp(position.y, roomMin.y + halfHeight, roomMax.y - halfHeight);
        return new Vector3(x, y, transform.position.z);
    }

    private float GetRoomOrthographicSize(Bounds roomBounds)
    {
        var halfHeight = roomBounds.extents.y;
        var halfWidthAsHeight = roomBounds.extents.x / Mathf.Max(0.1f, sceneCamera.aspect);
        return Mathf.Max(halfHeight, halfWidthAsHeight);
    }

    private void UpdateOrthographicSizes()
    {
        var aspect = Mathf.Max(0.1f, sceneCamera.aspect);
        var bossHalfHeight = Mathf.Max(0.1f, bossRoomBounds.extents.y - CameraBoundsInset);
        var bossHalfWidthAsHeight = Mathf.Max(0.1f, bossRoomBounds.extents.x - CameraBoundsInset) / aspect;
        bossRoomOrthographicSize = Mathf.Min(GetRoomOrthographicSize(bossZoomBounds),
            Mathf.Min(bossHalfHeight, bossHalfWidthAsHeight));

        var mainHalfHeight = Mathf.Max(0.1f, mainRoomBounds.extents.y - CameraBoundsInset);
        var mainHalfWidthAsHeight = Mathf.Max(0.1f, mainRoomBounds.extents.x - CameraBoundsInset) / aspect;
        mainRoomOrthographicSize = Mathf.Min(bossRoomOrthographicSize * MainRoomZoomMultiplier,
            Mathf.Min(mainHalfHeight, mainHalfWidthAsHeight));
    }
}