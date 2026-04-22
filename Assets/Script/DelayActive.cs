using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    public class DelayActive : MonoBehaviour
    {
        [SerializeField] float time = 3;
        [SerializeField] List<GameObject> delayActiveObjList = new List<GameObject>();

        Coroutine coroutine;
        void Start()
        {
            foreach (var itemm in delayActiveObjList)
            {
                itemm.SetActive(false);
            }
            coroutine = StartCoroutine(waitDelay());
        }

        IEnumerator waitDelay()
        {
            yield return new WaitForSecondsRealtime(time);
            foreach (var itemm in delayActiveObjList)
            {
                itemm.SetActive(true);
            }
        }

        void OnDestroy()
        {
            if (coroutine != null)
                StopCoroutine(coroutine);
        }

        void OnDrawGizmosSelected()
        {
          foreach (var itemm in delayActiveObjList)
            {
                itemm.SetActive(false);
            }    
        }
    }
}
