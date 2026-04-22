import { Request, Response } from 'express';
import { ApiResponse } from '../types';
import { userData, upgrade, upgradeType } from '../types/userData';
import GetClaimPayload, { ClaimResponse } from '../worldapp/GetClaimPayload';
import { createHashSection, createUser, hashExists, updateUser, userExists } from '../db/couchbaseClient';
import { env } from 'process';
import { getTransactionDetail, getTransactionHash } from '../worldapp/GetTransactionHash';
import { SwapApiClient, SwapParamRequest } from '../worldapp/SwapApiClient';
import fetch from 'node-fetch';
import crypto from 'crypto';
import dotenv from "dotenv"; 

dotenv.config();

export class GameDataService {

    private static pricesUpgrade: Record<string, number[]> = {
        Damage: [150, 300, 500, 800, 1200, 1700, 2400, 3200, 4300, 5500, 7000, 8000, 9000, 10000],
        PlayerHealth: [150, 300, 500, 800, 1200, 1700, 2400, 3200, 4300, 5500, 7000, 8000, 9000, 10000],
        FireRate: [150, 300, 500, 800, 1200, 1700, 2400, 3200, 4300, 5500, 7000, 8000, 9000, 10000],
    };

    private static pricesSkin: Record<string, number> = {
        "db96b49a-3ee8-47fc-ae79-cf1ab7106b15": 150,
        "3e90a7a3-f986-4e30-8094-ce71743f606c": 150,
        "fdec1601-7fbe-4539-8d68-1159fbd4d44d": 250,
        "ffe4132d-ade8-4900-b9be-90579efeef2b": 350,
        "ddf77055-2c05-46a7-84f2-21d1ffe97de2": 500,
        "70890087-aa93-4b7c-a4e6-6804d2d87c17": 700,

    };

    static createUser(walletAddress: string): userData {
        // Tạo user mới với các giá trị mặc định
        const newUser: userData = {
            walletAddress: walletAddress,
            BAA: 0, // Số tiền DAA ban đầu
            level: 0, // Level bắt đầu từ 1
            upgrade: [], // Mảng upgrade rỗng ban đầu
            skins: [],
            currentSkin: "",
            ClaimRequest: []
        };

        return newUser;
    }

    // Tạo user mới và lưu vào LowDB
    static async createAndSaveUser(walletAddress: string): Promise<userData | null> {
        try {
            // Kiểm tra user đã tồn tại chưa
            const existingUser = await userExists(walletAddress);
            if (existingUser) {
                console.log('User already exists:', walletAddress);
                return null; // User đã tồn tại
            }

            // Tạo user mới
            const newUser = this.createUser(walletAddress);

            // Lưu vào LowDB
            await createUser(newUser);

            console.log('User created and saved to LowDB:', walletAddress);
            return newUser;
        } catch (error) {
            console.error('Error creating and saving user:', error);
            return null;
        }
    }

    static async getUserData(walletAddress: string): Promise<userData | null> {
        try {
            // Kiểm tra user có tồn tại trong database không
            const existingUser = await userExists(walletAddress);

            if (!existingUser) {
                // User không tồn tại, tạo user mới và lưu vào LowDB
                console.log('User not found, creating new user:', walletAddress);
                return await this.createAndSaveUser(walletAddress);
            }

            // Nếu user tồn tại nhưng chưa có cấu trúc userData mới, cập nhật với cấu trúc mới
            if (!existingUser.BAA && !existingUser.level) {
                const newUserData = this.createUser(walletAddress);
                // Cập nhật user hiện tại với cấu trúc mới
                await updateUser(walletAddress, newUserData);
                return newUserData;
            }

            // Trả về userData hiện tại
            const userData: userData = {
                walletAddress: existingUser.walletAddress,
                BAA: existingUser.BAA || 0,
                level: existingUser.level || 1,
                upgrade: existingUser.upgrade || [],
                skins: existingUser.skins || [{ id: 1 }],
                currentSkin: existingUser.currentSkin || "",
                ClaimRequest: existingUser.ClaimRequest || []
            };

            return userData;
        } catch (error) {
            console.error('Error getting user data:', error);
            return null;
        }
    }

