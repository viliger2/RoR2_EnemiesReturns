using EnemiesReturns.Enemies.Judgement;
using R2API;
using RoR2;
using RoR2.Skills;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Events;
using UnityEngine.Networking;
using static R2API.DirectorAPI;
using static RoR2.BullseyeSearch;
using static RoR2.Navigation.NodeGraph;
using static RoR2.OverlapAttack;

namespace EnemiesReturns
{
    public static class Utils
    {
        public struct PositionAndRotation
        {
            public Vector3 position;
            public Vector3 rotation;

            public PositionAndRotation(Vector3 position, Vector3 rotation)
            {
                this.position = position;
                this.rotation = rotation;
            }
        }

        // TODO: add DLC2 and DLC3 stages
        public static Dictionary<string, string> StageDccsPoolLookUp = new Dictionary<string, string>()
        {
            {"golemplains","RoR2/Base/golemplains/dpGolemplainsMonsters.asset"},
            {"blackbeach","RoR2/Base/blackbeach/dpBlackBeachMonsters.asset"},
            {"foggyswamp","RoR2/Base/foggyswamp/dpFoggySwampMonsters.asset"},
            {"goolake","RoR2/Base/goolake/dpGooLakeMonsters.asset"},
            {"frozenwall","RoR2/Base/frozenwall/dpFrozenWallMonsters.asset"},
            {"wispgraveyard","RoR2/Base/wispgraveyard/dpWispGraveyardMonsters.asset"},
            {"dampcavesimple","RoR2/Base/dampcave/dpDampCaveMonsters.asset"},
            {"shipgraveyard","RoR2/Base/shipgraveyard/dpShipgraveyardMonsters.asset"},
            {"goldshores","RoR2/Base/goldshores/dpGoldshoresMonsters.asset"},
            {"arena","RoR2/Base/arena/dpArenaMonsters.asset"},
            {"skymeadow","RoR2/Base/skymeadow/dpSkyMeadowMonsters.asset"},
            {"artifactworld","RoR2/Base/artifactworld/dpArtifactWorldMonsters.asset"},
            {"moon2","RoR2/Base/moon/dpMoonMonsters.asset"},
            {"rootjungle","RoR2/Base/rootjungle/dpRootJungleMonsters.asset"},
            {"ancientloft","RoR2/DLC1/ancientloft/dpAncientLoftMonsters.asset"},
            {"itancientloft","RoR2/DLC1/itancientloft/dpITAncientLoftMonsters.asset"},
            {"itdampcave","RoR2/DLC1/itdampcave/dpITDampCaveMonsters.asset"},
            {"itfrozenwall","RoR2/DLC1/itfrozenwall/dpITFrozenWallMonsters.asset"},
            {"itgolemplains","RoR2/DLC1/itgolemplains/dpITGolemplainsMonsters.asset"},
            {"itgoolake","RoR2/DLC1/itgoolake/dpITGooLakeMonsters.asset"},
            {"itmoon","RoR2/DLC1/itmoon/dpITMoonMonsters.asset"},
            {"itskymeadow","RoR2/DLC1/itskymeadow/dpITSkyMeadowMonsters.asset"},
            {"snowyforest","RoR2/DLC1/snowyforest/dpSnowyForestMonsters.asset"},
            {"sulfurpools","RoR2/DLC1/sulfurpools/dpSulfurPoolsMonsters.asset"},
            {"voidstage","RoR2/DLC1/voidstage/dpVoidStageMonsters.asset"},
            {"lakes","RoR2/DLC2/lakes/dpLakesMonsters.asset"},
            {"lakesnight","RoR2/DLC2/lakesnight/dpLakesnightMonsters.asset"},
            {"artifactworld01","RoR2/DLC2/artifactworld01/dpArtifactWorld01Monsters.asset"},
            {"artifactworld02","RoR2/DLC2/artifactworld02/dpArtifactWorld02Monsters.asset"},
            {"artifactworld03","RoR2/DLC2/artifactworld03/dpArtifactWorld03Monsters.asset"},
            {"village","RoR2/DLC2/village/dpVillageMonsters.asset"},
            {"villagenight","RoR2/DLC2/villagenight/dpVillageNightMonsters.asset"},
            {"lemuriantemple","RoR2/DLC2/lemuriantemple/dpLemurianTempleMonsters.asset"},
            {"habitat","RoR2/DLC2/habitat/dpHabitatMonsters.asset"},
            {"habitatfall","RoR2/DLC2/habitatfall/dpHabitatfallMonsters.asset"},
            {"helminthroost","RoR2/DLC2/helminthroost/dpHelminthRoostMonsters.asset"},
            {"meridian","RoR2/DLC2/meridian/dpMeridianMonsters.asset"},
        };

