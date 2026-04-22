using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    public interface ITargetable {
        event Action<ITargetable> OnDeath;
        
        GameObject GetGameObject();
        void GetHit(float damage, Vector3 hitPoint, float gunModifier = 1);
    }
}