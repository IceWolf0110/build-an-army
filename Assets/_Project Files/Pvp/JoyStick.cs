using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HuynnLib;

public class JoyStick : Singleton<JoyStick>
{
    [Header("Joystick UI")]
    [SerializeField] Transform Root, Pad;
    [SerializeField] float MaxR = 1;
    
    [Header("Settings")]
    [SerializeField] bool hideWhenNotUsed = true;
    [SerializeField] float deadZone = 0.1f;
    [SerializeField] bool useSmoothInput = true;
    [SerializeField] float smoothSpeed = 10f;

    Vector2 Origin = new Vector2(0,0);
    [SerializeField] bool _IsOriginSet = false;
    
    private Vector2 currentInput = Vector2.zero;
    private Vector2 smoothInput = Vector2.zero;
    
    // Events
    public System.Action<Vector2> OnJoystickMoved;
    public System.Action OnJoystickPressed;
    public System.Action OnJoystickReleased;
    
    // Start is called before the first frame update
    void Start()
    {
        // Ẩn joystick ban đầu nếu được bật
        if (hideWhenNotUsed && Root != null)
        {
            Root.gameObject.SetActive(false);
        }
    }

    // Update is called once per frame
    void Update()
    {
        ListenJoyStick();
        ReleaseTouch();
    }

    void ListenJoyStick(){
        // Kiểm tra touch input
        bool isTouching = false;
        Vector2 touchPosition = Vector2.zero;
        
        // Hỗ trợ cả mouse và touch
        if (Input.GetMouseButton(0))
        {
            isTouching = true;
            touchPosition = Input.mousePosition;
        }
        else if (Input.touchCount > 0)
        {
            isTouching = true;
            touchPosition = Input.GetTouch(0).position;
        }
        
        if (!isTouching)
            return;
            
        if (!_IsOriginSet){
            _IsOriginSet = true;
            Origin = touchPosition;
            if (Root != null)
            {
                Root.position = Origin;
                Root.gameObject.SetActive(true);
            }
            if (Pad != null)
            {
                Pad.transform.position = Origin;
            }
            
            // Trigger event
            OnJoystickPressed?.Invoke();
            return;
        }
        
        Vector2 currentTouch = touchPosition - Origin;
        if (currentTouch.magnitude <= MaxR){
            if (Pad != null)
            {
                Pad.transform.position = touchPosition;
            }
            currentInput = currentTouch;
        }
        else
        {
            float currentAngle = Mathf.Atan2(currentTouch.y, currentTouch.x);
            float X = Origin.x + MaxR * Mathf.Cos(currentAngle);
            float Y = Origin.y + MaxR * Mathf.Sin(currentAngle);
            
            if (Pad != null)
            {
                Pad.transform.position = new Vector2(X, Y);
            }
            
            currentInput = currentTouch.normalized * MaxR;
        }
        
        // Smooth input nếu được bật
        if (useSmoothInput)
        {
            smoothInput = Vector2.Lerp(smoothInput, currentInput, smoothSpeed * Time.deltaTime);
        }
        else
        {
            smoothInput = currentInput;
        }
        
        // Trigger event
        OnJoystickMoved?.Invoke(smoothInput);
    }

    void ReleaseTouch(){
        if (!_IsOriginSet)
            return;
            
        bool isReleased = false;
        
        // Kiểm tra mouse release
        if (Input.GetMouseButtonUp(0))
        {
            isReleased = true;
        }
        // Kiểm tra touch release
        else if (Input.touchCount == 0)
        {
            isReleased = true;
        }
        
        if (isReleased)
        {
            _IsOriginSet = false;
            currentInput = Vector2.zero;
            smoothInput = Vector2.zero;
            
            if (Root != null && hideWhenNotUsed)
            {
                Root.gameObject.SetActive(false);
            }
            
            // Reset pad position
            if (Pad != null)
            {
                Pad.transform.position = Origin;
            }
            
            // Trigger event
            OnJoystickReleased?.Invoke();
        }
    }

    public Vector2 GetJoyVector(){
        if (!_IsOriginSet)
            return Vector2.zero;
            
        Vector2 rawInput = useSmoothInput ? smoothInput : currentInput;
        
        // Áp dụng dead zone
        if (rawInput.magnitude < deadZone)
            return Vector2.zero;
            
        // Normalize và trả về
        return rawInput.normalized;
    }
    
    // Method để lấy raw input (không qua dead zone)
    public Vector2 GetRawJoyVector()
    {
        if (!_IsOriginSet)
            return Vector2.zero;
            
        return useSmoothInput ? smoothInput : currentInput;
    }
    
    // Method để kiểm tra joystick có đang được sử dụng không
    public bool IsJoystickActive()
    {
        return _IsOriginSet;
    }
    
    // Method để lấy magnitude của joystick (0-1)
    public float GetJoyMagnitude()
    {
        if (!_IsOriginSet)
            return 0f;
            
        Vector2 rawInput = useSmoothInput ? smoothInput : currentInput;
        return Mathf.Clamp01(rawInput.magnitude / MaxR);
    }
    
    // Method để thiết lập vị trí joystick
    public void SetJoystickPosition(Vector2 screenPosition)
    {
        Origin = screenPosition;
        if (Root != null)
        {
            Root.position = Origin;
        }
        if (Pad != null)
        {
            Pad.transform.position = Origin;
        }
    }
    
    // Method để hiển thị/ẩn joystick
    public void SetJoystickVisible(bool visible)
    {
        if (Root != null)
        {
            Root.gameObject.SetActive(visible);
        }
    }
}
