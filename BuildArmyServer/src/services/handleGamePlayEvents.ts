import { AuthenticatedSocket } from '../types';
import { Server } from 'socket.io';
import { GameController } from '../controllers/game/GameController';
import { WorldBossController } from '../controllers/game/WorldBossController';

const WORLD_BOSS_ROOM = 'worldboss_room';


// Map để quản lý các game controller
const gameSessions = new Map<string, GameController>();
const worldBossSessionSocketIds = new Set<string>();

const cleanupWorldBossSessions = async (io: Server) => {
    const sessionSocketIds = Array.from(worldBossSessionSocketIds);
    for (const socketId of sessionSocketIds) {
        const gameController = gameSessions.get(socketId);
        if (gameController) {
            gameController.cleanup();
            gameSessions.delete(socketId);
        }

        const currentSocket = io.sockets.sockets.get(socketId);
        currentSocket?.leave(WORLD_BOSS_ROOM);
    }

    worldBossSessionSocketIds.clear();
};

export const handleGamePlayEvents = (socket: AuthenticatedSocket, io: Server) => {
    
    // Xử lý event startGame
    socket.on('startGame', (data: string) => {
        const socketId = socket.id;
        
        // Kiểm tra xem đã có game session nào cho socket này chưa
        const existingGame = gameSessions.get(socketId);
        if (existingGame) {
            // Nếu đã có game session, cleanup trước khi tạo mới
            existingGame.cleanup();
            gameSessions.delete(socketId);
        }
        worldBossSessionSocketIds.delete(socketId);

        let dataParse: any;
        try {
            dataParse = JSON.parse(data);
        } catch (error) {
            console.error('Invalid startGame payload:', error);
            socket.emit('gameResult', {
                success: false,
                message: 'Invalid startGame payload',
                fault: true
            });
            return;
        }

        console.log(dataParse);
        const { isPvp, finishPos, isWorldBoss, wldBet, depositTxHash } = dataParse;

        if (isWorldBoss) {
            socket.join(WORLD_BOSS_ROOM);
            worldBossSessionSocketIds.add(socketId);
            WorldBossController.registerDepositContribution(wldBet, depositTxHash);
            socket.emit('worldBoss:hpUpdated', JSON.stringify(WorldBossController.getSnapshot()));
        }

        // Tạo game controller mới
        const gameController = new GameController(socket, io, isPvp, finishPos);
        
        // Lưu vào map
        gameSessions.set(socketId, gameController);
    });

    socket.on('client:dealDamage', async (data: unknown) => {
        if (!worldBossSessionSocketIds.has(socket.id)) {
            return;
        }

        const snapshot = WorldBossController.applyHit(socket, data);
        if (!snapshot) {
            return;
        }

        io.to(WORLD_BOSS_ROOM).emit('worldBoss:hpUpdated', JSON.stringify(snapshot));

        if (snapshot.currentBossHP <= 0) {
            const sessionResult = await WorldBossController.finalizeSession();
            const payload = sessionResult ?? snapshot;
            io.to(WORLD_BOSS_ROOM).emit('worldBoss:endGame', JSON.stringify(payload));
            io.to(WORLD_BOSS_ROOM).emit('worldBossSessionEnded', JSON.stringify(payload));
            await cleanupWorldBossSessions(io);
            WorldBossController.resetSession();
        }
    });
    
    // Xử lý khi client disconnect
    socket.on('disconnect', () => {
        socket.leave(WORLD_BOSS_ROOM);
        worldBossSessionSocketIds.delete(socket.id);
        const socketId = socket.id;
        const gameController = gameSessions.get(socketId);
        
        if (gameController) {
            // Cleanup game controller
            gameController.cleanup();
            gameSessions.delete(socketId);
        }
    });
    
    // Xử lý lỗi socket
    socket.on('error', (error : unknown) => {
        console.error(`Socket error for user ${socket.userId}:`, error);
        
        // Cleanup game controller nếu có
        const gameController = gameSessions.get(socket.id);
        if (gameController) {
            gameController.cleanup();
            gameSessions.delete(socket.id);
        }

        worldBossSessionSocketIds.delete(socket.id);
    });
};

// Utility function để lấy thông tin game controller
export const getGameController = (socketId: string): GameController | undefined => {
    return gameSessions.get(socketId);
};

// Utility function để lấy tất cả active game controllers
export const getAllActiveGameControllers = (): GameController[] => {
    return Array.from(gameSessions.values()).filter(controller => controller.isGameActive());
};

// Utility function để cleanup tất cả game controllers (dùng khi server shutdown)
export const cleanupAllGameControllers = (): void => {
    // Cleanup tất cả game controllers trước khi clear map
    gameSessions.forEach(controller => {
        controller.cleanup();
    });
    gameSessions.clear();
    worldBossSessionSocketIds.clear();
    WorldBossController.resetSession();
};

// Utility function để lấy số lượng game đang active
export const getActiveGameCount = (): number => {
    return Array.from(gameSessions.values()).filter(controller => controller.isGameActive()).length;
}; 