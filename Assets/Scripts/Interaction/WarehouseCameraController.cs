using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class WarehouseCameraController : MonoBehaviour
{
    [Header("Overview")]
    [SerializeField] private Transform target;

    [Header("Focus Transition")]
    [SerializeField, Min(0.01f)]
    private float focusSmoothTime = 0.35f;

    [SerializeField, Min(1f)]
    private float focusPadding = 1.25f;

    [SerializeField, Range(0f, 45f)]
    private float focusPitch = 10f;

    [Header("Rotation")]
    [SerializeField] private float yaw = 45f;
    [SerializeField] private float pitch = 55f;
    [SerializeField] private float rotateSpeed = 0.15f;
    [SerializeField] private float minPitch = 20f;
    [SerializeField] private float maxPitch = 80f;

    [Header("Zoom")]
    [SerializeField] private float distance = 28f;
    [SerializeField] private float minDistance = 6f;
    [SerializeField] private float maxDistance = 55f;
    [SerializeField] private float zoomSpeed = 0.02f;

    [Header("Pan")]
    [SerializeField] private float panSpeed = 0.0015f;

    private Camera controlledCamera;
    private Vector3 pivotPosition;
    private Vector3 desiredPivotPosition;
    private Vector3 pivotVelocity;

    private float overviewDistance;
    private float desiredDistance;
    private float distanceVelocity;

    private float overviewYaw;
    private float overviewPitch;

    private float desiredYaw;
    private float desiredPitch;

    private float yawVelocity;
    private float pitchVelocity;

    private bool isFocusTransitionActive;

    private void Awake()
    {
        controlledCamera = GetComponent<Camera>();

        overviewYaw = yaw;
        overviewPitch = pitch;

        overviewDistance = Mathf.Clamp(
            distance,
            minDistance,
            maxDistance
        );
    }

    private void Start()
    {
        ResetFocus();
        ApplyCameraTransform();
    }

    private void LateUpdate()
    {
        bool cameraChanged = false;
        Mouse mouse = Mouse.current;

        if (mouse != null)
        {
            Vector2 mouseDelta = mouse.delta.ReadValue();

            if (mouse.rightButton.isPressed)
            {
                CancelFocusTransition();

                yaw += mouseDelta.x * rotateSpeed;
                pitch -= mouseDelta.y * rotateSpeed;
                pitch = Mathf.Clamp(
                    pitch,
                    minPitch,
                    maxPitch
                );

                cameraChanged = true;
            }

            if (mouse.middleButton.isPressed)
            {
                CancelFocusTransition();

                Quaternion rotation =
                    Quaternion.Euler(pitch, yaw, 0f);

                Vector3 right =
                    rotation * Vector3.right;

                Vector3 forward =
                    rotation * Vector3.forward;

                forward = Vector3.ProjectOnPlane(
                    forward,
                    Vector3.up
                ).normalized;

                float movementScale =
                    panSpeed * distance;

                pivotPosition -=
                    right *
                    mouseDelta.x *
                    movementScale;

                pivotPosition -=
                    forward *
                    mouseDelta.y *
                    movementScale;

                cameraChanged = true;
            }

            float scroll =
                mouse.scroll.ReadValue().y;

            if (Mathf.Abs(scroll) > 0.01f)
            {
                CancelFocusTransition();

                distance -= scroll * zoomSpeed;

                distance = Mathf.Clamp(
                    distance,
                    minDistance,
                    maxDistance
                );

                cameraChanged = true;
            }
        }

        Keyboard keyboard = Keyboard.current;

        if (keyboard != null &&
            keyboard.fKey.wasPressedThisFrame)
        {
            ResetFocus();
            cameraChanged = true;
        }

        if (isFocusTransitionActive)
        {
            UpdateFocusTransition();
            cameraChanged = true;
        }

        if (cameraChanged)
        {
            ApplyCameraTransform();
        }
    }

    public bool FocusOn(Component focusTarget)
    {
        return FocusOn(
            focusTarget,
            Vector3.zero
        );
    }

    public bool FocusOn(
        Component focusTarget,
        Vector3 viewingSide
    )
    {
        if (focusTarget == null)
        {
            Debug.LogWarning(
                "Cannot focus a null warehouse target.",
                this
            );

            return false;
        }

        Bounds bounds = GetFocusBounds(focusTarget);

        desiredPivotPosition = bounds.center;
        desiredDistance =
            CalculateFocusDistance(bounds);

        Vector3 flatViewingSide =
            Vector3.ProjectOnPlane(
                viewingSide,
                Vector3.up
            );

        if (flatViewingSide.sqrMagnitude > 0.0001f)
        {
            Quaternion viewingRotation =
                Quaternion.LookRotation(
                    -flatViewingSide.normalized,
                    Vector3.up
                );

            desiredYaw =
                viewingRotation.eulerAngles.y;
        }
        else
        {
            desiredYaw = yaw;
        }

        desiredPitch = Mathf.Clamp(
            focusPitch,
            0f,
            maxPitch
        );

        pivotVelocity = Vector3.zero;
        distanceVelocity = 0f;
        yawVelocity = 0f;
        pitchVelocity = 0f;

        isFocusTransitionActive = true;

        return true;
    }

    private void UpdateFocusTransition()
    {
        float smoothTime =
            Mathf.Max(0.01f, focusSmoothTime);

        pivotPosition = Vector3.SmoothDamp(
            pivotPosition,
            desiredPivotPosition,
            ref pivotVelocity,
            smoothTime,
            Mathf.Infinity,
            Time.unscaledDeltaTime
        );

        distance = Mathf.SmoothDamp(
            distance,
            desiredDistance,
            ref distanceVelocity,
            smoothTime,
            Mathf.Infinity,
            Time.unscaledDeltaTime
        );

        yaw = Mathf.SmoothDampAngle(
            yaw,
            desiredYaw,
            ref yawVelocity,
            smoothTime,
            Mathf.Infinity,
            Time.unscaledDeltaTime
        );

        pitch = Mathf.SmoothDamp(
            pitch,
            desiredPitch,
            ref pitchVelocity,
            smoothTime,
            Mathf.Infinity,
            Time.unscaledDeltaTime
        );

        bool pivotFinished =
            (pivotPosition - desiredPivotPosition)
            .sqrMagnitude < 0.0001f;

        bool distanceFinished =
            Mathf.Abs(distance - desiredDistance) <
            0.01f;

        bool yawFinished =
            Mathf.Abs(
                Mathf.DeltaAngle(yaw, desiredYaw)
            ) < 0.1f;

        bool pitchFinished =
            Mathf.Abs(pitch - desiredPitch) <
            0.1f;

        if (
            !pivotFinished ||
            !distanceFinished ||
            !yawFinished ||
            !pitchFinished
        )
        {
            return;
        }

        pivotPosition = desiredPivotPosition;
        distance = desiredDistance;
        yaw = desiredYaw;
        pitch = desiredPitch;

        CancelFocusTransition();
    }

    private float CalculateFocusDistance(Bounds bounds)
    {
        float radius = Mathf.Max(
            bounds.extents.magnitude,
            0.5f
        );

        float verticalFieldOfView =
            controlledCamera != null
                ? controlledCamera.fieldOfView
                : 60f;

        float halfFieldOfViewRadians =
            verticalFieldOfView *
            0.5f *
            Mathf.Deg2Rad;

        float requiredDistance =
            radius /
            Mathf.Tan(halfFieldOfViewRadians);

        return Mathf.Clamp(
            requiredDistance * focusPadding,
            minDistance,
            maxDistance
        );
    }

    private static Bounds GetFocusBounds(
        Component focusTarget
    )
    {
        if (focusTarget is ShelfGroupInfo || focusTarget is RackIdentity)
        {
            Renderer[] renderers =
                focusTarget.GetComponentsInChildren<Renderer>();

            if (renderers.Length > 0)
            {
                Bounds combined = renderers[0].bounds;

                for (int index = 1; index < renderers.Length; index++)
                {
                    combined.Encapsulate(renderers[index].bounds);
                }

                return combined;
            }
        }

        Collider targetCollider =
            focusTarget.GetComponent<Collider>();

        if (targetCollider == null)
        {
            targetCollider =
                focusTarget
                    .GetComponentInChildren<Collider>();
        }

        if (targetCollider != null)
        {
            return targetCollider.bounds;
        }

        Renderer targetRenderer =
            focusTarget.GetComponent<Renderer>();

        if (targetRenderer == null)
        {
            targetRenderer =
                focusTarget
                    .GetComponentInChildren<Renderer>();
        }

        if (targetRenderer != null)
        {
            return targetRenderer.bounds;
        }

        return new Bounds(
            focusTarget.transform.position,
            Vector3.one
        );
    }

    private void CancelFocusTransition()
    {
        isFocusTransitionActive = false;

        pivotVelocity = Vector3.zero;
        distanceVelocity = 0f;
        yawVelocity = 0f;
        pitchVelocity = 0f;
    }

    public void ReturnToOverview()
    {
        ResetFocus();
        ApplyCameraTransform();
    }

    private void ResetFocus()
    {
        CancelFocusTransition();

        pivotPosition = target != null
            ? target.position
            : Vector3.zero;

        distance = overviewDistance;
        yaw = overviewYaw;
        pitch = overviewPitch;
    }

    private void ApplyCameraTransform()
    {
        Quaternion rotation = Quaternion.Euler(
            pitch,
            yaw,
            0f
        );

        transform.rotation = rotation;

        transform.position =
            pivotPosition -
            rotation *
            Vector3.forward *
            distance;
    }
}