    /**
     * Helper method to query claim status by IDs
     * @param ids - Array of claim IDs to check
     * @returns Array of valid claim IDs returned by API
     */
    private static async queryClaimStatusByIds(ids: string[]): Promise<any[]> {
        try {
            if (!ids || ids.length === 0) {
                return [];
            }

            const apiUrl = 'https://api-world-event-listener-dev.nysm.work/api/event/query-by-claim-ids';
            
            const response = await fetch(apiUrl, {
                method: 'POST',
                headers: {
                    'accept': '*/*',
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    ids: ids
                })
            });

            if (!response.ok) {
                console.error(`API call failed with status: ${response.status}`);
                return [];
            }

            const result = await response.json();
            console.log(`api check claimed: `,result);
            return result;
        } catch (error) {
            console.error('Error querying claim status:', error);
            return [];
        }
    }

    /**
     * Check reclaim status for all claim requests of a user
     * @param walletAddress - User's wallet address
     * @returns Array of valid claim IDs that can be reclaimed
     */
    static async checkReclaim(walletAddress: string): Promise<void> {
        try {
            const userData = await this.getUserData(walletAddress);
            if (!userData) return;

            const claimRequests = userData.ClaimRequest;
            
            // Extract all claim IDs from ClaimRequest
            const claimIds = claimRequests.map(claim => claim.id);

            console.log(claimIds);
            
            if (claimIds.length === 0) {
                return;
            }

            // Query API to check which IDs are valid for reclaim
            const validClaimIds = await this.queryClaimStatusByIds(claimIds);
            const idsClaimed = validClaimIds.map(id => id.claimId)
            console.log(`validClaimIds: `,idsClaimed);
            
            const ClaimRequestRemain = claimRequests.filter(req => !idsClaimed.includes(req.id));
            
            userData.ClaimRequest = ClaimRequestRemain;

            console.log(userData);

            await this.updateUserData(walletAddress, {ClaimRequest: userData.ClaimRequest});
            
            return ;
        } catch (error) {
            console.error('Error checking reclaim:', error);
            return;
        }
    }

    // Cập nhật số DAA của user
    static async updateDAA(walletAddress: string, newDAA: number, hash: string): Promise<boolean> {
        try {

            const userData = await this.getUserData(walletAddress);
            if (!userData) return false;

            const transactionCheck = await getTransactionHash(hash);
            console.log(transactionCheck);
            if (await hashExists(hash)) {
                console.log(`Transaction already exists: ${hash}`);
                return false;
            }
            const transactionDetail = await getTransactionDetail(transactionCheck.transactionHash);
            console.log(transactionDetail);

            if(transactionDetail === null){
                return false;
            }

            const amount = parseFloat(transactionDetail.amount) / 1000000000000000000;
            await createHashSection(transactionDetail);

            transactionDetail.context = "Buy BAA";
            //check transaction detail type == "deposit"
            //userData.DAA += amount;

            const success = await updateUser(walletAddress, { BAA: userData.BAA });
            return success;
        } catch (error) {
            console.error('Error updating DAA:', error);
            return false;
        }
    }

    // Cập nhật level của user
    static async updateLevel(walletAddress: string, newLevel: number): Promise<boolean> {
        try {
            const success = await updateUser(walletAddress, { level: newLevel });
            return success;
        } catch (error) {
            console.error('Error updating level:', error);
            return false;
        }
    }

    // Cập nhật toàn bộ mảng upgrade của user
    static async updateUpgrades(walletAddress: string, newUpgrades: upgrade[]): Promise<boolean> {
        try {
            const success = await updateUser(walletAddress, { upgrade: newUpgrades });
            return success;
        } catch (error) {
            console.error('Error updating upgrades:', error);
            return false;
        }
    }

    // Thêm một upgrade mới hoặc cập nhật upgrade hiện có
    static async addOrUpdateUpgrade(walletAddress: string, upgradeType: upgradeType, hash: string): Promise<boolean> {
        try {
            const userData = await this.getUserData(walletAddress);
            if (!userData) return false;

            const existingUpgradeIndex = userData.upgrade.findIndex(u => u.type === upgradeType);

            const level = existingUpgradeIndex >= 0 ? userData.upgrade[existingUpgradeIndex].level : 0;

            const transactionCheck = await getTransactionHash(hash);
            console.log(transactionCheck);
            if (await hashExists(hash)) {
                console.log(`Transaction already exists: ${hash}`);
                return false;
            }
            const transactionDetail = await getTransactionDetail(transactionCheck.transactionHash);
            console.log(transactionDetail);

            if(transactionDetail === null){
                return false;
            }

            transactionDetail.context = "Buy upgrade";

            const amount = parseFloat(transactionDetail.amount) / 1000000000000000000;
            if (amount < GameDataService.pricesUpgrade[upgradeType.toString()][level]) {
                console.log(`Not deposit enough DAA:${userData.BAA} to upgrade ${upgradeType.toString()}`);
                return false;
            }
            await createHashSection(transactionDetail);

            if (existingUpgradeIndex >= 0) {
                userData.upgrade[existingUpgradeIndex].level++;
            } else {
                const newUpgrade: upgrade = {
                    id: `upgrades:${upgradeType}`,
                    level: 1,
                    type: upgradeType
                };
                userData.upgrade.push(newUpgrade);
            }

            const success = await updateUser(walletAddress, { upgrade: userData.upgrade });
            return success;
        } catch (error) {
            console.error('Error adding/updating upgrade:', error);
            return false;
        }
    }

    // Cập nhật toàn bộ mảng skins của user
    static async updateSkins(walletAddress: string, newSkins: string[]): Promise<boolean> {
        try {
            const success = await updateUser(walletAddress, { skins: newSkins });
            return success;
        } catch (error) {
            console.error('Error updating skins:', error);
            return false;
        }
    }

    // Thêm skin mới cho user
    static async addSkin(walletAddress: string, newSkin: string, hash: string): Promise<boolean> {
        try {
            const userData = await this.getUserData(walletAddress);
            if (!userData) return false;

            const transactionCheck = await getTransactionHash(hash);
            console.log(transactionCheck);
            if (await hashExists(hash)) {
                console.log(`Transaction already exists: ${hash}`);
                return false;
            }
            const transactionDetail = await getTransactionDetail(transactionCheck.transactionHash);
            console.log(transactionDetail);

            if(transactionDetail === null){
                return false;
            }

            transactionDetail.context = "Buy skin";

            const amount = parseFloat(transactionDetail.amount) / 1000000000000000000;
            if (amount < GameDataService.pricesSkin[newSkin]) {
                console.log(`Not deposit enough DAA:${userData.BAA} to buy skin ${newSkin}`);
                return false;
            }
            await createHashSection(transactionDetail);

            // Kiểm tra skin đã tồn tại chưa
            const skinExists = userData.skins.some(s => s === newSkin);
            if (!skinExists) {
                // userData.DAA -= GameDataService.pricesSkin[newSkin];
                userData.skins.push(newSkin);
                const success = await updateUser(walletAddress, { skins: userData.skins });
                console.log(`add skin ${newSkin} ==> ${success}`);
                return success;
            }
            return false; // Skin đã tồn tại
        } catch (error) {
            console.error('Error adding skin:', error);
            return false;
        }
    }

    // Cập nhật skin hiện tại của user
    static async updateCurrentSkin(walletAddress: string, newCurrentSkin: string): Promise<boolean> {
        try {
            const userData = await this.getUserData(walletAddress);
            if (!userData) return false;

            // Kiểm tra skin có tồn tại trong danh sách skins không
            const skinExists = userData.skins.some(s => s === newCurrentSkin);
            if (skinExists) {
                const success = await updateUser(walletAddress, { currentSkin: newCurrentSkin });
                return success;
            }
            return false; // Skin không tồn tại trong danh sách
        } catch (error) {
            console.error('Error updating current skin:', error);
            return false;
        }
    }

    // Cập nhật toàn bộ userData
    static async updateUserData(walletAddress: string, newUserData: Partial<userData>): Promise<boolean> {
        try {
            const success = await updateUser(walletAddress, newUserData);
            return success;
        } catch (error) {
            console.error('Error updating user data:', error);
            return false;
        }
    }

    static async confirmClaimDAA(walletAddress: string, hash: string): Promise<boolean> {
        try {
            const userData = await this.getUserData(walletAddress);
            if (!userData) {
                console.error('User not found for walletAddress:', walletAddress);
                return false;
            }

            const transactionCheck = await getTransactionHash(hash);
            console.log(transactionCheck);
            if (await hashExists(hash)) {
                console.log(`Transaction already exists: ${hash}`);
                return false;
            }
            const transactionDetail = await getTransactionDetail(transactionCheck.transactionHash);
            console.log(transactionDetail);

            if(transactionDetail === null){
                return false;
            }

            transactionDetail.context = "claim BAA";

            const amount = parseFloat(transactionDetail.amount) / 1000000000000000000;
            await createHashSection(transactionDetail);

            // Remove the found requestClaim from userData.ClaimRequest
            const updatedClaimRequests = userData.ClaimRequest.filter(
                claim => claim.id !== transactionDetail.claimId
            );

            // check type = BAA -> updateDB
            //userData.DAA -= amount;
            const success = await updateUser(walletAddress, {
                BAA: userData.BAA,
                ClaimRequest: updatedClaimRequests
            });

            console.log(`Confirm claim DAA ${success} for walletAddress: ${walletAddress} and hash: ${hash}`);
            return success;
        } catch (error) {
            console.error('Error getting claim DAA:', error);
            return false;
        }
    }

    // Tạo ClaimRequest mới
    static async createClaimRequest(walletAddress: string, claimRequest: ClaimResponse): Promise<boolean> {
        try {
            const userData = await this.getUserData(walletAddress);
            if (!userData) {
                console.error('User not found for walletAddress:', walletAddress);
                return false;
            }

            // Thêm ClaimRequest mới vào mảng
            const updatedClaimRequests = [...userData.ClaimRequest, claimRequest];

            const success = await updateUser(walletAddress, {
                ClaimRequest: updatedClaimRequests
            });

            console.log(`Create ClaimRequest ${success} for walletAddress: ${walletAddress}`);
            return success;
        } catch (error) {
            console.error('Error creating ClaimRequest:', error);
            return false;
        }
    }

    static async requestClaimToken(
        walletAddress: string,
        requestData: {
            hubAddress: string;
            tokenAddress: string;
            amount: string;
            recipient?: string;
            payload: string;
        }
    ): Promise<ClaimResponse | null> {
        try {
            const userData = await this.getUserData(walletAddress);
            if (!userData) {
                console.error('User not found for walletAddress:', walletAddress);
                return null;
            }

            if (requestData.tokenAddress !== env.TOKEN_BAA && requestData.tokenAddress !== env.TOKEN_WLD) {
                console.error('Token address is not valid for claim request:', requestData.tokenAddress);
                return null;
            }

            const nonce = crypto.randomUUID().replace(/-/g, '');
            const rawData = {
                hubAddress: requestData.hubAddress,
                tokenAddress: requestData.tokenAddress,
                amount: requestData.amount,
                payload: requestData.payload,
                recipient: requestData.recipient || walletAddress,
                nonce
            };

            const client = new GetClaimPayload({
                encryptionKey: process.env.CLAIM_ENCRYPTKEY,
                secret: process.env.CLAIM_SECRET,
            });

            const result = await client.sendClaimRequestWithRawData(JSON.stringify(rawData));
            if (result !== null) {
                await GameDataService.createClaimRequest(walletAddress, result);
            }

            return result;
        } catch (error) {
            console.error('Error creating claim token request:', error);
            return null;
        }
    }

    // Cập nhật ClaimRequest theo transactionId
    static async updateClaimRequest(walletAddress: string, transactionId: string, updatedClaimRequest: ClaimResponse): Promise<boolean> {
        try {
            const userData = await this.getUserData(walletAddress);
            if (!userData) {
                console.error('User not found for walletAddress:', walletAddress);
                return false;
            }

            // Tìm và cập nhật ClaimRequest theo transactionId
            const claimRequestIndex = userData.ClaimRequest.findIndex(
                claim => claim.id === transactionId
            );

            if (claimRequestIndex === -1) {
                console.error('ClaimRequest not found for transactionId:', transactionId);
                return false;
            }

            // Cập nhật ClaimRequest tại vị trí tìm thấy
            const updatedClaimRequests = [...userData.ClaimRequest];
            updatedClaimRequests[claimRequestIndex] = updatedClaimRequest;

            const success = await updateUser(walletAddress, {
                ClaimRequest: updatedClaimRequests
            });

            console.log(`Update ClaimRequest ${success} for walletAddress: ${walletAddress}, transactionId: ${transactionId}`);
            return success;
        } catch (error) {
            console.error('Error updating ClaimRequest:', error);
            return false;
        }
    }

    // Xóa ClaimRequest theo transactionId
    static async removeClaimRequest(walletAddress: string, transactionId: string): Promise<boolean> {
        try {
            const userData = await this.getUserData(walletAddress);
            if (!userData) {
                console.error('User not found for walletAddress:', walletAddress);
                return false;
            }

            // Lọc ra ClaimRequest có transactionId khác với transactionId cần xóa
            const updatedClaimRequests = userData.ClaimRequest.filter(
                claim => claim.id !== transactionId
            );

            // Kiểm tra xem có ClaimRequest nào bị xóa không
            if (updatedClaimRequests.length === userData.ClaimRequest.length) {
                console.error('ClaimRequest not found for transactionId:', transactionId);
                return false;
            }

            const success = await updateUser(walletAddress, {
                ClaimRequest: updatedClaimRequests
            });

            console.log(`Remove ClaimRequest ${success} for walletAddress: ${walletAddress}, transactionId: ${transactionId}`);
            return success;
        } catch (error) {
            console.error('Error removing ClaimRequest:', error);
            return false;
        }
    }

    // Lấy ClaimRequest theo transactionId
    static async getClaimRequest(walletAddress: string, transactionId: string): Promise<ClaimResponse | null> {
        try {
            const userData = await this.getUserData(walletAddress);
            if (!userData) {
                console.error('User not found for walletAddress:', walletAddress);
                return null;
            }

            // Tìm ClaimRequest theo transactionId
            const claimRequest = userData.ClaimRequest.find(
                claim => claim.id === transactionId
            );

            return claimRequest || null;
        } catch (error) {
            console.error('Error getting ClaimRequest:', error);
            return null;
        }
    }

    // Lấy tất cả ClaimRequest của user
    static async getAllClaimRequests(walletAddress: string): Promise<ClaimResponse[]> {
        try {
            const userData = await this.getUserData(walletAddress);
            if (!userData) {
                console.error('User not found for walletAddress:', walletAddress);
                return [];
            }

            return userData.ClaimRequest || [];
        } catch (error) {
            console.error('Error getting all ClaimRequests:', error);
            return [];
        }
    }



}

