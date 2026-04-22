import { AuthenticatedSocket } from '../../types';
import { Server } from 'socket.io';
import { sendDiscordNotification } from '../../discordConnector';
import { GameDataService } from '../../services/userDataServices';
import { sendMessage } from '../../teleConnector';

export class GameController {
    private socketId: string;
    private userId: string;
    private startTime: number;
    private isActive: boolean;
    private socket: AuthenticatedSocket;
    private io: Server;

    private isPvp: boolean = false;
    
    // Thời gian tối thiểu cho một game (tính bằng milliseconds)
    private static readonly MIN_GAME_DURATION = 5000; // 5 giây
    private static readonly MIN_OFFSET_DIFF = 2; // 5 giây
    private static readonly TIME_PVP = 60;
    private static readonly BODY_COUNT_TO_WIN = 2;
    private static readonly LEVEL_REWARD = process.env.LEVEL_REWARD || 99;
    
    // Thuộc tính để mô phỏng di chuyển vật thể Unity
    private objectPosition: { x: number; y: number; z: number } = { x: 0, y: 0, z: 0 };
    private objectVelocity: { x: number; y: number; z: number } = { x: 0, y: 0, z: 4 }; // Vận tốc y = 4
    private lastUpdateTime: number = 0;
    private updateInterval: NodeJS.Timeout | null = null;

    private offSetZ: number | null = null; // Khi bắt đầu chạy cho phép sai số giữa client với server
    private finishPos: number = 0;
    private earnBAA: number = 0;
    private bodyCount: number = 0;

    constructor(socket: AuthenticatedSocket, io: Server, isPvp: boolean, finishPos: number) {
        this.socket = socket;
        this.io = io;
        this.socketId = socket.id;
        this.userId = (socket as any).data.walletId || 'unknown';
        this.startTime = Date.now();
        this.isActive = true;
        this.isPvp = isPvp;
        this.finishPos = finishPos;
        this.objectPosition =  { x: 0, y: 0, z: 0 };
        this.bodyCount = 0;
        
        this.setupEventListeners();
        this.logGameStart();
        this.startObjectMovement();
    }

    private setupEventListeners(): void {
        // Xử lý event endGame
        this.socket.on('endGame', (gameData?: any) => {
            const isWin = JSON.parse(gameData).isWin;
            this.handleEndGame(false);
        });

        this.socket.on('earnCoin', (data?: any) => {
            this.earnBAA++;
        });

        this.socket.on('enemyDie', (data?: any) => {
             this.bodyCount++;
             if(this.isPvp && this.bodyCount >= GameController.BODY_COUNT_TO_WIN){
                this.handleEndGame(true);
             }
        });

        this.socket.on('stopMove', (data?: any) => {
            this.stopObjectMovement();
        });

        this.socket.on('startMove', (data?: any) => {
            this.startObjectMovement();
        });

        // Xử lý khi client disconnect
        this.socket.on('disconnect', () => {
            this.handleDisconnect();
        });

        // Xử lý lỗi socket
        this.socket.on('error', (error) => {
            this.handleError(error);
        });

        this.socket.on('playerStatUpdate', (data)=>{
            this.detectFaultPosition(data);
        });

    }

    private logGameStart(): void {
        console.log(`Game started for user ${this.userId} with socket ${this.socketId}`);
        
        // Emit confirmation về client
        this.socket.emit('gameStarted', {
            success: true,
            message: 'Game started successfully',
            gameId: this.socketId,
            maxTime: this.isPvp ? GameController.TIME_PVP : 0
        });
    }

    private async handleEndGame(isWin: boolean): Promise<void> {
        if (!this.isActive) {
            this.socket.emit('gameResult', {
                success: false,
                message: 'No active game session found',
                fault: true
            });
            return;
        }
        this.stopObjectMovement();

        // Tính thời gian chơi
        const endTime = Date.now();
        const gameDuration = endTime - this.startTime;
        
        // Kiểm tra nếu game quá ngắn thì đánh dấu là fault
        const isFault = gameDuration < GameController.MIN_GAME_DURATION || this.finishPos < 90;
        
        const userData = await GameDataService.getUserData(this.socket.data.walletId);
        
        if (!userData || !isWin || isFault) {
            this.socket.emit('gameResult', {
                success: false,
                message: `isWin: ${isWin} -- isFault: ${isFault}`,
                fault: true
            });
            return;;
        }

        
        if(!this.isPvp){
            //userData.DAA += 20;
            userData.level++;
            if(userData.level == GameController.LEVEL_REWARD)
                sendMessage(`🎉 User ${userData.walletAddress} đã đạt level ${GameController.LEVEL_REWARD}!`);
        }
        const isSuccess = await GameDataService.updateUserData(this.socket.data.walletId, {  level: userData.level });

            // Tạo kết quả game
        const gameResult = {
            success: true,
            gameId: this.socketId,
            userId: this.userId,
            duration: gameDuration,
            fault: isFault,
            message: isFault ? 'Game ended too quickly - marked as fault' : 'Game completed successfully',
            userData: userData,
            gameMode: this.isPvp ? 'PVP' : 'PVE',
            BAAearned: this.isPvp? 0 : this.earnBAA + 1
        };
        
          // Emit kết quả về client
        this.socket.emit('gameResult', gameResult);
        
        // Log kết quả
        console.log(`Game ended for user ${this.userId}:`, {
            duration: gameDuration,
            fault: isFault,
            //gameResult
        });
        
        // Gửi thông báo Discord nếu có fault
        if (isFault) {
            sendDiscordNotification(`⚠️ Game fault detected for user ${this.userId} - Duration: ${gameDuration}ms`);
        }
        
        // Đánh dấu game không còn active
        this.isActive = false;
    }

