using System;
using System.Collections;
using DVAH;
using HuynnLib;
using SimpleJSON;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Watermelon;
using static MiniAppBridge;

namespace K2V.Scripts.UI {
    public class UIMailDetailPanel : MonoBehaviour {
        [SerializeField] private UIMainMenu mainMenu;
        [SerializeField] private TextMeshProUGUI contentText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button claimRewardButton;

        private void Awake() {
            if (closeButton != null) {
                closeButton.onClick.AddListener(Hide);
            }
        }

        public void Show(string content, string mailID) {
            if (contentText != null) {
                contentText.text = content;
            }

            claimRewardButton.onClick.RemoveAllListeners();
            claimRewardButton.onClick.AddListener(() => {
                IEnumerator claimRewardCoroutine() {
                    object data = new { mailID = mailID };
                    var req = new RequestBase("api/mail/claimRewards", JSON.ToJSON(data));
                    _ = req.Send();

                    yield return new WaitUntil(() => req.isDone);

                    var dataRes = JSON.Parse(req.response);

                    if (!dataRes["success"].AsBool) {
                        MiniAppBridge.Instant.ShowNoti("Claim failed. Please try again.");
                        yield break;
                    }

                    var payloadArray = dataRes["data"].AsArray;

                    // If the array is empty, everything was already claimed!
                    if (payloadArray == null || payloadArray.Count == 0) {
                        MiniAppBridge.Instant.ShowNoti("Rewards already claimed!");
                        gameObject.SetActive(false);
                        yield break;
                    }

                    for (int i = 0; i < payloadArray.Count; i++) {
                        ClaimPayload result = JsonUtility.FromJson<ClaimPayload>(payloadArray[i].ToString());

                        // Grab the tokenType we injected from the backend!
                        int currentTokenType = payloadArray[i]["tokenType"].AsInt;

                        bool isClaimFinished = false;
                        bool didClaimSucceed = false;

                        Action<ClaimResult> handleClaimSuccess = null;
                        Action<ClaimResult> handleClaimFail = null;

                        handleClaimSuccess = (ClaimResult claimResult) => {
                            isClaimFinished = true;
                            didClaimSucceed = true;

                            // Unsubscribe
                            MiniAppBridge.Instant.OnClaimSuccess -= handleClaimSuccess;
                            MiniAppBridge.Instant.OnClaimFail -= handleClaimFail;
                        };

                        handleClaimFail = (ClaimResult claimResult) => {
                            isClaimFinished = true;
                            didClaimSucceed = false;

                            MiniAppBridge.Instant.OnClaimSuccess -= handleClaimSuccess;
                            MiniAppBridge.Instant.OnClaimFail -= handleClaimFail;
                        };

                        MiniAppBridge.Instant.OnClaimSuccess += handleClaimSuccess;
                        MiniAppBridge.Instant.OnClaimFail += handleClaimFail;

                        // Trigger the wallet popup
                        MiniAppBridge.Instant.CallClaim(EnvLoader.Current.CONTRACT_ADDR, result);

                        // Freeze until they approve or reject
                        yield return new WaitUntil(() => isClaimFinished);

                        if (!didClaimSucceed) {
                            MiniAppBridge.Instant.ShowNoti("Claim cancelled.");
                            break; // Stop the loop, don't ask for the next token
                        }
                        else {
                            // SUCCESS! Tell the backend to update the database for THIS token type
                            var socketData = new {
                                mailID = mailID,
                                tokenType = currentTokenType
                            };

                            // REPLACE THIS line with your actual Socket Emit code
                            NetworkingPeer.Instant.EmmitEvent("confirmRewardClaim", JSON.ToJSON(socketData));

                            // Optional: Add a tiny wait so the UI doesn't slam them with the next popup instantly
                            yield return new WaitForSeconds(0.5f);
                        }
                    }

                    gameObject.SetActive(false);
                    
                    // Load Mails again
                    mainMenu.LoadMails();
                }

                StartCoroutine(claimRewardCoroutine());
            });
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}