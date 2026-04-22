import { env } from "process";
import { TransactionDetail, TransactionResponse } from "../types/transaction";
import dotenv from "dotenv"; 
import { hashExists } from "../db/couchbaseClient";

dotenv.config();

function delay(ms: number): Promise<void> {
    return new Promise(resolve => setTimeout(resolve, ms));
}

export const getTransactionHash = async (transactionID: string): Promise<TransactionResponse> => {
   
    const uri = `https://developer.worldcoin.org/api/v2/minikit/transaction/${transactionID}?app_id=${process.env.WORLDAPP_ID}&type=transaction`;

    // Make the API call
    const response = await fetch(uri);

    // Check if response is ok
    if (!response.ok) {
        const errorText = await response.text();
        throw new Error(`HTTP ${response.status}: ${response.statusText}. ${errorText}`);
    }

    // Parse response
    const result: TransactionResponse = await response.json();

    if(!result.transactionHash){
        await delay(1000);
        return getTransactionHash(transactionID);
    }

    return result;

}

export const getTransactionDetail = async (hash: string): Promise<TransactionDetail | null> => {
   
   const uri = `http://api-world-event-listener-dev.nysm.work/api/event/hash/${hash}`
   console.log(uri);
   try {
    const response = await fetch(uri, {
      method: "GET",
      headers: {
        "Accept": "*/*",
        "User-Agent": "curl/8.1.2",
        "Accept-Encoding": "identity",
        "Connection": "close",
      },
    });

    if (!response.ok) {
      throw new Error(`HTTP error! status: ${response.status}`);
    }
   
    const data = await response.json(); 
    if (!data) {
      throw new Error("Empty response body");
    }

    if((data as TransactionDetail).tokenAddress !== env.TOKEN_BAA && (data as TransactionDetail).tokenAddress !== env.TOKEN_WLD)
        return null;
   
    return data as TransactionDetail;
  } catch (error) {
    console.error("Error fetching event detail:", error);
    await delay(1000);
    return getTransactionDetail(hash);
  }
 
}

export const getTransDetailtFromHash = async (hash: string): Promise<boolean | TransactionDetail> => {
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

    //const amount = parseFloat(transactionDetail.amount) / 1000000000000000000;
    return transactionDetail;
}