        public static void AddMonsterFamilyToStages(string stageList, FamilyDirectorCardCategorySelection monsterFamily)
        {
            var defaultStages = stageList.Split(",");
            foreach (var stageString in defaultStages)
            {
                string cleanStageString = string.Join("", stageString.Split(default(string[]), StringSplitOptions.RemoveEmptyEntries));
                if (StageDccsPoolLookUp.TryGetValue(cleanStageString, out var dpStageAddress))
                {
                    var dpStage = Addressables.LoadAssetAsync<DccsPool>(dpStageAddress).WaitForCompletion();
                    var poolCat = dpStage.poolCategories.FirstOrDefault(poolCat => poolCat.name == "Family");
                    if (!(poolCat == default || poolCat == null))
                    {
                        HG.ArrayUtils.ArrayAppend(ref poolCat.includedIfConditionsMet, new DccsPool.ConditionalPoolEntry()
                        {
                            dccs = monsterFamily,
                            weight = 1f,
                            requiredExpansions = Array.Empty<RoR2.ExpansionManagement.ExpansionDef>()
                        });
                    }
                }
            }
        }

        public static void AddMonsterToStages(string stageList, DirectorCardHolder directorCard)
        {
            var defaultStages = stageList.Split(",");
            foreach (var stageString in defaultStages)
            {
                string cleanStageString = string.Join("", stageString.Split(default(string[]), StringSplitOptions.RemoveEmptyEntries));
                var stage = DirectorAPI.ParseInternalStageName(cleanStageString);
                DirectorAPI.Helpers.AddNewMonsterToStage(directorCard, false, stage, stageString);
            }
        }

        public static SkinDef CreateSkinDef(string name, GameObject model, CharacterModel.RendererInfo[] renderInfo, SkinDef baseSkin = null, GameObject[] gameObjectActivations = null, SkinDefParams.MeshReplacement[] meshReplacements = null)
        {
            var skinDef = ScriptableObject.CreateInstance<SkinDef>();
            (skinDef as ScriptableObject).name = name;

            if (baseSkin)
            {
                skinDef.baseSkins = new SkinDef[] { baseSkin };
            }
            skinDef.rootObject = model;
            skinDef.nameToken = "ENEMIES_RETURNS_" + name.ToUpper();
            var skinDefParams = ScriptableObject.CreateInstance<SkinDefParams>();
            (skinDefParams as ScriptableObject).name = name + "SkinDefParams";

            skinDefParams.rendererInfos = renderInfo;
            if (gameObjectActivations != null)
            {
                skinDefParams.gameObjectActivations = Array.ConvertAll(gameObjectActivations, item => new SkinDefParams.GameObjectActivation
                {
                    gameObject = item,
                    shouldActivate = true
                });
            }
            if (meshReplacements != null)
            {
                skinDefParams.meshReplacements = meshReplacements;
            }
            skinDef.skinDefParams = skinDefParams;

            return skinDef;
        }

        public static HiddenSkinDef CreateHiddenSkinDef(string name, GameObject model, CharacterModel.RendererInfo[] renderInfo = null, bool hideInLobby = false, SkinDef baseSkin = null, GameObject[] gameObjectActivations = null)
        {
            var skinDef = ScriptableObject.CreateInstance<HiddenSkinDef>();
            (skinDef as ScriptableObject).name = name;

            if (baseSkin)
            {
                skinDef.baseSkins = new SkinDef[] { baseSkin };
            }
            skinDef.rootObject = model;
            skinDef.hideInLobby = hideInLobby;
            var skinDefParams = ScriptableObject.CreateInstance<SkinDefParams>();
            (skinDefParams as ScriptableObject).name = name + "SkinDefParams";

            if (renderInfo != null)
            {
                skinDefParams.rendererInfos = renderInfo;
            }
            if (gameObjectActivations != null)
            {
                skinDefParams.gameObjectActivations = Array.ConvertAll(gameObjectActivations, item => new SkinDefParams.GameObjectActivation
                {
                    gameObject = item,
                    shouldActivate = true
                });
            }
            skinDef.skinDefParams = skinDefParams;

            return skinDef;
        }

