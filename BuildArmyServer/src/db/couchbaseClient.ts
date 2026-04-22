import couchbase, { Cluster, Bucket, Collection, DocumentNotFoundError } from 'couchbase';
import { userData } from '../types/userData';
import { TransactionDetail } from '../types/transaction';
import dotenv from "dotenv"; 

dotenv.config();

let cluster: Cluster;
let bucket: Bucket;

let usersCollection: Collection;
let hashCollection: Collection; 

export async function connectToCouchbase() {
    try {
        // Kết nối với Couchbase Cluster
        cluster = await Cluster.connect(`couchbase://${process.env.COUCHBASE_URL || '165.22.240.52'}`, {
            username: process.env.COUCHBASE_USERNAME || 'nhat.huy.7996@gmail.com',
            password: process.env.COUCHBASE_PASSWORD || 'oc3qKtHXELXL',
        });
    
        // Lấy bucket từ cluster
        bucket = cluster.bucket(process.env.COUCHBASE_BUCKET || 'buildAnArmy');

        //Get collection
        //collectionFarm = bucket.collection('FarmDatas');
        usersCollection = bucket.collection('users');
        hashCollection = bucket.collection('hashes');
        
        
        console.log('✅ Connected to Couchbase');
      } catch (err) {
        console.error('❌ Failed to connect to Couchbase:', err);
      } 
}

/*
* query Data from couchbase
* @param query: string
* @returns array of rows
*/
export async function queryData(query: string){
    try {
        const result = await cluster.query(query);
        return result.rows; // Return array of rows
      } catch (err) {
        console.error('Error executing query:', err);
        throw new Error('Failed to fetch top users');
      }
}

export function getCouchbaseUsersCollection(): Collection {
  if (!usersCollection) {
    throw new Error('Couchbase is not connected. Call connectToCouchbase first.');
  }
  return usersCollection;
}

export function getCouchbaseHashCollection(): Collection {
  if (!hashCollection) {
    throw new Error('Couchbase is not connected. Call connectToCouchbase first.');
  }
  return hashCollection;
}

// Kiểm tra user có tồn tại theo walletAddress
export const userExists = async (walletAddress: string): Promise<userData | false> => {
    try {
        const collection = getCouchbaseUsersCollection();
        const result = await collection.get(walletAddress);
        return result.content as userData;
    } catch (err: any) {
        // Nếu document không tồn tại, Couchbase sẽ throw error với code 101
        if (err instanceof DocumentNotFoundError) {
            return false;
        }
        console.error('Error checking user existence:', err);
        throw new Error('Failed to check user existence');
    }
}

// Tạo user mới
export const createUser = async (user: userData): Promise<void> => {
    try {
        const collection = getCouchbaseUsersCollection();
        await collection.insert(user.walletAddress, user);
        console.log(`User created successfully: ${user.walletAddress}`);
    } catch (err) {
        console.error('Error creating user:', err);
        throw new Error('Failed to create user');
    }
}

// Cập nhật user đã tồn tại
export const updateUser = async (walletAddress: string, newData: Partial<userData>): Promise<boolean> => {
    try {
        const collection = getCouchbaseUsersCollection();
        
        // Lấy dữ liệu hiện tại của user
        const existingUser = await collection.get(walletAddress);
        const currentData = existingUser.content as userData;
        
        // Merge dữ liệu mới với dữ liệu hiện tại
        const updatedData = { ...currentData, ...newData };
        
        // Cập nhật document
        await collection.upsert(walletAddress, updatedData);
        console.log(`User updated successfully: ${walletAddress}`);
        return true;
    } catch (err: any) {
        // Nếu document không tồn tại, Couchbase sẽ throw error với code 101
        if (err.code === 101) {
            console.log(`User not found: ${walletAddress}`);
            return false;
        }
        console.error('Error updating user:', err);
        throw new Error('Failed to update user');
    }
}

// ========== HASH SECTION FUNCTIONS ==========

// Kiểm tra hash có tồn tại hay không
export const hashExists = async (hash: string): Promise<TransactionDetail | false> => {
    try {
        const collection = getCouchbaseHashCollection();
        const result = await collection.get(hash);
        return result.content as TransactionDetail;
    } catch (err: any) {
        // Nếu document không tồn tại, Couchbase sẽ throw error với code 101
        if (err instanceof DocumentNotFoundError) {
            return false;
        }
        console.error('Error checking hash existence:', err);
        throw new Error('Failed to check hash existence');
    }
}

// Tạo hashSection mới
export const createHashSection = async (hashData: TransactionDetail): Promise<void> => {
    try {
        const collection = getCouchbaseHashCollection();
        await collection.insert(hashData.hash, hashData);
        console.log(`Hash section created successfully: ${hashData.hash}`);
    } catch (err) {
        console.error('Error creating hash section:', err);
        throw new Error('Failed to create hash section');
    }
}

// Cập nhật hashSection đã tồn tại
export const updateHashSection = async (hash: string, newData: Partial<TransactionDetail>): Promise<boolean> => {
    try {
        const collection = getCouchbaseHashCollection();
        
        // Lấy dữ liệu hiện tại của hash
        const existingHash = await collection.get(hash);
        const currentData = existingHash.content as TransactionDetail;
        
        // Merge dữ liệu mới với dữ liệu hiện tại
        const updatedData = { ...currentData, ...newData };
        
        // Cập nhật document
        await collection.upsert(hash, updatedData);
        console.log(`Hash section updated successfully: ${hash}`);
        return true;
    } catch (err: any) {
        // Nếu document không tồn tại, Couchbase sẽ throw error với code 101
        if (err.code === 101) {
            console.log(`Hash not found: ${hash}`);
            return false;
        }
        console.error('Error updating hash section:', err);
        throw new Error('Failed to update hash section');
    }
}

// Lấy tất cả hash histories của một wallet address
export const getHashHistoriesByWallet = async (walletAddress: string): Promise<TransactionDetail[]> => {
    try {
        const query = `
            SELECT * FROM \`Garden\`.\`_default\`.\`hashes\`
            WHERE userAddress = $walletAddress
        `;
        const result = await cluster.query(query, { parameters: { walletAddress } });
        return result.rows as TransactionDetail[];
    } catch (err) {
        console.error('Error fetching hash histories by wallet:', err);
        throw new Error('Failed to fetch hash histories by wallet');
    }
}

// Xóa hashSection theo hash
export const deleteHashSection = async (hash: string): Promise<boolean> => {
    try {
        const collection = getCouchbaseHashCollection();
        await collection.remove(hash);
        console.log(`Hash section deleted successfully: ${hash}`);
        return true;
    } catch (err: any) {
        // Nếu document không tồn tại, Couchbase sẽ throw error với code 101
        if (err.code === 101) {
            console.log(`Hash not found: ${hash}`);
            return false;
        }
        console.error('Error deleting hash section:', err);
        throw new Error('Failed to delete hash section');
    }
}

// Lấy tất cả hash histories
export const getAllHashHistories = async (): Promise<TransactionDetail[]> => {
    try {
        const query = `
            SELECT * FROM \`Garden\`.\`_default\`.\`hashes\`
        `;
        const result = await cluster.query(query);
        return result.rows as TransactionDetail[];
    } catch (err) {
        console.error('Error fetching all hash histories:', err);
        throw new Error('Failed to fetch all hash histories');
    }
} 
