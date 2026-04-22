using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    public class AlignGunHolder : MonoBehaviour
    {
        public Transform rightHand;
        public Transform gunHolder;

        void Start()
        {
            if (rightHand != null && gunHolder != null)
            {
                gunHolder.position = rightHand.position;
            }
        }
    }
}
