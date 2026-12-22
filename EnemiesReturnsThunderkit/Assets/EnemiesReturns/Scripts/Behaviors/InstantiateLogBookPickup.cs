using RoR2;
using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;

namespace EnemiesReturns.Behaviors
{
    public class InstantiateLogBookPickup : MonoBehaviour
    {
        [Tooltip("Token string that appears when its picked up")]
        public string displayNameToken;

        public UnlockableDef unlockable;

        public void OnDrawGizmos()
        {
            Gizmos.color = new Color32(152, 111, 190, 255);
            var mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            Gizmos.DrawWireMesh(mesh, transform.position, transform.rotation, new Vector3(1.16f, 0.43f, 1.39f));
        }

        public void OnEnable()
        {
            if (!NetworkServer.active)
            {
                return;
            }

            if (!unlockable)
            {
                return;
            }

            if (string.IsNullOrEmpty(displayNameToken) || string.IsNullOrWhiteSpace(displayNameToken))
            {
                return;
            }

            var prefab = Addressables.LoadAssetAsync<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common.LogPickup_prefab).WaitForCompletion();

            GameObject obj = UnityEngine.Object.Instantiate(prefab, transform.position, UnityEngine.Random.rotation);
            obj.GetComponentInChildren<UnlockPickup>().unlockableDef = unlockable;
            obj.GetComponent<TeamFilter>().teamIndex = TeamIndex.Player;
            NetworkServer.Spawn(obj);
        }
    }
}
