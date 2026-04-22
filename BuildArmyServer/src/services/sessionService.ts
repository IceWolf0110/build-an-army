import { getRedisClients } from '../config/redis';

interface UserSession {
    userId: string;
    socketId: string;
    connectedAt: Date;
    lastActivity: Date;
    serverId: string;
}

export class SessionService {
    private static instance: SessionService;
    private redisClients: any;

    private constructor() {
        // Don't initialize Redis clients here - use lazy initialization
        this.redisClients = null;
    }

    private getRedisClients() {
        if (!this.redisClients) {
            this.redisClients = getRedisClients();
        }
        
        // Check if Redis clients are properly initialized
        if (!this.redisClients || !this.redisClients.pubClient) {
            throw new Error('Redis clients not initialized. Make sure createRedisAdapter() is called before using SessionService.');
        }
        
        return this.redisClients;
    }

    public static getInstance(): SessionService {
        if (!SessionService.instance) {
            SessionService.instance = new SessionService();
        }
        return SessionService.instance;
    }

    /**
     * Store user session in Redis
     */
    async storeSession(userId: string, socketId: string, serverId: string): Promise<void> {
        try {
            const session: UserSession = {
                userId,
                socketId,
                connectedAt: new Date(),
                lastActivity: new Date(),
                serverId
            };

            // Store session with TTL (24 hours)
            await this.getRedisClients().pubClient.setEx(
                `session:${userId}`,
                24 * 60 * 60, // 24 hours
                JSON.stringify(session)
            );

            // Store socket mapping
            await this.getRedisClients().pubClient.setEx(
                `socket:${socketId}`,
                24 * 60 * 60,
                JSON.stringify({ userId, serverId })
            );

            // Add to online users set
            await this.getRedisClients().pubClient.sAdd('online_users', userId);

            console.log(`✅ Session stored for user ${userId} on server ${serverId}`);
        } catch (error) {
            console.error('❌ Error storing session:', error);
            throw error;
        }
    }

    /**
     * Get user session from Redis
     */
    async getSession(userId: string): Promise<UserSession | null> {
        try {
            const sessionData = await this.getRedisClients().pubClient.get(`session:${userId}`);
            if (!sessionData) {
                return null;
            }
            return JSON.parse(sessionData);
        } catch (error) {
            console.error('❌ Error getting session:', error);
            return null;
        }
    }

    /**
     * Update session last activity
     */
    async updateSessionActivity(userId: string): Promise<void> {
        try {
            const session = await this.getSession(userId);
            if (session) {
                session.lastActivity = new Date();
                await this.getRedisClients().pubClient.setEx(
                    `session:${userId}`,
                    24 * 60 * 60,
                    JSON.stringify(session)
                );
            }
        } catch (error) {
            console.error('❌ Error updating session activity:', error);
        }
    }

    /**
     * Remove user session from Redis
     */
    async removeSession(userId: string, socketId: string): Promise<void> {
        try {
            // Remove session
            await this.getRedisClients().pubClient.del(`session:${userId}`);
            
            // Remove socket mapping
            await this.getRedisClients().pubClient.del(`socket:${socketId}`);
            
            // Remove from online users set
            await this.getRedisClients().pubClient.sRem('online_users', userId);

            console.log(`✅ Session removed for user ${userId}`);
        } catch (error) {
            console.error('❌ Error removing session:', error);
        }
    }

    /**
     * Get socket info by socket ID
     */
    async getSocketInfo(socketId: string): Promise<{ userId: string; serverId: string } | null> {
        try {
            const socketData = await this.getRedisClients().pubClient.get(`socket:${socketId}`);
            if (!socketData) {
                return null;
            }
            return JSON.parse(socketData);
        } catch (error) {
            console.error('❌ Error getting socket info:', error);
            return null;
        }
    }

    /**
     * Get all online users
     */
    async getOnlineUsers(): Promise<string[]> {
        try {
            return await this.getRedisClients().pubClient.sMembers('online_users');
        } catch (error) {
            console.error('❌ Error getting online users:', error);
            return [];
        }
    }

    /**
     * Check if user is online
     */
    async isUserOnline(userId: string): Promise<boolean> {
        try {
            return await this.getRedisClients().pubClient.sIsMember('online_users', userId);
        } catch (error) {
            console.error('❌ Error checking user online status:', error);
            return false;
        }
    }

    /**
     * Get server ID for a user (for sticky session)
     */
    async getServerForUser(userId: string): Promise<string | null> {
        try {
            const session = await this.getSession(userId);
            return session?.serverId || null;
        } catch (error) {
            console.error('❌ Error getting server for user:', error);
            return null;
        }
    }

    /**
     * Clean up expired sessions (can be called periodically)
     */
    async cleanupExpiredSessions(): Promise<void> {
        try {
            const onlineUsers = await this.getOnlineUsers();
            let cleanedCount = 0;

            for (const userId of onlineUsers) {
                const session = await this.getSession(userId);
                if (!session) {
                    // Session doesn't exist, remove from online users
                    await this.getRedisClients().pubClient.sRem('online_users', userId);
                    cleanedCount++;
                }
            }

            if (cleanedCount > 0) {
                console.log(`🧹 Cleaned up ${cleanedCount} expired sessions`);
            }
        } catch (error) {
            console.error('❌ Error cleaning up expired sessions:', error);
        }
    }
}

export default SessionService;
