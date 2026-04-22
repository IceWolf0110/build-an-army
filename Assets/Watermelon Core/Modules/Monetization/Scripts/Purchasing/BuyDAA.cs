using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using DVAH;
using HuynnLib;
using SimpleJSON;
using UnityEngine;

namespace Watermelon
{
    public class BuyDAA : MonoBehaviour
    {
        string[] BAAs = new string[5] { "150", "450", "1000","5000","10000" };
        string[] WLDs = new string[5] { "0.2", "0.6", "1.34","6.66", "13.34" };

        public void Deposit(int ID)
        {
            float amountFloat = 0;
            float.TryParse(WLDs[ID], NumberStyles.Float, CultureInfo.InvariantCulture,out amountFloat);
            Debug.Log($"WLD parse price: {amountFloat}");
            if (CurrencyController.GetCurrency(CurrencyType.WLD).Amount < amountFloat)
            {
                MiniAppBridge.Instant.popUpAction("Not enough WLD", "Buy now", MiniAppBridge.Instant.OpenSwapWld);
                return;
            }

            // MiniAppBridge.Instant.CallDeposit(WLDs[ID], "803", callback: (isSuccess, result) =>
            // {
            //     if (!isSuccess)
            //     {
            //         Debug.LogError(result.message); 
            //         return;
            //     }
            //     var req = new RequestBase("api/user/buyDAA", $"{{\"amount\": {BAAs[ID]}, \"hash\":\"{result.hash}\" }}");
            //     _ = req.Send();

            //     Claim(int.Parse(BAAs[ID]));
            // });

            MiniAppBridge.Instant.CallSwapBAA(BAAs[ID]);

        }

        public void Claim(int amount)
        {
            MiniAppBridge.Instant.OnClaimSuccess += (result) =>
            {
                IEnumerator waitUpdateDAA()
                {
                    var json = JsonUtility.ToJson(result);
                    var req = new RequestBase("api/user/confirm-claim-payload", json);
                    _ = req.Send();

                     yield return new WaitUntil(() => req.isDone);

                    // var dataParse = JSON.Parse(req.response);
                    // if (dataParse["success"].AsBool)
                    // {
                    //     CurrencyController.Set(CurrencyType.BAA, dataParse["data"]["DAA"].AsInt);
                    // }
                }

                StartCoroutine(waitUpdateDAA());
            };
            MiniAppBridge.Instant.ClaimTokenDAL(amount);
        }
    }
}
