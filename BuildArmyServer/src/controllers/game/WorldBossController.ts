import { AuthenticatedSocket } from '../../types';
import { ClaimResponse } from '../../worldapp/GetClaimPayload';
import { GameDataService } from '../../services/userDataServices';

declare const process: {
    env: Record<string, string | undefined>;
};

export interface WinnerEntry {
    username: string;
    damage: number;
}

export interface WorldBossRewardEntry extends WinnerEntry {
    rank: number;
    rewardAmount: string;
    rewardValue: number;
    claimRequest: ClaimResponse | null;
    rewardStatus: 'claim-created' | 'claim-failed' | 'skipped';
}

export interface WorldBossSnapshot {
    currentBossHP: number;
    maxBossHP: number;
    startTime: number;
    totalRewardPool: number;
    lastDamage: number;
    attackerId: string;
    winnerList: WinnerEntry[];
}

export interface WorldBossSessionResult extends WorldBossSnapshot {
    endedAt: number;
    totalRewardPool: number;
    rewards: WorldBossRewardEntry[];
}

export class WorldBossController {
    private static readonly DEFAULT_WORLD_BOSS_MAX_HP = Number(process.env.WORLD_BOSS_MAX_HP ?? 1000000);
    private static readonly WORLD_BOSS_MAX_HP = Number.isFinite(WorldBossController.DEFAULT_WORLD_BOSS_MAX_HP) && WorldBossController.DEFAULT_WORLD_BOSS_MAX_HP > 0
        ? WorldBossController.DEFAULT_WORLD_BOSS_MAX_HP
        : 1000000;
    private static readonly DEFAULT_WORLD_BOSS_TOTAL_REWARD = Number(process.env.WORLD_BOSS_TOTAL_REWARD ?? 0);
    private static readonly WORLD_BOSS_INITIAL_REWARD_POOL = Number.isFinite(WorldBossController.DEFAULT_WORLD_BOSS_TOTAL_REWARD) && WorldBossController.DEFAULT_WORLD_BOSS_TOTAL_REWARD > 0
        ? WorldBossController.DEFAULT_WORLD_BOSS_TOTAL_REWARD
        : 0;
    private static readonly WORLD_BOSS_REWARD_PAYLOAD = process.env.WORLD_BOSS_REWARD_PAYLOAD ?? '902';
    private static readonly WORLD_BOSS_REWARD_HUB_ADDRESS = process.env.WORLD_BOSS_REWARD_HUB_ADDRESS ?? process.env.HUB_ADDRESS ?? '';
    private static readonly WORLD_BOSS_REWARD_TOKEN_ADDRESS = process.env.WORLD_BOSS_REWARD_TOKEN_ADDRESS ?? process.env.TOKEN_WLD ?? '';
    private static readonly REWARD_SCALE = 1000000;

    private static readonly state: {
        maxBossHP: number;
        currentBossHP: number;
        startTime: number;
        totalRewardPool: number;
        winnerDamage: Map<string, number>;
        contributedTxHashes: Set<string>;
        isSessionEnding: boolean;
    } = {
        maxBossHP: WorldBossController.WORLD_BOSS_MAX_HP,
        currentBossHP: WorldBossController.WORLD_BOSS_MAX_HP,
        startTime: Date.now(),
        totalRewardPool: WorldBossController.WORLD_BOSS_INITIAL_REWARD_POOL,
        winnerDamage: new Map<string, number>(),
        contributedTxHashes: new Set<string>(),
        isSessionEnding: false
    };

    private static parseSafeNumber(value: unknown): number {
        if (typeof value === 'number') {
            return Number.isFinite(value) ? value : 0;
        }

        if (typeof value === 'string') {
            const parsed = Number(value);
            return Number.isFinite(parsed) ? parsed : 0;
        }

        return 0;
    }

    private static getAttackerId(socket: AuthenticatedSocket): string {
        const walletId = (socket as any)?.data?.walletId;
        if (typeof walletId === 'string' && walletId.trim().length > 0) {
            return walletId;
        }

        return (socket as any)?.id ?? 'unknown';
    }

    private static buildWinnerList(): WinnerEntry[] {
        return Array.from(WorldBossController.state.winnerDamage.entries())
            .map(([username, damage]) => ({ username, damage }))
            .sort((left, right) => right.damage - left.damage)
            .slice(0, 10);
    }

    private static buildFullRanking(): WinnerEntry[] {
        return Array.from(WorldBossController.state.winnerDamage.entries())
            .map(([username, damage]) => ({ username, damage }))
            .filter((entry) => entry.damage > 0)
            .sort((left, right) => right.damage - left.damage);
    }

    private static isRewardableWalletId(value: string): boolean {
        return /^0x[a-fA-F0-9]{40}$/.test(value.trim());
    }

    private static formatRewardAmount(value: number): string {
        if (value <= 0) {
            return '0';
        }

        return value.toFixed(6).replace(/0+$/, '').replace(/\.$/, '');
    }

