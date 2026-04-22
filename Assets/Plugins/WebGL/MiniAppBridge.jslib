mergeInto(LibraryManager.library, {
 HandleNotiPermission: function(){
        MyUnityBridge.handleNotificationPermission();
    },
    ShowPopUp: function(noti){
        alert(noti);
    },

    LoginFromUnity: function(urlPtr, jwtPtr) {
        const url = UTF8ToString(urlPtr);
        const jwt = UTF8ToString(jwtPtr);
        if (typeof MyUnityBridge !== "undefined" && typeof MyUnityBridge.login === "function") {
            MyUnityBridge.login(url, jwt).then(result => {
                console.log(`FE call inside unity`);
                SendMessage("MiniAppBridge", "OnLoginResult", JSON.stringify({
                    status: "success",
                    jwt: result.jwt,
                    wallet: result.wallet_address,
                    userData: result.userData
                }));
            }).catch(error => {
                
                SendMessage("MiniAppBridge", "OnLoginResult", JSON.stringify({
                    status: "error",
                    message: error.message || String(error)
                }));
            });
        } else {
            SendMessage("MiniAppBridge", "OnLoginResult", JSON.stringify({
                status: "error",
                message: "Function login not found"
            }));
        }
    },

    DepositFromUnity: function (contractPtr, tokenPtr, amountPtr, payloadPtr, tokenCode) {
        const contract = UTF8ToString(contractPtr);
        const token = UTF8ToString(tokenPtr);
        const amount = parseFloat(UTF8ToString(amountPtr));
        const payload = parseInt(UTF8ToString(payloadPtr));

        console.log(`contract: ${contract} \n token: ${token} \n amount: ${amount} \n payload: ${payload}`);

        if (typeof deposit === "function") {
            deposit(contract, token, amount, payload).then(result => {
                const msg = JSON.stringify({
                    status: "success",
                    hash: result.hash,
                    amount: parseFloat(amount),
                    tokenCode: tokenCode
                });
                SendMessage("MiniAppBridge", "OnDepositResult", msg);
            }).catch(error => {
                const msg = JSON.stringify({
                    status: "error",
                    message: error.message || String(error),
                    amount: parseFloat(amount),
                    tokenCode: tokenCode
                });
                SendMessage("MiniAppBridge", "OnDepositResult", msg);
            });
        } else {
            SendMessage("MiniAppBridge", "OnDepositResult", JSON.stringify({
                status: "error",
                message: "Function deposit not found",
                amount: parseFloat(amount),
                tokenCode: tokenCode
            }));
        }
    },

    GetTokenBalanceFromUnity: function (tokenPtr, walletPtr, tokenCodePtr) {
        const token = UTF8ToString(tokenPtr);
        const wallet = UTF8ToString(walletPtr);
        const tokenCode = UTF8ToString(tokenCodePtr);

        console.log(`get balance: token: ${token}  --  wallet: ${wallet}`);

        if (typeof getTokenBalance === "function") {
            getTokenBalance(token, wallet).then(balance => {
                const msg = JSON.stringify({
                    status: "success",
                    balance: balance,
                    tokenCode: tokenCode
                });
                SendMessage("MiniAppBridge", "OnGetTokenBalanceResult", msg);
            }).catch(error => {
                const msg = JSON.stringify({
                    status: "error",
                    message: error.message || String(error),
                    tokenCode: tokenCode
                });
                SendMessage("MiniAppBridge", "OnGetTokenBalanceResult", msg);
            });
        } else {
            SendMessage("MiniAppBridge", "OnGetTokenBalanceResult", JSON.stringify({
                status: "error",
                message: "Function getTokenBalance not found",
                tokenCode: tokenCode
            }));
        }
    },

    GetUserDataFromUnity: function(userAddressPtr, callbackFuncPtr) {
        var userAddress = UTF8ToString(userAddressPtr);
        
        // Check if the bridge exists [cite: 22]
        if (window.MyUnityBridge && typeof window.MyUnityBridge.getUserData === "function") {
            window.MyUnityBridge.getUserData(userAddress)
              .then(function(result) {
                var resultStr = JSON.stringify(result);
                // Instead of dynCall, use the safer SendMessage pattern [cite: 2, 11, 18]
                // This calls InvokeGetUserDataCallback by name
                SendMessage("MiniAppBridge", "InvokeGetUserDataCallback", resultStr);
              })
              .catch(function (error) {
                var errorStr = JSON.stringify({ error: error.toString() });
                SendMessage("MiniAppBridge", "InvokeGetUserDataCallback", errorStr);
              });
        }
    },

    OpenSwapWldFromUnity: function() {
        if(window.MyUnityBridge && window.MyUnityBridge.openSwapWld)
            window.MyUnityBridge.openSwapWld();
    },

    ClaimFromUnity: function(contractPtr, payloadPtr) {
        const contract = UTF8ToString(contractPtr);
        const payloadStr = UTF8ToString(payloadPtr);

        let payload;
        try {
            payload = JSON.parse(payloadStr);
        } catch (err) {
            SendMessage("MiniAppBridge", "OnClaimResult", JSON.stringify({
                status: "error",
                message: "Payload JSON parse error"
            }));
            return;
        }

        if(payload.amount == 0){
            SendMessage("MiniAppBridge", "OnClaimResult", JSON.stringify({
                status: "error",
                message: ""
            }));
            return;
        }
        

        if (typeof MyUnityBridge !== "undefined" && typeof MyUnityBridge.claim === "function") {
            MyUnityBridge.claim(contract, payload).then(result => {
                SendMessage("MiniAppBridge", "OnClaimResult", JSON.stringify({
                    status: "success",
                    hash: result.hash
                }));
            }).catch(error => {
                SendMessage("MiniAppBridge", "OnClaimResult", JSON.stringify({
                    status: "error",
                    message: error.message || String(error)
                }));
            });
        } else {
            SendMessage("MiniAppBridge", "OnClaimResult", JSON.stringify({
                status: "error",
                message: "Function claim not found"
            }));
        }
    },

    OpenSwapBAA: function(addressStr, payloadStr){

        const address = UTF8ToString(addressStr);
        const payload = UTF8ToString(payloadStr)

          if (typeof swap === "function") {
            swap(address,JSON.parse( payload)).then(hash => {
                const msg = JSON.stringify({
                    status: "success",
                    hash: hash
                });
                SendMessage("MiniAppBridge", "OnCallSwapBAADone", msg);
            }).catch(error => {
                const msg = JSON.stringify({
                    status: "error",
                    message: error.message || String(error),
                });
                SendMessage("MiniAppBridge", "OnCallSwapBAADone", msg);
            });
        } else {
            SendMessage("MiniAppBridge", "OnCallSwapBAADone", JSON.stringify({
                status: "error",
                message: "Function swap not found",
            }));
        }
    }
});
