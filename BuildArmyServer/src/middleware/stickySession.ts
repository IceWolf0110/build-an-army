import { Request, Response, NextFunction } from 'express';
import SessionService from '../services/sessionService';

interface StickySessionRequest extends Request {
    userSession?: {
        userId: string;
        serverId: string;
        socketId?: string;
    };
}

/**
 * Middleware to handle sticky session routing
 * This ensures users are directed to the correct server instance
 */
export const stickySessionMiddleware = async (
    req: StickySessionRequest, 
    res: Response, 
    next: NextFunction
) => {
    try {
        // Skip if no user authentication
        if (!req.userSession || !req.userSession.userId) {
            return next();
        }

        const userId = req.userSession.userId;
        const sessionService = SessionService.getInstance();
        
        // Check if user has an active session
        const session = await sessionService.getSession(userId);
        
        if (session) {
            // User has an active session
            req.userSession = {
                userId: session.userId,
                serverId: session.serverId,
                socketId: session.socketId
            };

            // Add headers to indicate session info (for load balancer)
            res.setHeader('X-Session-Server', session.serverId);
            res.setHeader('X-User-Session', 'active');
            
            console.log(`📌 Sticky session: User ${userId} routed to server ${session.serverId}`);
        } else {
            // No active session, user can connect to any server
            res.setHeader('X-User-Session', 'none');
            console.log(`🆕 New session: User ${userId} can connect to any server`);
        }

        next();
    } catch (error) {
        console.error('❌ Error in sticky session middleware:', error);
        // Continue without sticky session if Redis fails
        next();
    }
};

/**
 * Middleware to check if user should be routed to specific server
 * Returns 503 if user should be on different server
 */
export const enforceStickySession = async (
    req: StickySessionRequest, 
    res: Response, 
    next: NextFunction
) => {
    try {
        const currentServerId = process.env.SERVER_ID || `server-${process.pid}`;
        
        // Skip if no user session
        if (!req.userSession) {
            return next();
        }

        // If user has session on different server, return redirect info
        if (req.userSession.serverId !== currentServerId) {
            return res.status(503).json({
                error: 'User session is on different server',
                redirectTo: req.userSession.serverId,
                currentServer: currentServerId,
                message: 'Please reconnect to maintain session continuity'
            });
        }

        next();
    } catch (error) {
        console.error('❌ Error enforcing sticky session:', error);
        next();
    }
};

/**
 * Get server info for load balancer
 */
export const getServerInfo = (req: Request, res: Response) => {
    const serverId = process.env.SERVER_ID || `server-${process.pid}`;
    const serverInfo = {
        serverId,
        pid: process.pid,
        uptime: process.uptime(),
        memory: process.memoryUsage(),
        timestamp: new Date().toISOString()
    };

    res.json(serverInfo);
};

/**
 * Health check endpoint with session info
 */
export const healthCheck = async (req: Request, res: Response) => {
    try {
        const sessionService = SessionService.getInstance();
        const onlineUsers = await sessionService.getOnlineUsers();
        
        const health = {
            status: 'healthy',
            serverId: process.env.SERVER_ID || `server-${process.pid}`,
            timestamp: new Date().toISOString(),
            onlineUsers: onlineUsers.length,
            memory: process.memoryUsage(),
            uptime: process.uptime()
        };

        res.json(health);
    } catch (error) {
        console.error('❌ Health check error:', error);
        res.status(500).json({
            status: 'unhealthy',
            error: error instanceof Error ? error.message : 'Unknown error'
        });
    }
};