    private static buildRewardDistribution(): Array<{ username: string; damage: number; rank: number; rewardValue: number; rewardAmount: string; }> {
        const ranking = WorldBossController.buildFullRanking();
        if (ranking.length === 0 || WorldBossController.state.totalRewardPool <= 0) {
            return [];
        }

        const weights = ranking.map((_, index) => 1 / (index + 1));
        const totalWeight = weights.reduce((sum, weight) => sum + weight, 0);
        const totalMicros = Math.round(WorldBossController.state.totalRewardPool * WorldBossController.REWARD_SCALE);
        let allocatedMicros = 0;

        return ranking.map((entry, index) => {
            const rawMicros = index === ranking.length - 1
                ? Math.max(0, totalMicros - allocatedMicros)
                : Math.floor((totalMicros * weights[index]) / totalWeight);
            const rewardMicros = Math.max(0, Math.min(totalMicros - allocatedMicros, rawMicros));
            allocatedMicros += rewardMicros;

            const rewardValue = rewardMicros / WorldBossController.REWARD_SCALE;
            return {
                username: entry.username,
                damage: entry.damage,
                rank: index + 1,
                rewardValue,
                rewardAmount: WorldBossController.formatRewardAmount(rewardValue)
            };
        });
    }

    private static createBaseSnapshot(lastDamage: number = 0, attackerId: string = ''): WorldBossSnapshot {
        return {
            currentBossHP: WorldBossController.state.currentBossHP,
            maxBossHP: WorldBossController.state.maxBossHP,
            startTime: WorldBossController.state.startTime,
            totalRewardPool: WorldBossController.state.totalRewardPool,
            lastDamage,
            attackerId,
            winnerList: WorldBossController.buildWinnerList()
        };
    }

    private static resetState(): void {
        WorldBossController.state.currentBossHP = WorldBossController.state.maxBossHP;
        WorldBossController.state.startTime = Date.now();
        WorldBossController.state.totalRewardPool = WorldBossController.WORLD_BOSS_INITIAL_REWARD_POOL;
        WorldBossController.state.winnerDamage.clear();
        WorldBossController.state.contributedTxHashes.clear();
        WorldBossController.state.isSessionEnding = false;
    }

    public static registerDepositContribution(amountInput: unknown, txHashInput?: unknown): boolean {
        const amount = WorldBossController.parseSafeNumber(amountInput);
        if (amount <= 0) {
            return false;
        }

        const txHash = typeof txHashInput === 'string' ? txHashInput.trim().toLowerCase() : '';
        if (txHash.length > 0) {
            if (WorldBossController.state.contributedTxHashes.has(txHash)) {
                return false;
            }

            WorldBossController.state.contributedTxHashes.add(txHash);
        }

        WorldBossController.state.totalRewardPool += amount;
        return true;
    }

    public static getSnapshot(lastDamage: number = 0, attackerId: string = ''): WorldBossSnapshot {
        return WorldBossController.createBaseSnapshot(lastDamage, attackerId);
    }

    public static applyHit(socket: AuthenticatedSocket, data: unknown): WorldBossSnapshot | null {
        const payload = (() => {
            if (typeof data === 'string') {
                try {
                    return JSON.parse(data);
                } catch {
                    return null;
                }
            }

            if (typeof data === 'object' && data !== null) {
                return data as Record<string, unknown>;
            }

            return null;
        })();

        if (!payload) {
            return null;
        }

        const damage = Math.max(0, Math.floor(WorldBossController.parseSafeNumber((payload as Record<string, unknown>).damage)));
        if (damage <= 0 || WorldBossController.state.currentBossHP <= 0) {
            return null;
        }

        WorldBossController.state.currentBossHP = Math.max(0, WorldBossController.state.currentBossHP - damage);

        const attackerId = WorldBossController.getAttackerId(socket);
        const currentDamage = WorldBossController.state.winnerDamage.get(attackerId) ?? 0;
        WorldBossController.state.winnerDamage.set(attackerId, currentDamage + damage);

        return WorldBossController.getSnapshot(damage, attackerId);
    }

    public static async finalizeSession(): Promise<WorldBossSessionResult | null> {
        if (WorldBossController.state.currentBossHP > 0 || WorldBossController.state.isSessionEnding) {
            return null;
        }

        WorldBossController.state.isSessionEnding = true;

        const rewards = await Promise.all(
            WorldBossController.buildRewardDistribution().map(async (entry): Promise<WorldBossRewardEntry> => {
                const hasClaimConfig = WorldBossController.WORLD_BOSS_REWARD_HUB_ADDRESS.length > 0
                    && WorldBossController.WORLD_BOSS_REWARD_TOKEN_ADDRESS.length > 0;
                const isRewardable = hasClaimConfig
                    && entry.rewardValue > 0
                    && WorldBossController.isRewardableWalletId(entry.username);

                if (!isRewardable) {
                    return {
                        ...entry,
                        claimRequest: null,
                        rewardStatus: 'skipped'
                    };
                }

                const claimRequest = await GameDataService.requestClaimToken(entry.username, {
                    hubAddress: WorldBossController.WORLD_BOSS_REWARD_HUB_ADDRESS,
                    tokenAddress: WorldBossController.WORLD_BOSS_REWARD_TOKEN_ADDRESS,
                    amount: entry.rewardAmount,
                    recipient: entry.username,
                    payload: WorldBossController.WORLD_BOSS_REWARD_PAYLOAD,
                });

                return {
                    ...entry,
                    claimRequest,
                    rewardStatus: claimRequest ? 'claim-created' : 'claim-failed'
                };
            })
        );

        return {
            ...WorldBossController.createBaseSnapshot(),
            endedAt: Date.now(),
            totalRewardPool: WorldBossController.state.totalRewardPool,
            rewards
        };
    }

    public static resetSession(): void {
        WorldBossController.resetState();
    }
}