export const getUserDataAPI = async (req: Request, res: Response) => {

    try {
        console.log((req as any).walletId);
        const walletId = (req as any).walletId;

        if (!walletId) {
            res.status(500).json({
                success: false,
                message: 'Failed to retrieve data',
            });
        }

        await GameDataService.checkReclaim(walletId);
        const userData = await GameDataService.getUserData(walletId);

        if (!userData) {
            console.error('User not found for walletId:', walletId);
            return res.status(404).json({
                success: false,
                message: 'User not found',
            });
        }

        const response: ApiResponse = {
            success: true,
            message: `get User Data success`,
            data: userData
        }
        res.json(response);

    } catch (error) {
        console.error('Error retrieving data:', error);
        res.status(500).json({
            success: false,
            message: 'Failed to retrieve data',
        });
    }
};

export const buyUpgrade = async (req: Request, res: Response) => {

    try {
        console.log((req as any).walletId);
        const walletId = (req as any).walletId;

        if (!walletId) {
            res.status(500).json({
                success: false,
                message: 'Failed to retrieve data',
            });
        }

        const { type, hash } = req.body;

        let isSucces = await GameDataService.addOrUpdateUpgrade(walletId, type as upgradeType, hash);

        const response: ApiResponse = {
            success: isSucces,
            message: `upgrade ${isSucces}`,
        }
        res.json(response);

    } catch (error) {
        console.error('Error retrieving data:', error);
        res.status(500).json({
            success: false,
            message: 'Failed to retrieve data',
        });
    }
};

