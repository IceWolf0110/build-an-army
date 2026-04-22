using System.Collections;
using System.Collections.Generic;
using HuynnLib;
using UnityEngine;

namespace Watermelon
{
    public class FakeStore : Singleton<FakeStore>
    {
        [SerializeField] public List<CharacterGraphicsBehavior> skins = new List<CharacterGraphicsBehavior>();
        public int currentSkinID = -1;
        public void BuySkin(int skinID)
        { 
            currentSkinID = skinID;
            
            SaveController.Save();
        }
    }
}
