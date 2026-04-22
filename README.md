# Build-An-Army

Build-An-Army là project game Unity có các mode chính gồm gameplay chạy màn, PVP và WorldBoss, kết hợp backend Node.js/Socket.IO để xử lý các luồng realtime, dữ liệu người chơi, xác thực và tích hợp Web3.

## 1) Mục tiêu dự án

- Client Unity chịu trách nhiệm gameplay, UI, camera, animation, VFX, điều khiển nhân vật và vòng đời trận đấu.
- BuildArmyServer chịu trách nhiệm API, xác thực, socket realtime, sticky session qua Redis, và các dịch vụ dữ liệu cho mini app/server play.
- Kiến trúc tách rõ phần game loop và phần online services để dễ mở rộng mode mới như WorldBoss.

## 2) Cấu trúc tổng quan

### Client Unity

- Core gameplay scripts: [Assets/_Project Files/Game/Scripts](Assets/_Project%20Files/Game/Scripts)
- Main controller: [Assets/_Project Files/Game/Scripts/Controllers/GameController.cs](Assets/_Project%20Files/Game/Scripts/Controllers/GameController.cs)
- Level/Spawn/Pools: [Assets/_Project Files/Game/Scripts/Level](Assets/_Project%20Files/Game/Scripts/Level)
- Scenes chính: [Assets/_Project Files/Game/Scenes](Assets/_Project%20Files/Game/Scenes)

### WorldBoss module

- UI và data flow WorldBoss: [Assets/WorldBoss/Game/Scripts/UI/Pages/UIWorldBoss.cs](Assets/WorldBoss/Game/Scripts/UI/Pages/UIWorldBoss.cs)
- Combat boss behavior: [Assets/K2V/Scripts/Gameplay/Bosses](Assets/K2V/Scripts/Gameplay/Bosses)
- Adapter tương thích target/damage: [Assets/K2V/Scripts/Squad Shooter Exclusives/WorldBossEnemyBehaviour.cs](Assets/K2V/Scripts/Squad%20Shooter%20Exclusives/WorldBossEnemyBehaviour.cs)

### Backend Node.js

- Backend root: [BuildArmyServer](BuildArmyServer)
- Entry point server: [BuildArmyServer/src/server.ts](BuildArmyServer/src/server.ts)
- Routes: [BuildArmyServer/src/routes](BuildArmyServer/src/routes)
- Services realtime: [BuildArmyServer/src/services](BuildArmyServer/src/services)
- Game controller: [BuildArmyServer/src/controllers/game/GameController.ts](BuildArmyServer/src/controllers/game/GameController.ts)
- WorldBoss controller: [BuildArmyServer/src/controllers/game/WorldBossController.ts](BuildArmyServer/src/controllers/game/WorldBossController.ts)
- Runtime scripts: [BuildArmyServer/package.json](BuildArmyServer/package.json)

## 3) Flow toàn bộ project

## 3.1 Startup flow (Client)

