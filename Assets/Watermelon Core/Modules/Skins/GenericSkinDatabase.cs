using System;
using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    /// <example>
    /// [CreateAssetMenu(fileName = "Type Skin Database", menuName = "Data/Skins/Type Skin Database")]
    /// </example>
    public abstract class GenericSkinDatabase<T> : AbstractSkinDatabase where T : ISkinData
    {
        [SerializeField] List<T> skins;
        public List<T> Skins => skins;

        public override int SkinsCount => skins.Count;

        public override Type SkinType => typeof(T);

        public override void Init()
        {
            for (int i = 0; i < skins.Count; i++)
            {
                skins[i].Init(this);
            }
        }

        public override ISkinData GetSkinData(int index)
        {
            return skins[index];
        }

        public override ISkinData GetSkinData(string id)
        {
            for (int i = 0; i < skins.Count; i++)
            {
                ISkinData data = skins[i];

                if (data.ID == id) return data;
            }

            return null;
        }
    }
}
