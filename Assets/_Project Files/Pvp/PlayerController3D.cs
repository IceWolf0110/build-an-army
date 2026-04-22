using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HuynnLib;
using Watermelon;

public class PlayerController3D : Singleton<PlayerController3D>
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 10f;
    [SerializeField] private bool smoothRotation = true;
    
    [Header("Player References")]
    [SerializeField] private PlayerBehavior playerBehavior;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Rigidbody playerRigidbody;
    [SerializeField] private CharacterGraphicsBehavior characterGraphicsBehavior;
    
    [Header("Animation Parameters")]
    [SerializeField] private string speedParameter = "Speed";
    [SerializeField] private string isMovingParameter = "IsMoving";

    [Header("Boundary Parameters")]
    public float minX = -10f;
    public float maxX = 10f;

    public float minY = 3;

    public float maxY = 100f;
    
    private Vector2 joystickInput;
    private Vector3 movementDirection;
    [SerializeField]
    private bool isMoving = false;
    
    protected override void Awake()
    {
        base.Awake();
        
        // Tự động tìm các component nếu chưa được gán
        if (playerTransform == null)
            playerTransform = transform;
            
        if (playerRigidbody == null)
            playerRigidbody = GetComponent<Rigidbody>();
            
        if (characterGraphicsBehavior == null) {
            // playerAnimator = GetComponent<Animator>(out var anim);
            characterGraphicsBehavior = GetComponentInChildren<CharacterGraphicsBehavior>();
        }
    }
    
    void Start()
    {
        if (!playerBehavior) {
            playerBehavior = GetComponent<PlayerBehavior>();
            if (!playerBehavior) {
                playerBehavior = GetComponentInChildren<PlayerBehavior>();
            }
        }
        
        // Khởi tạo rigidbody settings
        if (playerRigidbody != null)
        {
            playerRigidbody.freezeRotation = true; // Ngăn nhân vật bị xoay do vật lý
            playerRigidbody.isKinematic = false; // Cho phép vật lý tác động lên nhân vật
        }
    }
    
    void Update()
    {
        HandleInput();
        HandleMovement();
        HandleRotation();
        HandleAnimation(); 
    }
    
    void HandleInput()
    {
        // Lấy input từ joystick
        if (JoyStick.Instant != null)
        {
            joystickInput = JoyStick.Instant.GetJoyVector();
        }
        else
        {
            // Fallback về keyboard input nếu không có joystick
            joystickInput = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        }
        
        // Chuyển đổi input từ 2D sang 3D (top-down view)
        movementDirection = new Vector3(joystickInput.x, 0f, joystickInput.y);
        isMoving = joystickInput.magnitude > 0.1f;
    }
    
    void HandleMovement()
    {
        
        if (!isMoving)
        {
            // Dừng nhân vật nếu không có input
            if (playerRigidbody)
            {
                playerRigidbody.velocity = new Vector3(0, playerRigidbody.velocity.y, 0);
            }
            return;
        }
        
        if (playerTransform.position.x < minX) {
            playerTransform.position = new Vector3(minX, playerTransform.position.y, playerTransform.position.z);
            if (playerRigidbody) playerRigidbody.velocity = new Vector3(0f, playerRigidbody.velocity.y, playerRigidbody.velocity.z);
        } else if (playerTransform.position.x > maxX) {
            playerTransform.position = new Vector3(maxX, playerTransform.position.y, playerTransform.position.z);
            if (playerRigidbody) playerRigidbody.velocity = new Vector3(0f, playerRigidbody.velocity.y, playerRigidbody.velocity.z);
        } else  if (playerTransform.position.z < minY) {
            playerTransform.position = new Vector3(playerTransform.position.x, playerTransform.position.y, minY);
            if (playerRigidbody) playerRigidbody.velocity = new Vector3(0f, playerRigidbody.velocity.y, playerRigidbody.velocity.z);
        } else if (playerTransform.position.z > maxY) {
            playerTransform.position = new Vector3(playerTransform.position.x, playerTransform.position.y, maxY);
            if (playerRigidbody) playerRigidbody.velocity = new Vector3(0f, playerRigidbody.velocity.y, playerRigidbody.velocity.z);
        } else{
            // Tính toán vận tốc di chuyển
            Vector3 targetVelocity = movementDirection * moveSpeed;

            // Giữ nguyên vận tốc theo trục Y (nếu có)
            if (playerRigidbody) {
                // Sử dụng Rigidbody để di chuyển mượt mà
                Vector3 velocity = playerRigidbody.velocity;
                velocity.x = targetVelocity.x;
                velocity.z = targetVelocity.z;
                playerRigidbody.velocity = velocity;
            }
            else {
                // Fallback về Transform nếu không có Rigidbody
                playerTransform.Translate(targetVelocity * Time.deltaTime, Space.World);
            }
        }
    }
    
    void HandleRotation()
    {
        if (playerBehavior && playerBehavior.IsShooting) {
            HandleRotateToTarget();
        }
        else {
            HandleRotateToMovementDirection();
        }

        return;

        void HandleRotateToMovementDirection() {
            if (!isMoving) return;
        
            // Tính toán góc xoay dựa trên hướng di chuyển
            Quaternion targetRotation = Quaternion.LookRotation(movementDirection);
        
            if (smoothRotation)
            {
                // Xoay mượt mà
                playerTransform.rotation = Quaternion.Slerp(playerTransform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }
            else
            {
                // Xoay ngay lập tức
                playerTransform.rotation = targetRotation;
            }
        }
        
        void HandleRotateToTarget() {
            if (!playerBehavior || !playerBehavior.IsShooting || !playerBehavior.TargetDetector) return;
            
            var target = playerBehavior.TargetDetector.FirstDetectedTarget.GetGameObject();
            Vector3 direction = target.transform.position - playerTransform.position;
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            
            if (smoothRotation)
            {
                // Xoay mượt mà
                playerTransform.rotation = Quaternion.Slerp(playerTransform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }
            else
            {
                // Xoay ngay lập tức
                playerTransform.rotation = targetRotation;
            }
        }
    }
    
    void HandleAnimation()
    {
        if (!characterGraphicsBehavior) return;
        
        // Cập nhật animation parameters
        // float speed = joystickInput.magnitude * moveSpeed;
        if (isMoving) {
            characterGraphicsBehavior.EnableMovingAnimation();
        }
        else {
            characterGraphicsBehavior.DisableMovingAnimation();
        }
        
        // if (!string.IsNullOrEmpty(speedParameter))
        // {
        //     playerAnimator.SetFloat(speedParameter, speed);
        // }
        //
        // if (!string.IsNullOrEmpty(isMovingParameter))
        // {
        //     playerAnimator.SetBool(isMovingParameter, isMoving);
        // }
    }
    
    // Public methods để điều khiển từ bên ngoài
    public void SetMoveSpeed(float speed)
    {
        moveSpeed = speed;
    }
    
    public void SetRotationSpeed(float speed)
    {
        rotationSpeed = speed;
    }
    
    public Vector3 GetMovementDirection()
    {
        return movementDirection;
    }
    
    public bool IsMoving()
    {
        return isMoving;
    }
    
    public float GetCurrentSpeed()
    {
        return joystickInput.magnitude * moveSpeed;
    }
    
    // Method để teleport nhân vật đến vị trí mới
    public void TeleportTo(Vector3 position)
    {
        if (playerRigidbody != null)
        {
            playerRigidbody.MovePosition(position);
        }
        else
        {
            playerTransform.position = position;
        }
    }
    
    // Method để dừng nhân vật hoàn toàn
    public void StopMovement()
    {
        if (playerRigidbody != null)
        {
            playerRigidbody.velocity = Vector3.zero;
        }
        isMoving = false;
    }
}