        public static SkillFamily CreateSkillFamily(string name, params SkillDef[] skills)
        {
            var skillFamily = ScriptableObject.CreateInstance<SkillFamily>();
            (skillFamily as ScriptableObject).name = name;
            skillFamily.variants = Array.ConvertAll(skills, item => new SkillFamily.Variant
            {
                skillDef = item,
                unlockableDef = null,
                viewableNode = new ViewablesCatalog.Node(item.skillNameToken, false, null)
            });
            skillFamily.defaultVariantIndex = 0;

            return skillFamily;
        }

        public static UnlockableDef CreateUnlockableDef(string name, string nameToken)
        {
            UnlockableDef unlockableDef = ScriptableObject.CreateInstance<UnlockableDef>();
            (unlockableDef as ScriptableObject).name = name;
            unlockableDef.cachedName = name;
            unlockableDef.nameToken = nameToken;

            return unlockableDef;
        }

        public static NetworkSoundEventDef CreateNetworkSoundDef(string eventName)
        {
            NetworkSoundEventDef networkSoundEventDef = ScriptableObject.CreateInstance<NetworkSoundEventDef>();
            (networkSoundEventDef as ScriptableObject).name = eventName;
            networkSoundEventDef.eventName = eventName;

            return networkSoundEventDef;
        }

        public static void AddMonsterToCardCategory(DirectorCard card, string categoryName, DirectorCardCategorySelection stageCard)
        {
            int num = Utils.FindCategoryIndexByName(stageCard, categoryName);
            if (num >= 0)
            {
                stageCard.AddCard(num, card);
            }
        }

        public static T GetOrAddComponent<T>(this GameObject gameObject) where T : Component
        {
            if (!gameObject.TryGetComponent(out T component))
            {
                component = gameObject.AddComponent<T>();
            }
            return component;
        }

        public static int FindCategoryIndexByName(DirectorCardCategorySelection dcs, string categoryName)
        {
            if (dcs == null)
            {
                return -1;
            }
            for (int i = 0; i < dcs.categories.Length; i++)
            {
                if (string.CompareOrdinal(dcs.categories[i].name, categoryName) == 0)
                {
                    return i;
                }
            }
            return -1;
        }

        public static GameObject GetRandomAlivePlayer()
        {
            List<CharacterBody> playerBodies = GetActiveAndAlivePlayerBodies();

            return playerBodies[UnityEngine.Random.Range(0, playerBodies.Count)].gameObject;
        }

        public static List<CharacterBody> GetActiveAndAlivePlayerBodies()
        {
            List<CharacterBody> playerBodies = new List<CharacterBody>();
            foreach (var playerCharacterMaster in PlayerCharacterMasterController.instances)
            {
                if (!playerCharacterMaster.isConnected || !playerCharacterMaster.master)
                {
                    continue;
                }

                var body = playerCharacterMaster.master.GetBody();
                if (!body || !body.healthComponent || !body.healthComponent.alive)
                {
                    continue;
                }

                playerBodies.Add(body);
            }

            return playerBodies;
        }

        public static void FilterByPlayers(this SphereSearch.SearchData searchData)
        {
            searchData.LoadHurtBoxes();
            for (int num = searchData.candidatesCount - 1; num >= 0; num--)
            {
                if (!searchData.GetCandidate(num).hurtBox)
                {
                    searchData.RemoveCandidate(num);
                }
                else
                {
                    var healthComponent = searchData.GetCandidate(num).hurtBox.healthComponent;
                    if (healthComponent && healthComponent.body)
                    {
                        if (!healthComponent.body.isPlayerControlled)
                        {
                            searchData.RemoveCandidate(num);
                        }
                    }
                    else
                    {
                        searchData.RemoveCandidate(num);
                    }
                }
            }
        }

        public static SphereSearch FilterByPlayers(this SphereSearch sphereSearch)
        {
            sphereSearch.searchData.FilterByPlayers();
            return sphereSearch;
        }

