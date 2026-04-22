import { verifySiweMessage } from "./siwe";

// Export SwapApiClient for external use
export { SwapApiClient, swapApiClient, SwapParamRequest, SwapParamResponse } from "./SwapApiClient";

export type MiniAppWalletAuthSuccessPayload = {
  status: string;
  message: string;
  signature: string;
  address: string;
  version: number;
};

export namespace WorldApp {
  export async function verifyWorldAppPayload(
    nonce: string,
    payload: MiniAppWalletAuthSuccessPayload
  ) {
    try {
      if (payload.status !== "success") return false;

      const verifyResult = await verifySiweMessage(payload, nonce);

      if (!verifyResult) return false;
      const isValid = verifyResult.isValid;
      if (!isValid) return false;

      const { domain, uri, address } = verifyResult.siweMessageData;
      const isValidDomainUri = verifyDomainUri(domain, uri);

      if (!isValidDomainUri) return false;

      return address;
    } catch (err) {
      console.log(err);
      return false;
    }
  }

  // can enable verify domain here (whitelist domain login)
  export function verifyDomainUri(domain: string, uri: string) {
    // const isValidDomain = env.worldApp.domains.includes(domain); (config in env)
    // const isValidUri = env.worldApp.uris.includes(uri); (config in env)
    // if (isValidDomain && isValidUri) return true;
    // return false;
    return true
  }
}
