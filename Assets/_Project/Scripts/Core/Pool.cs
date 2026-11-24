using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShadowBlade.Core
{
    /// <summary>
    /// Kısa ömürlü nesneler (kunai, şok dalgası, duman, kıvılcım) için basit nesne havuzu.
    /// Instantiate/Destroy yerine pasif nesneleri yeniden kullanır; mobilde çöp toplayıcı
    /// kaynaklı takılmaları azaltır. Havuzdan çıkan nesne <see cref="Release"/> ile geri döner.
    /// Kök nesnede ParticleSystem varsa, sistem durunca nesne kendiliğinden havuza döner.
    /// </summary>
    public static class Pool
    {
        private static readonly Dictionary<GameObject, Stack<GameObject>> free = new Dictionary<GameObject, Stack<GameObject>>();
        private static readonly Dictionary<GameObject, GameObject> prefabOf = new Dictionary<GameObject, GameObject>();
        private static bool hooked;

        public static T Spawn<T>(T prefab, Vector3 position, Quaternion rotation, Transform parent = null) where T : Component
        {
            GameObject go = Spawn(prefab.gameObject, position, rotation, parent);
            return go.GetComponent<T>();
        }

        public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            Hook();
            GameObject go = null;
            if (free.TryGetValue(prefab, out var stack))
            {
                // Sahne değişince yok edilmiş nesneler atlanır.
                while (stack.Count > 0 && go == null)
                    go = stack.Pop();
            }

            if (go == null)
            {
                go = Object.Instantiate(prefab, position, rotation, parent);
                prefabOf[go] = prefab;
                PrepareParticles(go);
            }
            else
            {
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(position, rotation);
                go.SetActive(true);
            }

            var ps = go.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                ps.Clear(true);
                ps.Play(true);
            }
            return go;
        }

        /// <summary>Nesneyi havuza geri koyar; havuzdan çıkmamışsa yok eder.</summary>
        public static void Release(GameObject go)
        {
            if (go == null)
                return;
            if (!prefabOf.TryGetValue(go, out GameObject prefab) || prefab == null)
            {
                Object.Destroy(go);
                return;
            }
            if (!go.activeSelf)
                return; // zaten havuzda
            go.SetActive(false);
            if (!free.TryGetValue(prefab, out var stack))
                free[prefab] = stack = new Stack<GameObject>();
            stack.Push(go);
        }

        private static void PrepareParticles(GameObject go)
        {
            var ps = go.GetComponent<ParticleSystem>();
            if (ps == null)
                return;
            var main = ps.main;
            main.stopAction = ParticleSystemStopAction.Callback;
            if (go.GetComponent<ReturnToPoolOnStop>() == null)
                go.AddComponent<ReturnToPoolOnStop>();
        }

        private static void Hook()
        {
            if (hooked)
                return;
            hooked = true;
            SceneManager.sceneUnloaded += _ =>
            {
                free.Clear();
                prefabOf.Clear();
            };
        }
    }

    /// <summary>Parçacık sistemi bitince nesneyi havuza döndürür.</summary>
    public sealed class ReturnToPoolOnStop : MonoBehaviour
    {
        private void OnParticleSystemStopped() => Pool.Release(gameObject);
    }
}
