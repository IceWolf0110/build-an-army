using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    public class InventoryManager : MonoBehaviour
    {
        public static InventoryManager Instance { get; private set; }

        public Dictionary<ItemGunData, int> playerInventory = new Dictionary<ItemGunData, int>();

        public event Action OnInventoryChanged;

        private void Awake()
        {
            // Khởi tạo Singleton
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
            }
            else
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
        }

        public void AddGun(ItemGunData gun)
        {
            if (playerInventory.ContainsKey(gun))
            {
                playerInventory[gun]++;
            }
            else
            {
                playerInventory.Add(gun, 1);
            }

            Debug.Log($"Added {gun.gunName}. You now have {playerInventory[gun]}.");

            OnInventoryChanged?.Invoke();
        }
    }
}