        public static void FilterByPlayers(this BullseyeSearch search)
        {
            search.candidatesEnumerable.RemoveAll((CandidateInfo v) => !v.hurtBox.healthComponent.body.isPlayerControlled);
        }

        public static (EquipmentState, EquipmentLocation) GetEquipmentStateAndLocation(this Inventory inventory, EquipmentIndex equipmentIndex)
        {
            for (uint i = 0; i < inventory.GetEquipmentSlotCount(); i++)
            {
                for (uint k = 0; k < inventory.GetEquipmentSetCount(); k++)
                {
                    var location = new EquipmentLocation
                    {
                        slot = i,
                        set = k
                    };
                    var equipmentState = inventory.GetEquipment(location);
                    if (!equipmentState.Equals(EquipmentState.empty))
                    {
                        if (equipmentState.equipmentIndex == equipmentIndex)
                        {
                            return (equipmentState, location);
                        }
                    }
                }
            }

            return (EquipmentState.empty, EquipmentLocation.invalid);
        }

        public static bool HasEquipment(this Inventory inventory, EquipmentIndex equipmentIndex)
        {
            return !inventory.GetEquipmentStateAndLocation(equipmentIndex).Item1.Equals(EquipmentState.empty);
        }

        public static void AddPersistentListener<T0, T1>(this UnityEvent<T0, T1> unityEvent, UnityAction<T0, T1> action)
        {
            unityEvent.m_PersistentCalls.AddListener(new PersistentCall
            {
                m_Target = action.Target as UnityEngine.Object,
                m_TargetAssemblyTypeName = UnityEventTools.TidyAssemblyTypeName(action.Method.DeclaringType.AssemblyQualifiedName),
                m_MethodName = action.Method.Name,
                m_CallState = UnityEventCallState.RuntimeOnly,
                m_Mode = PersistentListenerMode.EventDefined,
            });
        }

        public static void AddPersistentListener<T>(this UnityEvent<T> unityEvent, UnityAction<T> action)
        {
            unityEvent.m_PersistentCalls.AddListener(new PersistentCall
            {
                m_Target = action.Target as UnityEngine.Object,
                m_TargetAssemblyTypeName = UnityEventTools.TidyAssemblyTypeName(action.Method.DeclaringType.AssemblyQualifiedName),
                m_MethodName = action.Method.Name,
                m_CallState = UnityEventCallState.RuntimeOnly,
                m_Mode = PersistentListenerMode.EventDefined,
            });
        }

        public static void AddPersistentListener(this UnityEvent unityEvent, UnityAction action)
        {
            unityEvent.m_PersistentCalls.AddListener(new PersistentCall
            {
                m_Target = action.Target as UnityEngine.Object,
                m_TargetAssemblyTypeName = UnityEventTools.TidyAssemblyTypeName(action.Method.DeclaringType.AssemblyQualifiedName),
                m_MethodName = action.Method.Name,
                m_CallState = UnityEventCallState.RuntimeOnly,
                m_Mode = PersistentListenerMode.EventDefined,
            });
        }

        public static bool HasEquipment(this Inventory inventory, EquipmentDef equipmentDef)
        {
            return HasEquipment(inventory, equipmentDef.equipmentIndex);
        }

        public static void SubmitVoteZeroForAllLocalUsers(this VoteController voteController)
        {
            voteController.SubmitVoteForAllLocalUsers(0);
        }

        public static void Shuffle<T>(this Xoroshiro128Plus rng, T[] array)
        {
            int n = array.Length;
            while (n > 1)
            {
                int k = rng.RangeInt(0, n--);
                T temp = array[n];
                array[n] = array[k];
                array[k] = temp;
            }

        }

        public static void Shuffle<T>(this Xoroshiro128Plus rng, List<T> list)
        {
            int n = list.Count;
            while (n > 1)
            {
                int k = rng.RangeInt(0, n--);
                T temp = list[n];
                list[n] = list[k];
                list[k] = temp;
            }

        }

