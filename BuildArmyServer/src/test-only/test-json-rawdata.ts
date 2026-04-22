import { GetClaimPayload } from '../worldapp/GetClaimPayload';

// Test với JSON raw data
async function testJsonRawData() {
    console.log("🔐 Testing JSON Raw Data...\n");
    
    // Raw data JSON
    const rawData = {
        hubAddress: '0xb60B3c5A52E26f8f8F01438F4A5E840C7C2861Ba',
        tokenAddress: '0x2cFc85d8E48F8EAB294be644d9E25C3030863003',
        amount: '1',
        payload: '1',
        recipient: '0x2fDC314c7947A0f9F4b711A508C9770D459b26c7',
        nonce: crypto.randomUUID().replace(/-/g, ''),
      };
    
    // Client với encryption key
    const client = new GetClaimPayload({
      encryptionKey:
        "9e3163794f5743fa92fde7f94a0982ce75432ef18c1399fd0d35315845008128",
      secret: "IlvwLU9D4M*rBTl",
    });
    
    try {
        console.log("=== Test JSON Raw Data ===");
        console.log("Raw data:", rawData);
        console.log("Encryption key: 9e3163794f5743fa92fde7f94a0982ce75432ef18c1399fd0d35315845008128");
        
        // Test encryption/decryption
        console.log("\n--- Encryption/Decryption Test ---");
        const encrypted = client.encrypt(JSON.stringify(rawData));
        console.log("Encrypted:", encrypted);
        
        const decrypted = client.decrypt(encrypted);
        console.log("Decrypted:", decrypted);
        console.log("Match:", decrypted === JSON.stringify(rawData) ? "✅ SUCCESS" : "❌ FAILED");
        
        // Test claim request
        console.log("\n--- Claim Request Test ---");
        const result = await client.sendClaimRequestWithRawData(JSON.stringify(rawData));
        console.log(result);
        console.log("Result:", result !== null ? "✅ SUCCESS" : "❌ FAILED");
        console.log("Response:", result);
        
    } catch (error) {
        console.error("❌ Error:", error);
    }
}

// Run test
testJsonRawData().catch(console.error);
