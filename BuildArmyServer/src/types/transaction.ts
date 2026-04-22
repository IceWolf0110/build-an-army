
export interface TransactionResponse {
    transactionId: string,
    transactionHash: string,
    transactionStatus: string,
    miniappId: string,
    updatedAt: string,
    network: string,
    fromWalletAddress: string,
    toContractAddress: string
}

export interface TransactionDetail{
    id: string,
    created_at: string,
    updated_at: string,
    type: string,
    hash: string,
    timestamp: number,
    blockNumber: number,
    hubAddress: string,
    tokenAddress: string,
    userAddress: string,
    amount: string,
    payload: string,
    claimId: string,
    context: string
}