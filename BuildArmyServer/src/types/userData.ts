import { ClaimResponse } from "../worldapp/GetClaimPayload"

export interface userData {
    walletAddress: string,
    BAA: number,
    level: number,
    upgrade: upgrade[],
    skins: string[],
    currentSkin: string,
    ClaimRequest: ClaimResponse[],
}

export interface upgrade{
    id: string,
    type: upgradeType,
    level: number
}

export interface upgradeType{
    Damage: number,
    FireRate: number,
    PlayerHealth: number
}
