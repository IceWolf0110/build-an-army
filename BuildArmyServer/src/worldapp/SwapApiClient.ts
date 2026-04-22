import fetch from 'node-fetch';

export interface SwapParamRequest {
  recipient: string;
  tokenIn: string;
  tokenOut: string;
  amountOut: string;
  payload: string;
}

export interface SwapParamResponse {
  // Define the response structure based on the API response
  // You may need to adjust this based on the actual API response
  success: boolean;
  data?: any;
  error?: string;
  message?: string;
}

export class SwapApiClient {
  private baseUrl: string;
  private defaultHeaders: Record<string, string>;

  constructor(baseUrl: string = 'https://api-world-event-listener-dev.nysm.work') {
    this.baseUrl = baseUrl;
    this.defaultHeaders = {
      'accept': '*/*',
      'Content-Type': 'application/json'
    };
  }

  /**
   * Get swap parameters from the API
   * @param request - The swap parameter request data
   * @returns Promise<SwapParamResponse>
   */
  async getSwapParam(request: SwapParamRequest): Promise<SwapParamResponse> {
    try {
      const url = `${this.baseUrl}/api/transaction-request/get-swap-param`;
      
      console.log(request);
      const response = await fetch(url, {
        method: 'POST',
        headers: this.defaultHeaders,
        body: JSON.stringify(request)
      });

      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }

      const data = await response.json();
      
      return {
        success: true,
        data: data
      };
    } catch (error) {
      console.error('Error getting swap parameters:', error);
      return {
        success: false,
        error: error instanceof Error ? error.message : 'Unknown error occurred'
      };
    }
  }

  /**
   * Set custom headers for API requests
   * @param headers - Custom headers to add or override
   */
  setHeaders(headers: Record<string, string>): void {
    this.defaultHeaders = { ...this.defaultHeaders, ...headers };
  }

  /**
   * Set the base URL for API requests
   * @param baseUrl - The new base URL
   */
  setBaseUrl(baseUrl: string): void {
    this.baseUrl = baseUrl;
  }

  /**
   * Get current base URL
   * @returns The current base URL
   */
  getBaseUrl(): string {
    return this.baseUrl;
  }
}

// Export a default instance for convenience
export const swapApiClient = new SwapApiClient();