export const buySkin = async (req: Request, res: Response) => {

    try {
        console.log((req as any).walletId);
        const walletId = (req as any).walletId;

        if (!walletId) {
            res.status(500).json({
                success: false,
                message: 'Failed to retrieve data',
            });
        }

        const { skin, hash } = req.body;

        let isSucces = await GameDataService.addSkin(walletId, skin, hash);

        const response: ApiResponse = {
            success: isSucces,
            message: `buy skin ${skin} ==> ${isSucces}`,
        }
        res.json(response);

    } catch (error) {
        console.error('Error retrieving data:', error);
        res.status(500).json({
            success: false,
            message: 'Failed to retrieve data',
        });
    }
};

export const selectSkin = async (req: Request, res: Response) => {

    try {
        console.log((req as any).walletId);
        const walletId = (req as any).walletId;

        if (!walletId) {
            res.status(500).json({
                success: false,
                message: 'Failed to retrieve data',
            });
        }

        const { skin } = req.body;

        let isSucces = await GameDataService.updateCurrentSkin(walletId, skin);

        const response: ApiResponse = {
            success: isSucces,
            message: `update current skin ${skin} ==> ${isSucces}`,
        }
        res.json(response);

    } catch (error) {
        console.error('Error retrieving data:', error);
        res.status(500).json({
            success: false,
            message: 'Failed to retrieve data',
        });
    }
};

