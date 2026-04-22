import express from 'express';
import { Request, Response } from 'express';
import crypto from 'crypto';
import { URLSearchParams } from 'url';
import { utils } from '../utils';
import { GameDataService } from '../services/userDataServices';
import { userExists } from '../db/couchbaseClient';

const router = express.Router(); 

router.get('/nonce', async (req, res) => {

    const nonce = crypto.randomUUID().replace(/-/g, "");

    res.json({
        success: true,
        data: {
            nonce: nonce
        }
    });
}); 

router.post('/', async (req: Request, res: Response) => {
    try {
 
        const { walletAddress } = req.body;

       
        if (!walletAddress) {
            return res.status(400).json({
                success: false,
                message: `❌ Wallet address is required`
            });
        }

        var userData;
        console.log('walletAddress', walletAddress);
        if(!await userExists(walletAddress)){
            userData = await GameDataService.createAndSaveUser(walletAddress);
        }
        
        userData = await GameDataService.getUserData(walletAddress);
       
        // Generate JWT token
        const token = utils.tokenEncode( {walletId: walletAddress});

        // Return success with token and user data
        res.json({
            success: true,
            message: 'Authentication successful',
            data: {
                jwt: token, 
                userData: userData
            }
        });

    } catch (error) {
        console.error('❌ Error in Telegram authentication:', error);
        res.status(500).json({
            success: false,
            message: '❌ Authentication failed'
        });
    }
});

export default router; 