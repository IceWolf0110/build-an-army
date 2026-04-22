import express from 'express';
import crypto from 'crypto';
import { ApiResponse } from '../types';
import GetClaimPayload from '../worldapp/GetClaimPayload';
const router = express.Router();

router.get('/nonce', async (req, res) => {

    const nonce = crypto.randomUUID().replace(/-/g, "");

    const response: ApiResponse = {
        success: true,
        message: "Nonce generated successfully",
        data: {
            nonce: nonce
        }
    };

    res.json(response);
});

export default router; 