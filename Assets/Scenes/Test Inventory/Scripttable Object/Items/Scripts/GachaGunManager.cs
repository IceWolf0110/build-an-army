using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    public class GachaGunManager : MonoBehaviour
    {
        [SerializeField] private List<ItemGunData> gunPool;

        private float totalWeight;

        void Awake()
        {
            CalculateTotalWeight();
        }

        private void CalculateTotalWeight()
        {
            totalWeight = 0;
            foreach (var gun in gunPool)
            {
                totalWeight += gun.dropRate;
            }
        }

        public ItemGunData GetRandomGun()
        {
            float randomValue = Random.Range(0, totalWeight);
            float cumulativeWeight = 0;

            foreach (var gun in gunPool)
            {
                cumulativeWeight += gun.dropRate;
                if (randomValue <= cumulativeWeight)
                {
                    return gun;
                }
            }
            return null; 
        }
    }
}
