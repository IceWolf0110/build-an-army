using System.Collections.Generic;
using UnityEngine;

namespace Watermelon {
	[CreateAssetMenu(fileName = "Item Container", menuName = "Gacha/Item Container")]
	public class ItemContainer : ScriptableObject {
		[SerializeField] private List<ItemBase> items;
		public List<ItemBase> Items => items;
		
		private float totalDropRate = 0f;
		private bool isInit = false;
		
		public void Init() {
			foreach (var item in items) {
				item.Init();
			}
			
			totalDropRate = 0f;
			foreach (var item in Items)
			{
				totalDropRate += item.dropRate;
			}
			Debug.Log(totalDropRate);
			
			isInit = true;
		}
		
		public ItemBase GetItemBase(int index)
		{
			return items[index];
		}

		public ItemBase GetItemBase(string id) {
			foreach (var data in items) {
				if (data.ID == id) return data;
			}

			return null;
		}

		public (ItemBase rewardedItem, int rewardAmount) OpenChest() {
			ItemBase itemGacha = GetGachaItem();
			return (itemGacha, 1);
		}
		
		public ItemBase GetGachaItem()
		{
			float randomPoint = Random.Range(0, totalDropRate);
			Debug.Log(randomPoint);

			foreach (var item in Items)
			{
				if (randomPoint < item.dropRate) return item;
				randomPoint -= item.dropRate;
			}

			return Items[^1];
		}
	}
}