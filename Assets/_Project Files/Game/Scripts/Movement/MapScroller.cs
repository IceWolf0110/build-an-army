using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Watermelon
{
    public class MapScroller : MonoBehaviour
    {
        [SerializeField] private LayerMask scrolledLayers;
        [SerializeField] private float refreshInterval = 0.5f;
        [SerializeField] private bool loopSegments = true;
        [SerializeField] private float recycleBehindDistance = 25f;
        [SerializeField] private float recycleSpacing = 0.5f;
        [SerializeField] private Transform recycleReference;

        private readonly List<Transform> targets = new List<Transform>();
        private readonly Dictionary<Transform, float> targetLengths = new Dictionary<Transform, float>();
        private readonly Dictionary<Transform, int> targetGroups = new Dictionary<Transform, int>();
        private readonly Dictionary<int, float> groupFrontEdges = new Dictionary<int, float>();
        private bool isRunning;
        private float speed;
        private float nextRefreshTime;

        public void Configure(float moveSpeed, bool running)
        {
            speed = Mathf.Max(0f, moveSpeed);
            isRunning = running;

            if (!isRunning)
            {
                targets.Clear();
                targetLengths.Clear();
                targetGroups.Clear();
                return;
            }

            RebuildTargets();
            nextRefreshTime = Time.time + Mathf.Max(0.1f, refreshInterval);
        }

        private void Update()
        {
            if (!isRunning || speed <= 0f)
                return;

            if (Time.time >= nextRefreshTime)
            {
                RebuildTargets();
                nextRefreshTime = Time.time + Mathf.Max(0.1f, refreshInterval);
            }

            Vector3 delta = Vector3.back * (speed * Time.deltaTime);
            for (int i = 0; i < targets.Count; i++)
            {
                Transform target = targets[i];
                if (target == null)
                    continue;

                target.position += delta;
            }

            if (loopSegments)
            {
                RecycleSegmentsIfNeeded();
            }
        }

        private void RebuildTargets()
        {
            targets.Clear();
            targetLengths.Clear();
            targetGroups.Clear();

            for (int sceneIndex = 0; sceneIndex < SceneManager.sceneCount; sceneIndex++)
            {
                Scene scene = SceneManager.GetSceneAt(sceneIndex);
                if (!scene.isLoaded)
                    continue;

                GameObject[] roots = scene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    CollectTargetsRecursive(roots[i].transform, false);
                }
            }

            if (PoolManager.DefaultContainer != null)
            {
                CollectTargetsRecursive(PoolManager.DefaultContainer, false);
            }
        }

        private void CollectTargetsRecursive(Transform current, bool parentMatched)
        {
            if (current == null)
                return;

            bool matched = IsInLayerMask(current.gameObject.layer, scrolledLayers);
            if (matched && !parentMatched)
            {
                targets.Add(current);
                targetLengths[current] = GetSegmentLength(current);
                targetGroups[current] = ResolveRecycleGroup(current);
                return;
            }

            for (int i = 0; i < current.childCount; i++)
            {
                CollectTargetsRecursive(current.GetChild(i), parentMatched || matched);
            }
        }

        private static bool IsInLayerMask(int layer, LayerMask mask)
        {
            return (mask.value & (1 << layer)) != 0;
        }

        private void RecycleSegmentsIfNeeded()
        {
            if (targets.Count == 0)
                return;

            float referenceZ = recycleReference != null ? recycleReference.position.z : 0f;
            float recycleLineZ = referenceZ - Mathf.Max(0f, recycleBehindDistance);
            BuildGroupFrontEdges();

            for (int i = 0; i < targets.Count; i++)
            {
                Transform target = targets[i];
                if (target == null)
                    continue;

                float length = GetLengthForTarget(target);
                float halfLength = length * 0.5f;
                float backEdgeZ = target.position.z - halfLength;

                if (backEdgeZ > recycleLineZ)
                    continue;

                int group = GetGroupForTarget(target);
                float frontEdgeZ = GetFrontEdgeZ(group);
                float newCenterZ = frontEdgeZ + halfLength + Mathf.Max(0f, recycleSpacing);
                target.position = new Vector3(target.position.x, target.position.y, newCenterZ);
                groupFrontEdges[group] = newCenterZ + halfLength;
            }
        }

        private void BuildGroupFrontEdges()
        {
            groupFrontEdges.Clear();

            for (int i = 0; i < targets.Count; i++)
            {
                Transform target = targets[i];
                if (target == null)
                    continue;

                int group = GetGroupForTarget(target);
                float halfLength = GetLengthForTarget(target) * 0.5f;
                float edge = target.position.z + halfLength;

                if (!groupFrontEdges.TryGetValue(group, out float currentMax) || edge > currentMax)
                {
                    groupFrontEdges[group] = edge;
                }
            }
        }

        private float GetFrontEdgeZ(int group)
        {
            if (groupFrontEdges.TryGetValue(group, out float maxZ))
                return maxZ;

            return 0f;
        }

        private float GetLengthForTarget(Transform target)
        {
            if (target != null && targetLengths.TryGetValue(target, out float length))
                return Mathf.Max(0.1f, length);

            return 10f;
        }

        private static float GetSegmentLength(Transform target)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0)
                return 10f;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return Mathf.Max(0.1f, bounds.size.z);
        }

        private int ResolveRecycleGroup(Transform target)
        {
            if (target == null)
                return 0;

            if (target.GetComponent<EnvironmentBehavior>() != null || target.GetComponentInChildren<EnvironmentBehavior>(true) != null)
                return 1;

            return 0;
        }

        private int GetGroupForTarget(Transform target)
        {
            if (target != null && targetGroups.TryGetValue(target, out int group))
                return group;

            return 0;
        }
    }
}
