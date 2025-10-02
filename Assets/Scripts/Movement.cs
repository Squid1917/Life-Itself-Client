using UnityEngine;

public class Movement : MonoBehaviour
{
    [Header("Mode Control")]
    public bool is2DMode = true; 
    public KeyCode toggleKey = KeyCode.V;

    [Header("Movement & Speed")]
    public float moveSpeed = 15f;
    public float fastSpeedMultiplier = 3f;
    public KeyCode speedKey = KeyCode.LeftShift;

    [Header("3D Look Settings")]
    public float rotationSpeed = 3f;
    public float pitchLimit = 80f;

    [Header("2D Zoom Settings")]
    public float zoomSpeed = 5f;
    public float minZoom = 2f;
    public float maxZoom = 50f;

    private Camera cam;
    private float yaw = 0f;
    private float pitch = 0f;
    private float defaultFOV;
    private Quaternion defaultRotation;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam == null)
        {
            enabled = false;
            return;
        }

        defaultFOV = cam.fieldOfView;
        defaultRotation = transform.rotation;
        
        SetCameraMode(is2DMode);
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            is2DMode = !is2DMode;
            SetCameraMode(is2DMode);
        }

        HandleMovement();

        if (!is2DMode)
        {
            HandleRotation();
        }
        else
        {
            HandleZoom();
        }
    }

    void SetCameraMode(bool to2D)
    {
        is2DMode = to2D;
        
        if (is2DMode)
        {
            cam.orthographic = true;
            transform.rotation = defaultRotation; 
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            yaw = transform.eulerAngles.y;
            pitch = transform.eulerAngles.x;

        }
        else
        {
            cam.orthographic = false;
            cam.fieldOfView = defaultFOV;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
void HandleMovement()
    {
        float currentSpeed = moveSpeed;
        if (Input.GetKey(speedKey))
        {
            currentSpeed *= fastSpeedMultiplier;
        }
        
        float xInput = Input.GetAxisRaw("Horizontal");
        float zInput = Input.GetAxisRaw("Vertical"); // W/S input is read here

        Vector3 moveDirection;

        if (is2DMode)
        {
            // NEW FIX: Map A/D (xInput) to World X, and W/S (zInput) to World Y.
            // This makes W/S change the camera's height in 2D mode.
            moveDirection = new Vector3(xInput, zInput, 0f).normalized;
            
            if (Mathf.Approximately(xInput, 0f) && Mathf.Approximately(zInput, 0f))
            {
                moveDirection = Vector3.zero;
            }
        }
        else
        {
            moveDirection = transform.right * xInput + transform.forward * zInput;
        }
        
        transform.position += moveDirection * currentSpeed * Time.deltaTime;

        if (!is2DMode)
        {
            float y = 0f;
            if (Input.GetKey(KeyCode.Q)) y = -1f;
            if (Input.GetKey(KeyCode.E)) y = 1f;
            transform.position += Vector3.up * y * currentSpeed * Time.deltaTime;
        }
    }
    
    void HandleRotation()
    {
        if (Input.GetMouseButton(1)) 
        {
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            // Using GetAxis for mouse movement is fine as there is no inertial smoothing.
            yaw += Input.GetAxis("Mouse X") * rotationSpeed;
            pitch -= Input.GetAxis("Mouse Y") * rotationSpeed;

            pitch = Mathf.Clamp(pitch, -pitchLimit, pitchLimit);

            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        } 
        else if (Cursor.lockState == CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    void HandleZoom()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");

        if (Mathf.Abs(scroll) > 0.01f)
        {
            float newSize = cam.orthographicSize - scroll * zoomSpeed * Time.deltaTime * 60f;
            cam.orthographicSize = Mathf.Clamp(newSize, minZoom, maxZoom);
        }
    }
}