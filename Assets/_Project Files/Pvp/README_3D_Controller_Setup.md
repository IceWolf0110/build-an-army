# Hướng dẫn Setup 3D Top-Down Controller với Joystick

## Tổng quan
Hệ thống này bao gồm 3 script chính để tạo một controller 3D top-down hoàn chỉnh:
- `JoyStick.cs` - Điều khiển joystick ảo
- `PlayerController3D.cs` - Điều khiển nhân vật 3D
- `CameraFollow3D.cs` - Camera follow theo nhân vật

## 1. Setup PlayerController3D

### Bước 1: Tạo nhân vật
1. Tạo một GameObject mới trong scene
2. Đặt tên là "Player"
3. Thêm các component cần thiết:
   - `Rigidbody` (để vật lý di chuyển)
   - `Collider` (Capsule Collider khuyến nghị cho nhân vật)
   - `Animator` (nếu có animation)

### Bước 2: Attach Script
1. Thêm script `PlayerController3D` vào GameObject Player
2. Cấu hình các thông số trong Inspector:

#### Movement Settings:
- **Move Speed**: Tốc độ di chuyển (khuyến nghị: 5-10)
- **Rotation Speed**: Tốc độ xoay (khuyến nghị: 5-15)
- **Smooth Rotation**: Bật để xoay mượt mà

#### Player References:
- **Player Transform**: Tự động gán (hoặc kéo Player Transform vào)
- **Player Rigidbody**: Tự động gán (hoặc kéo Rigidbody vào)
- **Player Animator**: Tự động gán (hoặc kéo Animator vào)

#### Animation Parameters:
- **Speed Parameter**: Tên parameter cho tốc độ (ví dụ: "Speed")
- **Is Moving Parameter**: Tên parameter cho trạng thái di chuyển (ví dụ: "IsMoving")

### Bước 3: Cấu hình Rigidbody
1. Chọn Rigidbody component
2. Thiết lập:
   - **Mass**: 1
   - **Drag**: 5-10 (để dừng nhanh)
   - **Angular Drag**: 10-20
   - **Freeze Rotation**: Bật (để tránh nhân vật bị xoay do vật lý)

## 2. Setup CameraFollow3D

### Bước 1: Tạo Camera
1. Tạo một GameObject mới
2. Đặt tên là "Main Camera" hoặc "Follow Camera"
3. Thêm component `Camera`
4. Thêm script `CameraFollow3D`

### Bước 2: Cấu hình Camera
1. Chọn Camera GameObject
2. Cấu hình các thông số trong Inspector:

#### Target Settings:
- **Target**: Kéo Player Transform vào (hoặc để Auto Find Player = true)
- **Auto Find Player**: Bật để tự động tìm PlayerController3D

#### Follow Settings:
- **Offset**: Vị trí camera so với player (khuyến nghị: 0, 10, -10)
- **Follow Speed**: Tốc độ follow (khuyến nghị: 5-10)
- **Rotation Speed**: Tốc độ xoay camera (khuyến nghị: 3-8)
- **Follow Rotation**: Bật nếu muốn camera luôn nhìn vào player
- **Smooth Follow**: Bật để di chuyển mượt mà

#### Camera Settings:
- **Follow Camera**: Tự động gán Camera component
- **Field Of View**: Góc nhìn camera (khuyến nghị: 45-60)
- **Use Look Ahead**: Bật để camera dự đoán hướng di chuyển

#### Boundaries (Tùy chọn):
- **Use Boundaries**: Bật nếu muốn giới hạn vùng camera
- **Min/Max Boundary**: Thiết lập ranh giới

## 3. Setup JoyStick

### Bước 1: Tạo UI Joystick
1. Tạo Canvas mới (UI > Canvas)
2. Tạo một GameObject con trong Canvas
3. Đặt tên là "JoystickRoot"
4. Thêm Image component cho background joystick
5. Tạo GameObject con khác tên "JoystickPad"
6. Thêm Image component cho pad

### Bước 2: Attach Script
1. Thêm script `JoyStick` vào JoystickRoot
2. Cấu hình trong Inspector:

#### Joystick UI:
- **Root**: Kéo JoystickRoot Transform vào
- **Pad**: Kéo JoystickPad Transform vào
- **Max R**: Bán kính tối đa của joystick (khuyến nghị: 50-100)

#### Settings:
- **Hide When Not Used**: Bật để ẩn khi không sử dụng
- **Dead Zone**: Vùng chết (khuyến nghị: 0.1-0.2)
- **Use Smooth Input**: Bật để input mượt mà
- **Smooth Speed**: Tốc độ smooth (khuyến nghị: 10-20)

## 4. Cấu hình Animation (Tùy chọn)

### Nếu sử dụng Animator:
1. Tạo Animator Controller
2. Thiết lập các parameters:
   - **Speed** (Float): Cho tốc độ di chuyển
   - **IsMoving** (Bool): Cho trạng thái di chuyển
3. Tạo các animation states:
   - Idle: Khi không di chuyển
   - Walk/Run: Khi di chuyển
4. Thiết lập transitions dựa trên parameters

## 5. Testing và Debugging

### Kiểm tra hoạt động:
1. Play scene
2. Di chuyển chuột hoặc touch để test joystick
3. Kiểm tra nhân vật di chuyển theo input
4. Kiểm tra camera follow theo nhân vật

### Debug Console:
- Scripts sẽ log thông tin debug nếu cần
- Kiểm tra Console để xem lỗi

## 6. Tùy chỉnh nâng cao

### PlayerController3D:
```csharp
// Thay đổi tốc độ di chuyển
PlayerController3D.Instant.SetMoveSpeed(8f);

// Kiểm tra trạng thái di chuyển
bool isMoving = PlayerController3D.Instant.IsMoving();

// Lấy hướng di chuyển hiện tại
Vector3 direction = PlayerController3D.Instant.GetMovementDirection();
```

### CameraFollow3D:
```csharp
// Thay đổi offset camera
CameraFollow3D.Instant.SetOffset(new Vector3(0, 15, -15));

// Shake camera
CameraFollow3D.Instant.ShakeCamera(0.5f, 0.3f);

// Zoom camera
CameraFollow3D.Instant.ZoomCamera(45f, 1f);
```

### JoyStick:
```csharp
// Lắng nghe events
JoyStick.Instant.OnJoystickPressed += () => Debug.Log("Joystick Pressed");
JoyStick.Instant.OnJoystickReleased += () => Debug.Log("Joystick Released");

// Kiểm tra trạng thái
bool isActive = JoyStick.Instant.IsJoystickActive();
float magnitude = JoyStick.Instant.GetJoyMagnitude();
```

## 7. Lưu ý quan trọng

### Performance:
- Scripts được tối ưu cho mobile
- Sử dụng Singleton pattern để tránh duplicate
- Smooth input giúp giảm jitter

### Compatibility:
- Hỗ trợ cả mouse và touch input
- Tương thích với Unity 2020.3+
- Hoạt động trên tất cả platforms

### Troubleshooting:
1. **Nhân vật không di chuyển**: Kiểm tra Rigidbody và Collider
2. **Camera không follow**: Kiểm tra Target assignment
3. **Joystick không hoạt động**: Kiểm tra UI Canvas và EventSystem
4. **Animation không chạy**: Kiểm tra Animator Controller và parameters

## 8. Extensions

Bạn có thể mở rộng hệ thống bằng cách:
- Thêm sound effects khi di chuyển
- Tạo particle effects
- Thêm haptic feedback
- Implement dash/jump mechanics
- Thêm collision detection với obstacles

Chúc bạn thành công với project! 🎮
