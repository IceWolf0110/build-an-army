import { SwapApiClient, SwapParamRequest } from '../worldapp/SwapApiClient';

// Example usage of SwapApiClient
async function exampleUsage() {
  // Create a new instance of SwapApiClient
  const swapClient = new SwapApiClient();

  // Example request data matching your curl command
  const swapRequest: SwapParamRequest = {
    recipient: "user_wallet",
    tokenIn: "0x2cFc85d8E48F8EAB294be644d9E25C3030863003",
    tokenOut: "0xBdb318C73C79957Bc38ED92Ef55398F786D8b608",
    amountOut: "10",
    payload: "1"
  };

  try {
    // Send the swap parameter request
    const response = await swapClient.getSwapParam(swapRequest);
    
    if (response.success) {
      console.log('Swap parameters received successfully:');
      console.log(JSON.stringify(response.data, null, 2));
    } else {
      console.error('Failed to get swap parameters:', response.error);
    }
  } catch (error) {
    console.error('Error in swap request:', error);
  }
}

// Example with custom configuration
async function exampleWithCustomConfig() {
  const swapClient = new SwapApiClient('https://api-world-event-listener-prod.nysm.work');
  
  // Add custom headers if needed
  swapClient.setHeaders({
    'Authorization': 'Bearer your-token-here',
    'X-Custom-Header': 'custom-value'
  });

  const swapRequest: SwapParamRequest = {
    recipient: "user_wallet",
    tokenIn: "0x2cFc85d8E48F8EAB294be644d9E25C3030863003",
    tokenOut: "0xBdb318C73C79957Bc38ED92Ef55398F786D8b608",
    amountOut: "10",
    payload: "1"
  };

  const response = await swapClient.getSwapParam(swapRequest);
  return response;
}

// Export the example functions
export { exampleUsage, exampleWithCustomConfig };
