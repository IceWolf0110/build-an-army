using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    public class TargetDetector : MonoBehaviour
    {
        private List<ITargetable> detectedTargets = new List<ITargetable>();
        
        public bool HasDetectedTargets => detectedTargets.Count > 0;
        public ITargetable FirstDetectedTarget => detectedTargets.Count > 0 ? detectedTargets[0] : null;

        public event SimpleCallback OnFirstTargetDetected;
        public event SimpleCallback OnNoMoreTargetsDetected;

        private Collider collider;

        public void Init()
        {
            collider = GetComponent<Collider>();
            collider.enabled = true;

            ObstacleBehavior.OnObstacleDestroyed += RemoveTarget;
        }

        private void LateUpdate() {
            if (detectedTargets.Count == 0) return;
            while (detectedTargets[0] == null || !detectedTargets[0].GetGameObject().activeSelf) {
                RemoveTarget(detectedTargets[0]);
            }
        }

        private void RemoveTarget(ITargetable target)
        {
            if (target == null) return;
            
            target.OnDeath -= OnTargetDeath;
            
            if (detectedTargets.Contains(target))
            {
                detectedTargets.Remove(target);

                if (detectedTargets.Count == 0)
                {
                    OnNoMoreTargetsDetected?.Invoke();
                }
            }
        }

        public void Clear()
        {
            detectedTargets.Clear();

            OnFirstTargetDetected = null;
            OnNoMoreTargetsDetected = null;
        }

        private void OnTriggerEnter(Collider other)
        {
            ITargetable target = other.gameObject.GetComponent<ITargetable>();

            if(target != null && !detectedTargets.Contains(target))
            {
                detectedTargets.Add(target);
                target.OnDeath += OnTargetDeath;

                if(detectedTargets.Count == 1)
                {
                    OnFirstTargetDetected?.Invoke();
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            ITargetable target = other.gameObject.GetComponent<ITargetable>();

            RemoveTarget(target);
        }

        private void OnTargetDeath(ITargetable target) {
            RemoveTarget(target);
        }
    }
}