using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Watermelon
{
    [System.Serializable]
    public class EnemyLevelData : AbstractLevelDataWithDrop
    {
        [SerializeField] private float health;

        [SerializeField] private bool statCopyPlayer;
        
        [SerializeField] float damage;
        [SerializeField, Tooltip("This will randomize from damage to damageRandomPoint. damageRandomPoint == 0 -> no random")] float damageRandomPoint;
        [SerializeField] float fireRate;
        [SerializeField] bool extendedRange = false;
        [SerializeField, Tooltip("This will randomize from fireRate to fireRateRandomPoint. fireRateRandomPoint == 0 -> no random")] float fireRateRandomPoint;
        [SerializeField] string gunId;
        [SerializeField, Tooltip("These Add Ons will be spawned as a child of the enemy's Transform")] private List<EnemyAddOn> additionalAddOns;
        
        public float Health => health;
        public bool StatCopyPlayer => statCopyPlayer;
        public float Damage => damage;
        public float DamageRandomPoint => damageRandomPoint;
        public float FireRate => fireRate;
        public bool ExtenedRange => this.extendedRange;
        public float FireRateRandomPoint => fireRateRandomPoint;
        public string GunId => gunId;
        public List<EnemyAddOn> AdditionalAddOns => additionalAddOns;
    }
}
