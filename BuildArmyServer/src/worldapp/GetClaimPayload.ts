import fetch from 'node-fetch';
import * as crypto from 'crypto';

// Type definitions for the API
interface ClaimRequestPayload {
    data: string;
}

interface ClaimResponse {
    id: string,
    chainId: string,
    tokenAddress: string,
    amount: string,
    payload: string,
    expiredBlockNumber: string,
    signature: string,
    adminAddress: string,
    recipient: string
}

interface ClaimRequestOptions {
    baseUrl?: string;
    secret?: string;
    timeout?: number;
    encryptionKey?: string;
}

/**
 * GetClaimPayload - API client for claim request endpoint
 * Converted from curl command to TypeScript
 */
export class GetClaimPayload {
    private readonly baseUrl: string;
    public readonly secret: string;
    private readonly timeout: number;
    public readonly encryptionKey: string;

    constructor(options: ClaimRequestOptions = {}) {
        this.baseUrl = options.baseUrl || 'https://api-world-event-listener-dev.nysm.work';
        this.secret = options.secret || 'IlvwLU9D4M*rBTl';
        this.timeout = options.timeout || 30000; // 30 seconds
        this.encryptionKey = options.encryptionKey || '9e3163794f5743fa92fde7f94a0982ce75432ef18c1399fd0d35315845008128';
    }

    /**
     * Generate random IV for encryption
     * @returns 16-byte random IV
     */
    private genIv(): Buffer {
        return crypto.randomBytes(16);
    }

    /**
     * Encrypt text using AES-256-CBC
     * @param text - The text to encrypt
     * @returns Base64 encoded encrypted data with IV
     */
    public encrypt(text: string): string {
        const iv = this.genIv();

        const key = Buffer.from(this.encryptionKey, "hex");

        const cipher = crypto.createCipheriv('aes-256-cbc', key, iv);
        let encrypted = cipher.update(text, 'utf8', 'hex');
        encrypted += cipher.final('hex');

        const result = Buffer.concat([
        iv,
        Buffer.from(encrypted, 'hex'),
        ] as Uint8Array[]).toString('base64');
        return result;
    }

    

    /**
     * Decrypt encrypted data using AES-256-CBC
     * @param encryptedText - Base64 encoded encrypted data
     * @returns Decrypted text
     */
    public decrypt(encryptedText: string): string {
            const data = Buffer.from(encryptedText, "base64");

            const iv = data.subarray(0, 16);
            const key = Buffer.from(this.encryptionKey, "hex");

            const encryptedHex = data.subarray(16).toString("hex");

            const decipher = crypto.createDecipheriv("aes-256-cbc", key, iv);
            let decrypted = decipher.update(encryptedHex, "hex", "utf8");
            decrypted += decipher.final("utf8");
            return decrypted;
    }

    /**
     * Send claim request with encrypted data
     * @param encryptedData - The encrypted data to send
     * @returns Promise with claim response
     */
    public async sendClaimRequest(encryptedData: string): Promise<ClaimResponse | null> {
        try {
            // Validate input
            if (!encryptedData || typeof encryptedData !== 'string') {
                throw new Error('Encrypted data is required and must be a string');
            }

            // Prepare the payload
            const payload: ClaimRequestPayload = {
                data: encryptedData
            };

            // Prepare headers
            const headers = {
                'accept': 'application/json',
                'x-secret': this.secret,
                'Content-Type': 'application/json'
            };

            // Make the API call
            const response = await fetch(`${this.baseUrl}/api/transaction-request/claim-request-ver-2`, {
                method: 'POST',
                headers: headers,
                body: JSON.stringify(payload),
                timeout: this.timeout
            });

            console.log('headers:', headers);
            console.log(`body: `,JSON.stringify(payload));

            // Check if response is ok
            if (!response.ok) {
                const errorText = await response.text();
                throw new Error(`HTTP ${response.status}: ${response.statusText}. ${errorText}`);
            }

            // Parse response
            const result: ClaimResponse = await response.json();
            
            return result;

        } catch (error) {
            console.error('Claim request failed:', error);
            
            // Return error response in consistent format
            return  null;
        }
    }

    /**
     * Send claim request with raw data (will be encrypted automatically)
     * @param rawData - The raw data to encrypt and send
     * @returns Promise with claim response
     */
    public async sendClaimRequestWithRawData(rawData: string): Promise<ClaimResponse | null> {
        try {
            // Validate input
            if (!rawData || typeof rawData !== 'string') {
                throw new Error('Raw data is required and must be a string');
            }

            console.log('Raw data:', rawData);

            // Encrypt the raw data
            const encryptedData = this.encrypt(rawData);
            console.log('✅ Raw data encrypted successfully');

            // Send the encrypted data
            return await this.sendClaimRequest(encryptedData);

        } catch (error) {
            console.error('Claim request with raw data failed:', error);
            
            // Return error response in consistent format
            return null;
        }
    }

