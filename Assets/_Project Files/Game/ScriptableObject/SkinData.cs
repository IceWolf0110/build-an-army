using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    [CreateAssetMenu(fileName = "SkinData", menuName = "Tundayne/Skin Data")]
    public class SkinData : AbstractSkinData
    {
        public string skinName;
        public Sprite skinIcon;
        public CharacterGraphicsBehavior skinPrefab;
        public CurrencyAmount price;
    }
}