1. Unity load scene khởi tạo hoặc menu.
2. [GameController.cs](Assets/_Project%20Files/Game/Scripts/Controllers/GameController.cs#L37) gọi init toàn hệ thống: UI, camera, audio, skins, levels, particles.
3. [GameController.cs](Assets/_Project%20Files/Game/Scripts/Controllers/GameController.cs#L70) mở UIMainMenu và nạp level preview nếu bật cấu hình.

Kết quả: game vào trạng thái chờ người chơi chọn mode.

## 3.2 Main gameplay flow (run-based)

1. Người chơi bấm Start.
2. [GameController.cs](Assets/_Project%20Files/Game/Scripts/Controllers/GameController.cs#L81) gửi event startGame qua networking peer.
3. [LevelController](Assets/_Project%20Files/Game/Scripts/Level/LevelController.cs) nạp LevelData, camera data, movement mode, spawn toàn bộ entity.
4. [PlayerBehavior](Assets/_Project%20Files/Game/Scripts/Gameplay/Player/PlayerBehavior.cs) khởi tạo squad, target detector, stat modifiers.
5. Trong trận:
	- Character di chuyển và bắn theo target detector.
	- Bullet xử lý va chạm qua [BulletBehavior.cs](Assets/_Project%20Files/Game/Scripts/Gameplay/Gun/Bullet/BulletBehavior.cs).
	- Enemy/Obstacle/Gate cập nhật trạng thái và drop.
6. Kết trận:
	- Thua: [GameController.cs](Assets/_Project%20Files/Game/Scripts/Controllers/GameController.cs#L151) gọi UIGameOver.
	- Thắng: [GameController.cs](Assets/_Project%20Files/Game/Scripts/Controllers/GameController.cs#L182) gọi UIComplete.

Kết quả: đóng vòng lặp một màn, quay lại main menu hoặc sang màn tiếp theo.

## 3.3 WorldBoss flow

1. UI WorldBoss mở qua [UIWorldBoss.cs](Assets/WorldBoss/Game/Scripts/UI/Pages/UIWorldBoss.cs).
2. Khi mở UI, client gọi API `api/worldBoss/getData` trong [UIWorldBoss.cs](Assets/WorldBoss/Game/Scripts/UI/Pages/UIWorldBoss.cs) để lấy HP, thời gian bắt đầu và bảng xếp hạng hiện tại.
3. Khi bấm play WorldBoss:
	- UI gọi `CallDeposit("20", "901", "WLD", ...)` để xác nhận phí vào trận. Mã `901` hiện đang được dùng làm payload nghiệp vụ cho flow WorldBoss.
	- [GameController.cs](Assets/_Project%20Files/Game/Scripts/Controllers/GameController.cs#L111) gọi StartWorldBossMode.
	- [LevelController.cs](Assets/_Project%20Files/Game/Scripts/Level/LevelController.cs#L73) gọi LoadWorldBossLevel.
4. Khi client gửi `startGame` với cờ `isWorldBoss`, backend join socket vào room chung và trả snapshot HP đầu tiên từ [handleGamePlayEvents.ts](BuildArmyServer/src/services/handleGamePlayEvents.ts).
5. Hệ thống spawn boss bằng nhánh riêng trong [LevelSpawner.cs](Assets/_Project%20Files/Game/Scripts/Level/LevelSpawner.cs#L35), tránh phụ thuộc pool EnemyBehavior truyền thống.
6. Boss target và shoot:
	- [BossBehaviour.cs](Assets/K2V/Scripts/Gameplay/Bosses/BossBehaviour.cs) resolve target runtime và fallback spawn bullet nếu animation event không trigger.
	- [BossBullet.cs](Assets/K2V/Scripts/Gameplay/Bosses/BossBullet.cs) bay theo hướng target snapshot.
7. Player gây damage boss qua ITargetable:
	- [BulletBehavior.cs](Assets/_Project%20Files/Game/Scripts/Gameplay/Gun/Bullet/BulletBehavior.cs#L77)
	- [WorldBossEnemyBehaviour.cs](Assets/K2V/Scripts/Squad%20Shooter%20Exclusives/WorldBossEnemyBehaviour.cs#L53)
8. Mỗi hit hợp lệ sẽ emit `worldBossHit` lên server. Backend trừ HP boss trong [WorldBossController.ts](BuildArmyServer/src/controllers/game/WorldBossController.ts), sau đó broadcast `worldBossHpUpdated` cho tất cả người chơi trong room; nếu HP về `0` thì broadcast thêm `worldBossDefeated`.
9. UI WorldBoss và boss runtime cùng lắng nghe event realtime để cập nhật thanh HP, ranking và popup kết thúc.

### Sơ đồ WorldBoss E2E

```mermaid
flowchart TD
	A[Player bấm Play WorldBoss\nUIWorldBoss.OnPlayAgainButtonClicked] --> B[CallDeposit amount=20, payload=501, token=WLD]
	B -->|Success| C[Nhận result.hash + result.amout]
	C --> D[StartWorldBossBattle(txHash, betAmount)]
	D --> E[GameController.StartWorldBossMode(wldBet, depositTxHash)]
	E --> F[Emit startGame payload\nisWorldBoss=true, wldBet, depositTxHash]

	F --> G[Server handleGamePlayEvents nhận startGame]
	G --> H[Join room worldboss_room]
	H --> I[registerDepositContribution(wldBet, depositTxHash)]
	I --> J[Deduplicate theo tx hash\nKhông cộng trùng]
	I --> K[Update totalRewardPool]
	G --> L[Emit worldBossHpUpdated snapshot ban đầu]

	M[Trong trận: player bắn boss] --> N[Client emit worldBossHit(damage)]
	N --> O[WorldBossController.applyHit]
	O --> P[Trừ HP + cộng damage vào ranking]
	P --> Q[Broadcast worldBossHpUpdated cho cả room]

	Q --> R{HP <= 0?}
	R -->|No| M
	R -->|Yes| S[finalizeSession]

	S --> T[Khóa session isSessionEnding]
	T --> U[buildFullRanking theo damage]
	U --> V[buildRewardDistribution từ totalRewardPool\ntrọng số 1/rank]
	V --> W[Tạo claim request từng player đủ điều kiện]
	W --> X[requestClaimToken -> createClaimRequest]

	X --> Y[Broadcast worldBossDefeated + worldBossSessionEnded]
	Y --> Z[Cleanup session sockets/gameControllers]
	Z --> AA[Reset boss state cho session kế tiếp]

	Y --> AB[Client UIWorldBoss nhận event\nCập nhật HP/ranking + popup kết thúc]
```

Kết quả: WorldBoss có luồng vận hành riêng nhưng vẫn gắn vào hạ tầng gameplay chung.

## 3.4 PVP flow (mức tổng quan)

- Dự án có các scene PVP trong [Assets/_Project Files/Game/Scenes](Assets/_Project%20Files/Game/Scenes).
- Khi vào mode PVP, luồng gameplay vẫn đi qua các controller chung nhưng dữ liệu trận và đồng bộ mạng đi qua layer networking peer/socket.

## 3.5 Backend flow

1. Server khởi động tại [server.ts](BuildArmyServer/src/server.ts):
	- Load env, init Express, init Socket.IO.
	- Cấu hình CORS, middleware log, static files.
	- Cấu hình Redis adapter cho socket sticky-session nếu khả dụng.
2. API routes:
	- Auth Telegram: [authTelegramRouter.ts](BuildArmyServer/src/routes/authTelegramRouter.ts)
	- Crypto public API: [cryptoPublicRouter.ts](BuildArmyServer/src/routes/cryptoPublicRouter.ts)
	- User data API (auth): [usersDataRouter.ts](BuildArmyServer/src/routes/usersDataRouter.ts)
3. Socket flow:
	- Auth socket token middleware.
	- Connection handler trong services socket.
	- Gameplay events xử lý trong [handleGamePlayEvents.ts](BuildArmyServer/src/services/handleGamePlayEvents.ts).
4. Health/ops:
	- Endpoint health và server info cho load balancer.
	- Graceful shutdown đóng Redis và HTTP server.

Kết quả: backend sẵn sàng cho scale-out theo mô hình nhiều instance.

## 4) Dòng dữ liệu chính

1. User input ở client -> Gameplay controllers -> entity state.
2. Gameplay events quan trọng -> networking peer/socket -> backend services.
3. Với WorldBoss, damage được gom về một room realtime chung để mọi client nhận cùng snapshot HP/ranking.
4. Backend xử lý auth/dữ liệu/realtime -> trả response hoặc push event về client.
5. UI phản ánh state mới (HP, timer, ranking, end game).

## 5) Cách chạy nhanh

### Unity Client

1. Mở project trong Unity đúng version team đang dùng.
2. Mở scene chính trong [Assets/_Project Files/Game/Scenes](Assets/_Project%20Files/Game/Scenes).
3. Bấm Play để chạy local.

### BuildArmyServer

1. Vào thư mục [BuildArmyServer](BuildArmyServer).
2. Cài dependency:

	npm install

3. Chạy dev:

	npm run dev

4. Server mặc định lắng nghe cổng theo env HTTP_PORT (fallback 3103).

Chi tiết deploy xem [BuildArmyServer/deploy-guide.md](BuildArmyServer/deploy-guide.md).

## 6) Lưu ý vận hành

- WorldBoss UI đã bật lại request backend trong [UIWorldBoss.cs](Assets/WorldBoss/Game/Scripts/UI/Pages/UIWorldBoss.cs) cho flow online.
- Flow realtime WorldBoss hiện đi qua `startGame` -> `worldBossHit` -> `worldBossHpUpdated/worldBossDefeated`; socket entry nằm ở [handleGamePlayEvents.ts](BuildArmyServer/src/services/handleGamePlayEvents.ts), state dùng chung nằm ở [WorldBossController.ts](BuildArmyServer/src/controllers/game/WorldBossController.ts).
- State WorldBoss đang được giữ in-memory trên server. Nếu chạy nhiều instance backend, cần đồng bộ state qua Redis hoặc một storage dùng chung để tránh lệch HP boss giữa các node.
- Debug logs combat đã được thêm ở bullet/boss để truy vết hit pipeline, cần tắt khi release để giảm noise console.
- Một số asset WorldBoss đang ở trạng thái thêm mới, nên xác nhận lại danh mục asset trước khi đóng gói bản phát hành.

## 7) Định hướng mở rộng

- Chuẩn hóa interface mode: Normal, PVP, WorldBoss dùng chung contract cho start/end match.
- Tách riêng config debug và config release cho combat logging.
- Đặt tên hằng số nghiệp vụ cho các payload deposit như `901` thay cho magic number trong UI.
- Nếu cần scale nhiều node, chuyển WorldBoss state từ memory sang Redis hoặc DB để giữ đồng bộ realtime.