    private handleDisconnect(): void {
        if (this.isActive) {
            // Tính thời gian chơi nếu game đang active
            const endTime = Date.now();
            const gameDuration = endTime - this.startTime;
            
            // Đánh dấu là fault vì disconnect đột ngột
            console.log(`User ${this.userId} disconnected during active game - Duration: ${gameDuration}ms`);
            
            // Gửi thông báo Discord về disconnect
            sendDiscordNotification(`🔌 User ${this.userId} disconnected during active game - Duration: ${gameDuration}ms`);
            
            // Đánh dấu game không còn active
            this.isActive = false;
        }
    }

    private handleError(error: any): void {
        console.error(`Socket error for user ${this.userId}:`, error);
        this.isActive = false;
    }

    // Public methods để truy cập thông tin game
    public getSocketId(): string {
        return this.socketId;
    }

    public getUserId(): string {
        return this.userId;
    }

    public getStartTime(): number {
        return this.startTime;
    }

    public isGameActive(): boolean {
        return this.isActive;
    }

    public getGameDuration(): number {
        return Date.now() - this.startTime;
    }

    // Method để force end game (dùng khi cần cleanup)
    public forceEndGame(): void {
        if (this.isActive) {
            this.handleEndGame(false);
        }
    }

    // Method để cleanup resources
    public cleanup(): void {
        this.isActive = false;
        this.stopObjectMovement();
        this.objectPosition = { x: 0, y: 0, z: 0 };
        // Remove event listeners nếu cần
        
        this.socket.removeAllListeners('earnCoin');
        this.socket.removeAllListeners('endGame');
        this.socket.removeAllListeners('disconnect');
        this.socket.removeAllListeners('error');
        this.socket.removeAllListeners('playerStatUpdate');
        this.socket.removeAllListeners('startMove');
        this.socket.removeAllListeners('stopMove');
        this.socket.removeAllListeners('enemyDie');
    }

    // ========== METHODS CHO DI CHUYỂN VẬT THỂ UNITY ==========

    private detectFaultPosition(data: string ){
        const clientPos =   JSON.parse(data);
       
        this.offSetZ = this.offSetZ ?? Math.abs(clientPos.z - this.objectPosition.z);
        
        const diff = Math.abs(clientPos.z - this.objectPosition.z) - this.offSetZ;
        if(diff > GameController.MIN_OFFSET_DIFF){
            console.error(`Found a fault on positon!\n
                ${clientPos.z} - ${this.objectPosition.z} \n
                allow offset: ${this.offSetZ}`);

            return;
        }
    }

    /**
     * Bắt đầu di chuyển tự động vật thể với vận tốc y = 4
     */
    private startObjectMovement(): void {
        if (this.updateInterval) {
            clearInterval(this.updateInterval);
        }

        this.lastUpdateTime = Date.now();
        
        // Cập nhật vị trí mỗi 16ms (60 FPS) giống Unity
        this.updateInterval = setInterval(() => {
            this.updateObjectPosition();
        }, 16);

        console.log(`Started object movement for user ${this.userId} with velocity y = ${this.objectVelocity.y}`);
        
    }

    /**
     * Dừng di chuyển tự động vật thể
     */
    private stopObjectMovement(): void {
        if (this.updateInterval) {
            clearInterval(this.updateInterval);
            this.updateInterval = null;
        }

        console.log(`Stopped object movement for user ${this.userId}`);
       
    }

    /**
     * Cập nhật vị trí vật thể theo thời gian (mô phỏng Unity Update)
     */
    private updateObjectPosition(): void {
        const currentTime = Date.now();
        const deltaTime = (currentTime - this.lastUpdateTime) / 1000; // Chuyển đổi sang giây
        
        // Cập nhật vị trí theo công thức: position += velocity * deltaTime
        this.objectPosition.x += this.objectVelocity.x * deltaTime;
        this.objectPosition.y += this.objectVelocity.y * deltaTime; 
        this.objectPosition.z += this.objectVelocity.z * deltaTime;
        
        this.lastUpdateTime = currentTime;

        if(!this.isPvp && this.offSetZ && this.objectPosition.z - this.offSetZ > this.finishPos){
            this.handleEndGame(true);
        }

        const gameDuration = (currentTime - this.startTime) / 1000;
        if(this.isPvp && gameDuration > GameController.TIME_PVP){
            this.handleEndGame(false);
        }

        // Gửi vị trí cập nhật về client
       // this.sendObjectPosition();
    }

    /**
     * Gửi vị trí hiện tại của vật thể về Unity client
     */
    private sendObjectPosition(): void {
        this.socket.emit('objectPositionUpdate', {
            position: this.objectPosition,
            velocity: this.objectVelocity,
            timestamp: Date.now()
        });
    }

    /**
     * Lấy vị trí hiện tại của vật thể
     */
    public getObjectPosition(): { x: number; y: number; z: number } {
        return { ...this.objectPosition };
    }

    /**
     * Lấy vận tốc hiện tại của vật thể
     */
    public getObjectVelocity(): { x: number; y: number; z: number } {
        return { ...this.objectVelocity };
    }

    /**
     * Đặt vận tốc mới cho vật thể
     */
    public setObjectVelocity(velocity: { x?: number; y?: number; z?: number }): void {
        if (velocity.x !== undefined) this.objectVelocity.x = velocity.x;
        if (velocity.y !== undefined) this.objectVelocity.y = velocity.y;
        if (velocity.z !== undefined) this.objectVelocity.z = velocity.z;
        
        console.log(`Object velocity updated for user ${this.userId}:`, this.objectVelocity);
    }
}
