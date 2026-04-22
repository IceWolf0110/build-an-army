using System;
using System.Collections;
using System.Collections.Generic;
using HuynnLib;
using KyleDulce.SocketIo;
using SimpleJSON; 
using UnityEngine;

public class NetworkingPeer : Singleton<NetworkingPeer>
{

    KyleDulce.SocketIo.Socket _socket;

    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(this.gameObject);
    }

    public void ConnectToServer(Action onConnected = null)
    {
        Debug.Log("Connecting to server...");
        string data = "{\"auth\":{\"token\":\"" + Module.jwt + "\"} }";

        _socket = SocketIo.establishSocketConnection(Module.baseUrl, data);
        _socket.connect();
    }

    void OnDestroy() {
        _socket?.disconnect();
    }

    public void EmmitEvent(string name, string data)
    {
        _socket?.emit(name, data);
    }

    public void EmmitEncryptedEvent(string name, string data)
    {
        string encryptedData = HnnEncrypt.EncryptDataWithAes(data, HexToBase64(HnnEncrypt.keyParse1), out string _);
        _socket?.emit(name, encryptedData);
    }

    public void ListenEvent(string name, Action<string> callback) {
        StartCoroutine(DelaySocket());
        return;

        IEnumerator DelaySocket() {
            float timeRemaining = 10f;
            while (_socket == null && timeRemaining > 0f) {
                timeRemaining -= Time.deltaTime;
                yield return null;
            }
            
            _socket?.on(name,callback);
        }
    }

    public void ListenEncryptedEvent(string name, Action<string> callback)
    {
        _socket?.on(name, (encryptedData) => {
            string decryptedData = HnnEncrypt.DecryptDataWithAes(encryptedData, HexToBase64(HnnEncrypt.keyParse1));
            callback(decryptedData);
        });
    }

    public void RemoveListener(string name,Action<string> callback)
    {
        _socket?.off(name,callback);
    }
 
    private string HexToBase64(string hex)
    {
        byte[] bytes = new byte[hex.Length / 2];
        for (int i = 0; i < hex.Length; i += 2)
        {
            bytes[i / 2] = Convert.ToByte(hex.Substring(i, 2), 16);
        }
        return Convert.ToBase64String(bytes);
    }
}
