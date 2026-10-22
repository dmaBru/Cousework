using UnityEngine;

public class RTSCameraController : MonoBehaviour
{
    [Header("Точка фокуса")]
    public Vector3 focusPoint = Vector3.zero;
    public float focusMoveSpeed = 20f;

    [Header("Плавность")]
    [Range(0.01f, 1f)] public float smoothTime = 0.15f;

    [Header("Управление мышкой")]
    public bool enableEdgePanning = true;
    public int edgeBorderSize = 15;

    [Header("Вращение")]
    [Range(20f, 80f)] public float pitch = 55f;
    public float rotationSpeed = 80f;


    [Header("Орбита и приближение/отдаление")]
    public float distance = 18f;
    public float zoomSpeed = 15f;
    public float minDistance = 5f;
    public float maxDistance = 25f;

    private Vector3 currentFocusPos;
    private Vector3 focusVelocity;

    private float currentYaw = 0f;
    private float targetYaw = 0f;
    private float currentDistance;

    private float targetDistance;
    private float yawVelocity;
    private float distanceVelocity;

    private void Start()
    {
        currentYaw = transform.eulerAngles.y;
        targetYaw = currentYaw;

        currentDistance = distance;
        targetDistance = distance;

        currentFocusPos = transform.position + transform.forward * distance;
        focusPoint = currentFocusPos;
    }

    private void Update()
    {
        HandleFocusMovement();
        HandleRotation();
        HandleZoom();
        ApplyCameraTransform();
    }

    private void HandleFocusMovement()
    {
        Vector3 inputDir = Vector3.zero;

        float moveX = Input.GetAxisRaw("Horizontal");
        float moveZ = Input.GetAxisRaw("Vertical");

        Vector3 forward = transform.forward;
        Vector3 right = transform.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        inputDir += forward * moveZ + right * moveX;

        if(enableEdgePanning && !Input.GetMouseButton(1))
        {
            Vector3 mousePos = Input.mousePosition;

            if (mousePos.x >= Screen.width - edgeBorderSize)
                inputDir += right;
            if (mousePos.x <= edgeBorderSize)
                inputDir -= right;
            if (mousePos.y >= Screen.height - edgeBorderSize)
                inputDir += forward;
            if(mousePos.y <= edgeBorderSize)
                inputDir -= forward;
        }

        if(inputDir != Vector3.zero)
        {
            inputDir.Normalize();
            focusPoint += inputDir * focusMoveSpeed * Time.deltaTime;
        }
    }

    private void HandleRotation()
    {
        if (Input.GetKey(KeyCode.Q))
            targetYaw -= rotationSpeed * Time.deltaTime;
        if (Input.GetKey(KeyCode.E))
            targetYaw += rotationSpeed * Time.deltaTime;

        if (Input.GetMouseButton(2))
        {
            float mouseX = Input.GetAxis("Mouse X");
            targetYaw += mouseX * rotationSpeed;
        }
    }

    private void HandleZoom()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if(scroll != 0f)
        {
            targetDistance -= scroll * zoomSpeed;
            targetDistance = Mathf.Clamp(targetDistance, minDistance, maxDistance);
        }
    }

    private void ApplyCameraTransform()
    {
        currentFocusPos = Vector3.SmoothDamp(currentFocusPos, focusPoint, ref focusVelocity, smoothTime);
        currentYaw = Mathf.SmoothDamp(currentYaw, targetYaw, ref yawVelocity, smoothTime);
        currentDistance = Mathf.SmoothDamp(currentDistance, targetDistance, ref distanceVelocity, smoothTime);

        Quaternion rotation = Quaternion.Euler(pitch, currentYaw, 0f);

        Vector3 position = currentFocusPos - (rotation * Vector3.forward * currentDistance);

        transform.position = position;
        transform.rotation = rotation;
    }

}
