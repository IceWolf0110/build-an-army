using System.Collections;
using System.Collections.Generic;
using HuynnLib;
using UnityEngine;

namespace Watermelon
{
    public class ChestManager : Singleton<ChestManager> {
        [SerializeField] private ItemContainer everyItemContainer;
        [SerializeField] private ItemContainerGroup chestItemContainerGroup;
        
        public static event RewardCallback OnRewarded;
        public delegate void RewardCallback(ItemBase rewardItem, int amount);

        private void Start()
        {
            //Init();
        }

        public void Init()
        {
            chestItemContainerGroup.Init();
        }
        
        /// <summary>
        /// Call this to open chest
        /// </summary>
        /// <param name="chestTier">The tier of the chest to open</param>
        /// <returns>The ItemBase that is rewarded</returns>
        public (ItemBase rewardedItem, int rewardAmount) OpenChest(EContainerTier chestTier)
        {
            if(!CanGacha()) return (null, -1);

            RunChestAnimation();

            var rewarded = chestItemContainerGroup.OpenContainerOfTier(chestTier);
            var item = rewarded.rewardedItem;
            var amount = rewarded.rewardAmount;
            
            if (item) {
                Debug.Log("Name: " + item.name + ", DropRate: " + item.dropRate);

                AddItem(item, amount);

                ShowItem(item);

                OnRewarded?.Invoke(item, 1);
            }
            
            return rewarded;
        }

        [ContextMenu("PrintSavedItems")]
        public void PrintSavedItems() {
            foreach (var item in everyItemContainer.Items) {
                Debug.Log($"{item.itemName} : {item.CurrentAmount}");
            }
        }

        bool CanGacha()
        {
            return true;
        }

        void RunChestAnimation()
        {

        }

        void ShowItem(ItemBase item)
        {

        }

        public void AddItem(string itemId, int amount)
        {
            ItemBase itemBase = GetItemBaseInEveryContainer(itemId);

            if (itemBase != null)
            {
                AddItem(itemBase, amount);
            }
        }

        public void AddItem(ItemBase itemBase, int amount)
        {
            itemBase.AddItem(amount);
            OnRewarded?.Invoke(itemBase, amount);
        }
        
        public ItemBase GetItemBaseInEveryContainer(string itemId)
        {
            return everyItemContainer.GetItemBase(itemId);
        }

        [ContextMenu("Open Tier0")]
        private void OpenTier0() {
            OpenChest(EContainerTier.Tier0);
        }
        
        [ContextMenu("Open Tier1")]
        private void OpenTier1() {
            OpenChest(EContainerTier.Tier1);
        }
        
        [ContextMenu("Open Tier2")]
        private void OpenTier2() {
            OpenChest(EContainerTier.Tier2);
        }
    }
}
