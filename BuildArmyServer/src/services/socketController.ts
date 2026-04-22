import { AuthenticatedSocket } from '../types';
import SessionService from './sessionService';
import dotenv from "dotenv"; 

dotenv.config();

/*
* Handle when user connect and disconnect to server
*/
export var usersOnline: any[] = [];
const sessionService = SessionService.getInstance();

// Get server ID (you can use environment variable or generate unique ID)
const SERVER_ID = process.env.SERVER_ID || `server-${process.pid}-${Date.now()}`;

export const handleSocketConnection = async(socket: AuthenticatedSocket) => {
    console.log(`User connected: ${socket.id}`);

    // Store session in Redis for sticky session support
    if (socket.data && socket.data.userId) {
        try {
            await sessionService.storeSession(
                socket.data.userId, 
                socket.id, 
                SERVER_ID
            );
            
            // Add to local online users array
            const userIndex = usersOnline.findIndex(u => u.userId === socket.data.userId);
            if (userIndex === -1) {
                usersOnline.push({
                    userId: socket.data.userId,
                    socketId: socket.id,
                    serverId: SERVER_ID,
                    connectedAt: new Date()
                });
            }

            // Broadcast user connected event to all clients
            socket.broadcast.emit('user_connected', {
                userId: socket.data.userId,
                socketId: socket.id,
                serverId: SERVER_ID
            });

            // Send current online users to the newly connected user
            const onlineUsers = await sessionService.getOnlineUsers();
            socket.emit('online_users', onlineUsers);

            console.log(`✅ User ${socket.data.userId} session stored on server ${SERVER_ID}`);
        } catch (error) {
            console.error('❌ Error storing user session:', error);
        }
    }

    // Handle user activity (for session management)
    socket.on('user_activity', async () => {
        if (socket.data && socket.data.userId) {
            await sessionService.updateSessionActivity(socket.data.userId);
        }
    });

    // Handle disconnect
    socket.on('disconnect', async (reason) => {
        console.log(`User disconnected: ${socket.id}, reason: ${reason}`);
        
        if (socket.data && socket.data.userId) {
            try {
                // Remove session from Redis
                await sessionService.removeSession(socket.data.userId, socket.id);
                
                // Remove from local online users array
                usersOnline = usersOnline.filter(u => u.userId !== socket.data.userId);
                
                // Broadcast user disconnected event
                socket.broadcast.emit('user_disconnected', {
                    userId: socket.data.userId,
                    socketId: socket.id,
                    serverId: SERVER_ID
                });

                console.log(`✅ User ${socket.data.userId} session removed from server ${SERVER_ID}`);
            } catch (error) {
                console.error('❌ Error removing user session:', error);
            }
        }
    });

    // Handle connection errors
    socket.on('error', (error) => {
        console.error(`Socket error for ${socket.id}:`, error);
    });
}; 