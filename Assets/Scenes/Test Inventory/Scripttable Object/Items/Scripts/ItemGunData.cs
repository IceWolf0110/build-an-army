using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    public enum GunRank
    {
        D,
        C,
        B,
        A,
        S
    }
    [CreateAssetMenu(fileName = "New GunData", menuName = "Tundayne/Gacha/Gun Data")]
    public class ItemGunData : ScriptableObject
    {
        [Header("Info")]
        public string gunName;
        public Sprite icon;
        public GameObject prefab;

        [Header("Gacha Settings")]
        public GunRank rank;
        [Tooltip("Tỷ lệ rớt của súng này. Không cần phải là %, chỉ cần là một con số để so sánh.")]
        public float dropRate;
    }
}
