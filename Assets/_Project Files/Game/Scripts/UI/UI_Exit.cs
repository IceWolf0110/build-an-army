using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    public class UI_Exit : MonoBehaviour
    {
        [SerializeField] GameObject ExitBanner;

        public void DisableBanner()
        {
            ExitBanner.SetActive(false);
        }
    }
}
