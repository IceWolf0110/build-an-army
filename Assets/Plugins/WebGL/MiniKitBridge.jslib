// Assets/Plugins/WebGL/MiniKitBridge.jslib
// This merges JavaScript functions into the Unity WebGL build.

mergeInto(LibraryManager.library, {

  // This is the function C# will call to start the request.
  GetUsernameJS: function (walletId) {
    // 1. Convert the wallet address from C# string (pointer) to JS string
    const walletIdStr = UTF8ToString(walletId);
    console.log("MiniKitBridge: Requesting username for " + walletIdStr);

    // 2. Access MiniKit which is injected by World App into the window.
    // Ensure MiniKit is initialized before this call is made.
    if (window.MiniKit) {
      window.MiniKit.getUserByAddress(walletIdStr)
        .then(function (user) {
          // Success! Prepare the JSON response.
          // Fallback to "Unknown" or ENS format if no username.
          const result = {
            walletId: walletIdStr,
            username: user.username || (walletIdStr.substring(0,6) + "...")
          };
          const jsonResponse = JSON.stringify(result);
          
          // 3. Send the response back to Unity.
          // ("Target GameObject", "Method to Call", "String Payload")
          SendMessage("MiniAppBridge", "OnUsernameReceived", jsonResponse);
        })
        .catch(function (error) {
          console.error("MiniKit Error:", error);
          // Return an error/fallback state so Unity can handle it.
          const errorResponse = JSON.stringify({ 
              walletId: walletIdStr, 
              username: "Error" 
          });
          SendMessage("MiniAppBridge", "OnUsernameReceived", errorResponse);
        });
    } else {
      console.warn("MiniKit is not available.");
       // Handle case where game is running outside World App (like local testing)
    }
  }
});