export const buyDAA = async (req: Request, res: Response) => {

    try {
        console.log((req as any).walletId);
        const walletId = (req as any).walletId;

        if (!walletId) {
            res.status(500).json({
                success: false,
                message: 'Failed to retrieve data',
            });
        }

        const { amout, hash } = req.body;
        if (!hash) {
            res.status(401).json({
                success: false,
                message: `fake buyer`,
            });
        }

        console.log(`get ${amout} DAA --> hash: ${hash}`);
        let isSucces = await GameDataService.updateDAA(walletId, amout, hash);

        if (!isSucces) {
            throw new Error(`buy section invalid!`);
        }

        const response: ApiResponse = {
            success: isSucces,
            message: `Add buy DAA ==> ${isSucces}`,
            data: amout
        }
        res.json(response);

    } catch (error) {
        console.error('Buy DAA error:', error);
        res.status(500).json({
            success: false,
            message: 'Failed to buy DAA',
        });
    }
};

export const requesClaimDAA = async (req: Request, res: Response) => {
    const walletId = (req as any).walletId;
    const userData = await GameDataService.getUserData(walletId);
    const { hubAddress, tokenAddress, amount, recipient, payload } = req.body;
    const nonce = crypto.randomUUID().replace(/-/g, '');

    if (!userData) {
        console.error('User not found for walletAddress:', walletId);
        return res.status(404).json({
            success: false,
            message: 'User not found',
        });
    }

    if(tokenAddress !== env.TOKEN_BAA && tokenAddress !== env.TOKEN_WLD){
        return res.status(404).json({
            success: false,
            message: 'Token address is not valid',
        });
    }

    // if(userData.DAA < amount ){
    //     console.error('User not enough DAA:', walletId);
    //     return res.status(404).json({
    //         success: false,
    //         message: 'User not enough DAA',
    //     });
    // }

    // Raw data JSON
    const rawData = {
        hubAddress: hubAddress,//'0xb60B3c5A52E26f8f8F01438F4A5E840C7C2861Ba',
        tokenAddress: tokenAddress,//'0x2cFc85d8E48F8EAB294be644d9E25C3030863003',
        amount: amount,//'1',
        payload: payload,
        recipient: recipient,//'0x2fDC314c7947A0f9F4b711A508C9770D459b26c7',
        nonce: nonce
    };

    // Client với encryption key
    const client = new GetClaimPayload({
        encryptionKey: process.env.CLAIM_ENCRYPTKEY,
        secret: process.env.CLAIM_SECRET,
    });


    const result = await client.sendClaimRequestWithRawData(JSON.stringify(rawData));
    console.log("Result:", result !== null ? "✅ SUCCESS" : "❌ FAILED");
    console.log("Response:", JSON.stringify(result, null, 2));

    if (result !== null) {
        await GameDataService.createClaimRequest(walletId, result);
    }

    const response: ApiResponse = {
        success: result !== null,
        message: result !== null ? "✅ SUCCESS" : "❌ FAILED",
        data: result
    };

    res.json(response);
}

