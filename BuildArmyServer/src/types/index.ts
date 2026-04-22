import { Socket } from 'socket.io';


export interface ApiResponse {
    success: boolean;
    message: string;
    data?: any;
}

export interface AuthenticatedSocket extends Socket {
    userId?: string;
    username?: string;
}
