import { Low } from 'lowdb'
import { JSONFile, JSONFilePreset } from 'lowdb/node'
import { userData } from '../types/userData';
import { TransactionDetail } from '../types/transaction';


interface Data {
    users: userData[];
}

interface HashCollection{
    hashHistories: TransactionDetail[];
}

// File lưu dữ liệu
const adapter = new JSONFile<Data>("db.json");
const hashAdapter = new JSONFile<HashCollection>("hash.json");

export const db = new Low<Data>(adapter, { users: [] });
export const hashDb = new Low<HashCollection>(hashAdapter, { hashHistories: [] });

// Kiểm tra user có tồn tại theo username
export const userExists = async (walletAddress: string): Promise<any> => {
    await db.read();
    return db.data?.users.find((u: any) => u.walletAddress === walletAddress) ?? false;
}

// Tạo user mới
export const createUser = async (user: any): Promise<void> => {
    await db.read();
    if (!db.data) db.data = { users: [] };
    db.data.users.push(user);
    await db.write();
}

// Cập nhật user đã tồn tại
export const updateUser = async (walletAddress: string, newData: any): Promise<boolean> => {
    await db.read();
    if (!db.data) return false;
    const idx = db.data.users.findIndex((u: any) => u.walletAddress === walletAddress);
    if (idx === -1) return false;
    db.data.users[idx] = { ...db.data.users[idx], ...newData };
    await db.write();
    return true;
}

// ========== HASH SECTION FUNCTIONS ==========

// Kiểm tra hash có tồn tại hay không
export const hashExists = async (hash: string): Promise<TransactionDetail | false> => {
    await hashDb.read();
    return hashDb.data?.hashHistories.find((h: TransactionDetail) => h.hash === hash) ?? false;
}

// Tạo hashSection mới
export const createHashSection = async (hashData: TransactionDetail): Promise<void> => {
    await hashDb.read();
    if (!hashDb.data) hashDb.data = { hashHistories: [] };
    hashDb.data.hashHistories.push(hashData);
    await hashDb.write();
}

// Cập nhật hashSection đã tồn tại
export const updateHashSection = async (hash: string, newData: Partial<TransactionDetail>): Promise<boolean> => {
    await hashDb.read();
    if (!hashDb.data) return false;
    const idx = hashDb.data.hashHistories.findIndex((h: TransactionDetail) => h.hash === hash);
    if (idx === -1) return false;
    hashDb.data.hashHistories[idx] = { ...hashDb.data.hashHistories[idx], ...newData };
    await hashDb.write();
    return true;
}

// Lấy tất cả hash histories của một wallet address
export const getHashHistoriesByWallet = async (walletAddress: string): Promise<TransactionDetail[]> => {
    await hashDb.read();
    if (!hashDb.data) return [];
    return hashDb.data.hashHistories.filter((h: TransactionDetail) => h.userAddress === walletAddress);
}

// Xóa hashSection theo hash
export const deleteHashSection = async (hash: string): Promise<boolean> => {
    await hashDb.read();
    if (!hashDb.data) return false;
    const idx = hashDb.data.hashHistories.findIndex((h: TransactionDetail) => h.hash === hash);
    if (idx === -1) return false;
    hashDb.data.hashHistories.splice(idx, 1);
    await hashDb.write();
    return true;
}

// Lấy tất cả hash histories
export const getAllHashHistories = async (): Promise<TransactionDetail[]> => {
    await hashDb.read();
    return hashDb.data?.hashHistories ?? [];
}
