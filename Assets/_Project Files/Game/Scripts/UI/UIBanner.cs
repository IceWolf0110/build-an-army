using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Watermelon
{
    public class UIBanner : MonoBehaviour
    {
        [SerializeField] Image BannerImage;
        [SerializeField] Button pvpBtn;
        
        

        public void ClickButton_Banner()
            {
                GameController.Unload(null);
                Tween.RemoveAll();
                SceneManager.LoadScene("PVP");
            }
        }
    }

    