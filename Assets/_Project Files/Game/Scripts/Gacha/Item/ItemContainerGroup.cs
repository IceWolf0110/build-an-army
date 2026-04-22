using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Watermelon {
	[CreateAssetMenu(fileName = "Item Container Group", menuName = "Gacha/Item Container Group")]
	public class ItemContainerGroup : ScriptableObject {
		[SerializeField] private List<TieredItemContainer> _tieredItemContainers;

		public void Init() {
			foreach (TieredItemContainer tieredItemContainer in _tieredItemContainers) {
				tieredItemContainer.itemContainer.Init();
			}
		}
		
		public ItemContainer GetItemContainer(EContainerTier tier) {
			foreach (TieredItemContainer tieredItemContainer in _tieredItemContainers) {
				if (tieredItemContainer.tier == tier) return tieredItemContainer.itemContainer;
			}

			return null;
		}

		public (ItemBase rewardedItem, int rewardAmount) OpenContainerOfTier(EContainerTier tier) {
			var container = GetItemContainer(tier);
			return !container ? (null, -1) : container.OpenChest();
		}
	}

	[System.Serializable]
	public struct TieredItemContainer {
		public EContainerTier tier;
		[FormerlySerializedAs("item")] public ItemContainer itemContainer;
	}

	public enum EContainerTier {
		[InspectorName("Tier0 - Common")] Tier0,
		[InspectorName("Tier1 - Rare")] Tier1,
		[InspectorName("Tier2 - Epic")] Tier2,
		[InspectorName("Tier3 - Legendary")] Tier3
	}
}