        public static Vector3 CalculateLaunchVelocityForRigidBody(Vector3 start, Vector3 target, float timeToTarget)
        {
            Vector3 distance = target - start;

            Vector3 distanceXZ = new Vector3(distance.x, 0, distance.z);
            float yOffset = distance.y;

            // Calculate initial velocities in XZ and Y
            float xzVelocity = distanceXZ.magnitude / timeToTarget;
            float yVelocity = Trajectory.CalculateInitialYSpeed(timeToTarget, yOffset);

            // Final velocity vector
            Vector3 result = distanceXZ.normalized * xzVelocity;
            result.y = yVelocity;

            return result;
        }

        public static CostTypeIndex GetCostTypeIndex(CostTypeDef costType)
        {
            for(int i = 0; i < CostTypeCatalog.costTypeCount; i++)
            {
                var costType2 = CostTypeCatalog.GetCostTypeDef((CostTypeIndex)i);
                if(costType2 == costType)
                {
                    return (CostTypeIndex)i;
                }
            }

            return CostTypeIndex.None;
        }

        public static void Rename(this EffectDef effectDef, string newName)
        {
            effectDef.prefabName = newName;
            effectDef.prefab.name = newName;
        }
        public static Mesh GenerateLinkDebugMeshOnlyActiveGates(this RoR2.Navigation.NodeGraph nodeGraph, HullMask hullMask)
        {
            using WireMeshBuilder wireMeshBuilder = new WireMeshBuilder();
            Link[] array = nodeGraph.links;
            for (int i = 0; i < array.Length; i++)
            {
                Link link = array[i];
                if (((uint)link.hullMask & (uint)hullMask) == 0)
                {
                    continue;
                }

                if (!nodeGraph.openGates[link.gateIndex])
                {
                    continue;
                }

                Vector3 position = nodeGraph.nodes[link.nodeIndexA.nodeIndex].position;
                Vector3 position2 = nodeGraph.nodes[link.nodeIndexB.nodeIndex].position;
                Vector3 vector = (position + position2) * 0.5f;
                bool num = ((uint)link.jumpHullMask & (uint)hullMask) != 0;
                Color color = (num ? Color.cyan : Color.green);
                if (num)
                {
                    Vector3 apexPos = vector;
                    apexPos.y = position.y + link.minJumpHeight;
                    int num2 = 8;
                    Vector3 p = position;
                    for (int j = 1; j <= num2; j++)
                    {
                        if (j > num2 / 2)
                        {
                            color.a = 0.1f;
                        }
                        Vector3 quadraticCoordinates = nodeGraph.GetQuadraticCoordinates((float)j / (float)num2, position, apexPos, position2);
                        wireMeshBuilder.AddLine(p, color, quadraticCoordinates, color);
                        p = quadraticCoordinates;
                    }
                }
                else
                {
                    Color c = color;
                    c.a = 0.1f;
                    wireMeshBuilder.AddLine(position, color, (position + position2) * 0.5f, c);
                }
            }
            return wireMeshBuilder.GenerateMesh();
        }

        public static bool OverlapAttackAuthorityFilter(OverlapAttackFilterStruct filterStruct)
        {
            if (filterStruct.healthComponent && Util.HasEffectiveAuthority(filterStruct.healthComponent.gameObject))
            {
                return true;
            }

            return false;
        }

        public static bool ArraignKarmaCheck(int requiredKarma)
        {
            return Configuration.Judgement.Judgement.EnableKarma.Value && KarmaManager.instance.GetEffectiveKarma() >= requiredKarma;
        }

        public static void KillAllMonsters(bool killMonsters = true, bool killVoid = false)
        {
            if (!NetworkServer.active)
            {
                return;
            }
            if (killMonsters)
            {
                KillTeam(TeamIndex.Monster);
            }
            if (killVoid)
            {
                KillTeam(TeamIndex.Void);
            }

            void KillTeam(TeamIndex teamIndex)
            {
                foreach (TeamComponent item in new List<TeamComponent>(TeamComponent.GetTeamMembers(teamIndex)))
                {
                    if ((bool)item)
                    {
                        HealthComponent component = item.GetComponent<HealthComponent>();
                        if ((bool)component)
                        {
                            component.Suicide();
                        }
                    }
                }
            }
        }

        public static Vector3 PitchUp(Vector3 forward, float degrees)
        {
            Vector3 axis = Vector3.Cross(forward, Vector3.up); // horizontal axis perpendicular to forward
            return Quaternion.AngleAxis(degrees, axis) * forward;
        }
    }
}
