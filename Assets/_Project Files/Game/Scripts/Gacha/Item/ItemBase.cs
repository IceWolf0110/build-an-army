using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    [CreateAssetMenu(fileName = "ItemBase", menuName = "Gacha/ItemData")]
    public class ItemBase : ScriptableObject
    {
        [SerializeField, UniqueID] string id;
        public string itemName;
        public int dropRate = 0;
        public Sprite icon;
        
        public string ID => id;
        public int Hash { get; private set; }
		
        public int CurrentAmount => save.CurrentAmount;

        private ItemSave save;

        public virtual void Init()
        {
            save = SaveController.GetSaveObject<ItemSave>(id);
            Hash = id.GetHashCode();
        }

        public void AddItem(int amount)
        {
            save.CurrentAmount += amount;
        }
    }
}