export const confirmClaimDAA = async (req: Request, res: Response) => {
    const { hash } = req.body;

    const walletId = (req as any).walletId;
    const claimDAA = await GameDataService.confirmClaimDAA(walletId, hash);
    const userData = await GameDataService.getUserData(walletId);

    const response: ApiResponse = {
        success: claimDAA,
        message: claimDAA ? "✅ SUCCESS" : "❌ FAILED",
        data: {
            DAA: userData?.BAA
        }
    };
    res.json(response);
}

export const requestSwap = async (req: Request, res: Response) => {
    const { tokenIn, tokenOut, amountOut } = req.body;

    const walletId = (req as any).walletId;

    // Create a new instance of SwapApiClient
    const swapClient = new SwapApiClient();

    // Example request data matching your curl command
    const swapRequest: SwapParamRequest = {
        recipient: walletId,
        tokenIn: tokenIn,
        tokenOut: tokenOut,
        amountOut: amountOut,
        payload: "1000"
    };

    try {
        // Send the swap parameter request
        const result= await swapClient.getSwapParam(swapRequest);

        if (result.success) {
            console.log('Swap parameters received successfully:');
            console.log(JSON.stringify(result.data, null, 2));
        } else {
            console.error('Failed to get swap parameters:', result.error);
            throw new Error('Failed to get swap parameters');
        }

        const response: ApiResponse = {
            success: result.success,
            message: result.success ? "✅ SUCCESS" : "❌ FAILED",
            data: result.data
        };
        res.json(response);

    } catch (error) {
        console.error('Error in swap request:', error);
        const response: ApiResponse = {
            success: false,
            message: error as string, 
        };
        res.json(response);
    }

    
}