    /**
     * Send claim request with automatic retry
     * @param encryptedData - The encrypted data to send
     * @param maxRetries - Maximum number of retries (default: 3)
     * @param retryDelay - Delay between retries in ms (default: 1000)
     * @returns Promise with claim response
     */
    public async sendClaimRequestWithRetry(
        encryptedData: string, 
        maxRetries: number = 3, 
        retryDelay: number = 1000
    ): Promise<ClaimResponse | null> {
        let lastError: Error | null = null;

        for (let attempt = 1; attempt <= maxRetries; attempt++) {
            try {
                console.log(`Claim request attempt ${attempt}/${maxRetries}`);
                
                const result = await this.sendClaimRequest(encryptedData);
                
                // If successful, return result
                if (result !== null) {
                    console.log(`Claim request successful on attempt ${attempt}`);
                    return result;
                }
                
                // If we get an error response, treat as failure
                lastError = new Error( 'Unknown error');
                
            } catch (error) {
                lastError = error instanceof Error ? error : new Error('Unknown error');
                console.error(`Attempt ${attempt} failed:`, lastError.message);
            }

            // If not the last attempt, wait before retrying
            if (attempt < maxRetries) {
                console.log(`Waiting ${retryDelay}ms before retry...`);
                await new Promise(resolve => setTimeout(resolve, retryDelay));
            }
        }

        // All attempts failed
        return null;
    }

    /**
     * Send claim request with raw data and automatic retry
     * @param rawData - The raw data to encrypt and send
     * @param maxRetries - Maximum number of retries (default: 3)
     * @param retryDelay - Delay between retries in ms (default: 1000)
     * @returns Promise with claim response
     */
    public async sendClaimRequestWithRawDataAndRetry(
        rawData: string, 
        maxRetries: number = 3, 
        retryDelay: number = 1000
    ): Promise<ClaimResponse | null> {
        let lastError: Error | null = null;

        for (let attempt = 1; attempt <= maxRetries; attempt++) {
            try {
                console.log(`Claim request with raw data attempt ${attempt}/${maxRetries}`);
                
                const result = await this.sendClaimRequestWithRawData(rawData);
                
                // If successful, return result
                if (result !== null) {
                    console.log(`Claim request with raw data successful on attempt ${attempt}`);
                    return result;
                }
                
                // If we get an error response, treat as failure
                lastError = new Error('Unknown error');
                
            } catch (error) {
                lastError = error instanceof Error ? error : new Error('Unknown error');
                console.error(`Attempt ${attempt} failed:`, lastError.message);
            }

            // If not the last attempt, wait before retrying
            if (attempt < maxRetries) {
                console.log(`Waiting ${retryDelay}ms before retry...`);
                await new Promise(resolve => setTimeout(resolve, retryDelay));
            }
        }

        // All attempts failed
        return null;
    }

    /**
     * Validate encrypted data format
     * @param data - The data to validate
     * @returns boolean indicating if data is valid
     */
    public validateEncryptedData(data: string): boolean {
        try {
            // Check if it's a valid base64 string
            const decoded = Buffer.from(data, 'base64');
            return decoded.length > 0;
        } catch {
            return false;
        }
    }

    /**
     * Get API endpoint URL
     * @returns The full API endpoint URL
     */
    public getEndpointUrl(): string {
        return `${this.baseUrl}/api/transaction-request/claim-request-ver-2`;
    }

    /**
     * Test API connectivity
     * @returns Promise with connectivity test result
     */
    public async testConnectivity(): Promise<{ success: boolean; message: string }> {
        try {
            const response = await fetch(`${this.baseUrl}/api/health`, {
                method: 'GET',
                timeout: 5000
            });

            if (response.ok) {
                return {
                    success: true,
                    message: 'API is reachable'
                };
            } else {
                return {
                    success: false,
                    message: `API returned status ${response.status}`
                };
            }
        } catch (error) {
            return {
                success: false,
                message: `Connectivity test failed: ${error instanceof Error ? error.message : 'Unknown error'}`
            };
        }
    }
}

// Example usage and utility functions
export class ClaimPayloadUtils {
    /**
     * Create a new GetClaimPayload instance with default settings
     * @param options - Optional configuration
     * @returns GetClaimPayload instance
     */
    public static create(options?: ClaimRequestOptions): GetClaimPayload {
        return new GetClaimPayload(options);
    }

    /**
     * Quick claim request with default settings
     * @param encryptedData - The encrypted data to send
     * @returns Promise with claim response
     */
    public static async quickClaim(encryptedData: string): Promise<ClaimResponse | null> {
        const client = new GetClaimPayload();
        return await client.sendClaimRequest(encryptedData);
    }

    /**
     * Quick claim request with retry
     * @param encryptedData - The encrypted data to send
     * @returns Promise with claim response
     */
    public static async quickClaimWithRetry(encryptedData: string): Promise<ClaimResponse | null> {
        const client = new GetClaimPayload();
        return await client.sendClaimRequestWithRetry(encryptedData);
    }

    /**
     * Quick claim request with raw data (will be encrypted automatically)
     * @param rawData - The raw data to encrypt and send
     * @returns Promise with claim response
     */
    public static async quickClaimWithRawData(rawData: string): Promise<ClaimResponse | null> {
        const client = new GetClaimPayload();
        return await client.sendClaimRequestWithRawData(rawData);
    }

    /**
     * Quick claim request with raw data and retry
     * @param rawData - The raw data to encrypt and send
     * @returns Promise with claim response
     */
    public static async quickClaimWithRawDataAndRetry(rawData: string): Promise<ClaimResponse | null> {
        const client = new GetClaimPayload();
        return await client.sendClaimRequestWithRawDataAndRetry(rawData);
    }
}

// Export types for use in other files
export type {
    ClaimRequestPayload,
    ClaimResponse,
    ClaimRequestOptions
};

// Default export
export default GetClaimPayload;
