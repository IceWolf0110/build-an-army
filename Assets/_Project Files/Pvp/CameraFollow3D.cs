using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HuynnLib;
using Watermelon;

public class CameraFollow3D : Singleton<CameraFollow3D>
{
    [Header("Target Settings")]
    [SerializeField] private Transform target;
    public Transform Target => target;
    [SerializeField] private bool autoFindPlayer = true;
    
    [Header("Follow Settings")]
    [SerializeField] private Vector3 offset = new Vector3(0, 10, -10);
    [SerializeField] private float followSpeed = 5f;
    [SerializeField] private float rotationSpeed = 3f;
    [SerializeField] private bool followRotation = false;
    
    [Header("Camera Settings")]
    [SerializeField] private Camera followCamera;
    [SerializeField] private float fieldOfView = 60f;
    [SerializeField] private bool smoothFollow = true;
    
    [Header("Boundaries (Optional)")]
    [SerializeField] private bool useBoundaries = false;
    [SerializeField] private Vector2 minBoundary = new Vector2(-50, -50);
    [SerializeField] private Vector2 maxBoundary = new Vector2(50, 50);
    
    [Header("Look Ahead")]
    [SerializeField] private bool useLookAhead = false;
    [SerializeField] private float lookAheadDistance = 2f;
    [SerializeField] private float lookAheadSpeed = 5f;
    
    private Vector3 targetPosition;
    private Vector3 velocity = Vector3.zero;
    private Vector3 lookAheadOffset = Vector3.zero;
    
    protected override void Awake()
    {
        base.Awake();
        
        // Tự động tìm camera nếu chưa được gán
        if (followCamera == null)
            followCamera = Camera.main;
            
        if (followCamera == null)
            followCamera = GetComponent<Camera>();
    }
    
    void Start()
    {
        // Tự động tìm player nếu được bật
        if (autoFindPlayer && target == null)
        {
            FindPlayerTarget();
        }
        
        // Thiết lập camera settings
        if (followCamera != null)
        {
            followCamera.fieldOfView = fieldOfView;
        }
        
        // Thiết lập vị trí ban đầu của camera
        if (target != null)
        {
            transform.position = target.position + offset;
            if (followRotation)
            {
                transform.LookAt(target.position);
            }
        }
    }
    
    void LateUpdate()
    {
        if (target == null)
        {
            if (autoFindPlayer)
            {
                FindPlayerTarget();
            }
            return;
        }
        
        UpdateCameraPosition();
        UpdateCameraRotation();
    }
    
    void UpdateCameraPosition()
    {
        // Tính toán vị trí mục tiêu
        targetPosition = target.position + offset;
        
        // Thêm look ahead offset nếu được bật
        if (useLookAhead && PlayerController3D.Instant != null)
        {
            Vector3 movementDirection = PlayerController3D.Instant.GetMovementDirection();
            Vector3 targetLookAhead = movementDirection * lookAheadDistance;
            
            // Smooth look ahead
            lookAheadOffset = Vector3.Lerp(lookAheadOffset, targetLookAhead, lookAheadSpeed * Time.deltaTime);
            targetPosition += lookAheadOffset;
        }
        
        // Áp dụng boundaries nếu được bật
        if (useBoundaries)
        {
            targetPosition.x = Mathf.Clamp(targetPosition.x, minBoundary.x, maxBoundary.x);
            targetPosition.z = Mathf.Clamp(targetPosition.z, minBoundary.y, maxBoundary.y);
        }
        
        // Di chuyển camera
        if (smoothFollow)
        {
            // Smooth follow với SmoothDamp
            transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref velocity, 1f / followSpeed);
        }
        else
        {
            // Follow ngay lập tức
            transform.position = targetPosition;
        }
    }
    
    void UpdateCameraRotation()
    {
        if (!followRotation) return;
        
        // Tính toán rotation để camera luôn nhìn vào target
        Vector3 direction = target.position - transform.position;
        Quaternion targetRotation = Quaternion.LookRotation(direction);
        
        if (smoothFollow)
        {
            // Smooth rotation
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
        else
        {
            // Rotation ngay lập tức
            transform.rotation = targetRotation;
        }
    }
    
    void FindPlayerTarget()
    {
        // Tìm PlayerController3D trong scene
        var playerController = FindObjectOfType<HumanoidCharacterBehavior>();
        if (playerController != null)
        {
            target = playerController.transform;
        }
        else
        {
            // Fallback: tìm object có tag "Player"
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                target = playerObject.transform;
            }
        }
    }
    
    // Public methods
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }
    
    public void SetOffset(Vector3 newOffset)
    {
        offset = newOffset;
    }
    
    public void SetFollowSpeed(float speed)
    {
        followSpeed = speed;
    }
    
    public void SetRotationSpeed(float speed)
    {
        rotationSpeed = speed;
    }
    
    public void SetFieldOfView(float fov)
    {
        fieldOfView = fov;
        if (followCamera != null)
        {
            followCamera.fieldOfView = fov;
        }
    }
    
    public void SetBoundaries(Vector2 min, Vector2 max)
    {
        minBoundary = min;
        maxBoundary = max;
        useBoundaries = true;
    }
    
    public void DisableBoundaries()
    {
        useBoundaries = false;
    }
    
    public void SetLookAhead(bool enabled, float distance = 2f, float speed = 5f)
    {
        useLookAhead = enabled;
        lookAheadDistance = distance;
        lookAheadSpeed = speed;
    }
    
    // Method để shake camera
    public void ShakeCamera(float intensity, float duration)
    {
        StartCoroutine(ShakeCoroutine(intensity, duration));
    }
    
    private IEnumerator ShakeCoroutine(float intensity, float duration)
    {
        Vector3 originalPosition = transform.position;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            Vector3 randomOffset = Random.insideUnitSphere * intensity;
            randomOffset.y = 0; // Chỉ shake theo trục X và Z
            transform.position = originalPosition + randomOffset;
            
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        transform.position = originalPosition;
    }
    
    // Method để zoom camera
    public void ZoomCamera(float targetFOV, float duration)
    {
        StartCoroutine(ZoomCoroutine(targetFOV, duration));
    }
    
    private IEnumerator ZoomCoroutine(float targetFOV, float duration)
    {
        float startFOV = followCamera.fieldOfView;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            float currentFOV = Mathf.Lerp(startFOV, targetFOV, elapsed / duration);
            followCamera.fieldOfView = currentFOV;
            
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        followCamera.fieldOfView = targetFOV;
    }
}
