using EnemiesReturns.EditorHelpers;
using EnemiesReturns.Enemies.ContactLight;
using EnemiesReturns.Enemies.ContactLight.TempleGuard;
using R2API;
using RoR2;
using RoR2.ContentManagement;
using RoR2.Projectile;
using RoR2.Skills;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;
using UnityEngine.TextCore.Text;

namespace EnemiesReturns
{
    public partial class ContentProvider : IContentPackProvider
    {
        public const string AssetBundleContactLightStagesAssetsName = "enemiesreturns_contactlight_stages_assets";

        public const string AssetBundleContactLightStagesName = "enemiesreturns_contactlight_stages_scenes";

        public static CharacterSpawnCard cscTempleGuardian;

        public IEnumerator CreateContactLightAsync(LoadStaticContentAsyncArgs args, Dictionary<string, Sprite> iconLookup, Dictionary<string, Texture2D> rampLookups, Dictionary<string, AnimationCurveDef> acdLookup, string assetBundleFolderPath)
        {
            AssetBundle assetBundleStagesAssets = null;
            yield return LoadAssetBundle(System.IO.Path.Combine(assetBundleFolderPath, AssetBundleContactLightStagesAssetsName), args.progressReceiver, (resultAssetBundle) => assetBundleStagesAssets = resultAssetBundle);

            AssetBundle assetBundleStages = null;
            yield return LoadAssetBundle(System.IO.Path.Combine(assetBundleFolderPath, AssetBundleContactLightStagesName), args.progressReceiver, (resultAssetBundle) => assetBundleStages = resultAssetBundle);

            if (Configuration.General.EnableContactLight.Value)
            {
                CreateContactLightMusic();

                yield return LoadAllAssetsAsync(assetBundleStagesAssets, args.progressReceiver, (Action<Material[]>)((assets) =>
                {
                    SwapMaterials(assets);

                    ModdedEntityStates.ContactLight.CargoHoldDoors.Opening.matTerminalGreen = assets.First(material => material.name == "matTerminalGreen");
                    ModdedEntityStates.ContactLight.CargoHoldDoors.Charging.matTerminalYellow = assets.First(material => material.name == "matTerminalYellow");
                    ModdedEntityStates.ContactLight.CargoHoldDoors.ClosedWithKeycard.matTerminalYellow = assets.First(material => material.name == "matTerminalYellow");

                    ModdedEntityStates.ContactLight.BonusRoomDoors.Opening.openedMaterial = assets.First(material => material.name == "matKeypadOpened");

                    ModdedEntityStates.ContactLight.TempleGuard.UtilityOverclock.Overclock.overclockMaterial = assets.First(material => material.name == "matTempleGuardOverclockOverlay");

                    ModdedEntityStates.ContactLight.Mission.Phase1.matPanelBossScreenWarning = assets.First(material => material.name == "matPanelBossScreenWarning");
                    ModdedEntityStates.ContactLight.Console.WaitForGameEnd.matPanelBossMain = assets.First(material => material.name == "matPanelBossScreen");
                }));

                yield return LoadAllAssetsAsync(assetBundleStagesAssets, args.progressReceiver, (Action<SceneDef[]>)((assets) =>
                {
                    Content.Stages.ContactLight = assets.First(sd => sd.cachedName == "enemiesreturns_contactlight");
                    Content.Stages.ContactLight.mainTrack = Content.MusicTracks.Coalescence;
                    scenesList.AddRange(assets);
                }));

                yield return LoadAllAssetsAsync(assetBundleStagesAssets, args.progressReceiver, (Action<GameObject[]>)((assets) =>
                {
                    bodyList.AddRange(assets.Where(asset => asset.TryGetComponent<CharacterBody>(out _)).ToArray());
                    masterList.AddRange(assets.Where(asset => asset.TryGetComponent<CharacterMaster>(out _)).ToArray());
                    projectilesList.AddRange(assets.Where(asset => asset.TryGetComponent<ProjectileController>(out _)).ToArray());
                    effectsList.AddRange(Array.ConvertAll(assets.Where(asset => asset.TryGetComponent<EffectComponent>(out _)).ToArray(), item => new EffectDef(item)));

                    nopList.AddRange(assets.Where(asset =>
                         asset.TryGetComponent<NetworkIdentity>(out _)
                             && !(asset.TryGetComponent<CharacterBody>(out _)
                                 || asset.TryGetComponent<CharacterMaster>(out _)
                                 || asset.TryGetComponent<ProjectileController>(out _))).ToArray());

                    SetupContactLight.SetConfigValues(assets);

                    var wardrobe = assets.First(prefab => prefab.name == "WardrobeInteractable");
                    var pickerController = wardrobe.GetComponent<Behaviors.SkinDefPicker.SkinDefPickerController>();
                    pickerController.panelPrefab = SetupContactLight.CreateSkinDefPickerPanel();
                    PrefabAPI.RegisterNetworkPrefab(wardrobe);

                    Content.Interactables.BoomBox = assets.First(asset => asset.name == "BoomBox");
                    Content.Interactables.SwordShardBazaar = assets.First(asset => asset.name == "SwordShardInteractableLunar");
                    Content.Interactables.Wardrobe = wardrobe;

                    Equipment.EliteSlayer.EliteSlayer.eliteSlayerProjectilePrefab = assets.First(prefab => prefab.name == "EliteSlayerProjectile");

                    Items.AdrenalineCore.AdrenalineCoreMasterComponent.levelUpEffect = SetupContactLight.CreateAdrenalineLevelUpEffect(assets.First(prefab => prefab.name == "AdrenalineLevelUpEffect"));
                    Items.AdrenalineCore.AdrenalineCoreMasterComponent.levelDownEffect = assets.First(prefab => prefab.name == "AdrenalineLevelDownEffect");
                    Items.AdrenalineCore.AdrenalineCoreMasterComponent.protectionDestroyedEffect = assets.First(prefab => prefab.name == "AdrenalineProtectionDestroyedEffect");

                    var contactLightDiorama = assets.First(asset => asset.name == "ContactLightDioramaDisplay");
                    contactLightDiorama.GetComponent<MusicTrackOverride>().track = Content.MusicTracks.CoalescenceReturns;

                    Behaviors.ContactLight.SurgicalBed.HealInteractor.healNovaPrefab = SetupContactLight.CreateCleanseNovaEffect();
                    nopList.Add(Behaviors.ContactLight.SurgicalBed.HealInteractor.healNovaPrefab);

                    var templeGuardSetup = new TempleGuardBody();
                    Content.BodyPrefabs.TempleGuardBody = templeGuardSetup.SetupBody(assets.First(asset => asset.name == "TempleGuardBody"));
                    Content.BodyPrefabs.SanctuaryGuardBody = templeGuardSetup.SetupBody(assets.First(asset => asset.name == "SancuaryGuardBody"));

                    Content.MasterPrefabs.TempleGuardMaster = assets.First(asset => asset.name == "TempleGuardMaster");
                    Content.MasterPrefabs.TempleGuardMaster = assets.First(asset => asset.name == "SancuaryGuardMaster");

                    ModdedEntityStates.ContactLight.TempleGuard.Primary.FirePrimary.projectilePrefab = assets.First(asset => asset.name == "TempleGuardianPrimaryProjectile");
                    ModdedEntityStates.ContactLight.TempleGuard.Primary.FirePrimary.primaryEffect = assets.First(asset => asset.name == "TempleGuardianPrimaryFiring");
                    ModdedEntityStates.ContactLight.TempleGuard.Primary.ChargePrimary.effectPrefab = assets.First(asset => asset.name == "TempleGuardianPrimaryCharge");
                    ModdedEntityStates.ContactLight.TempleGuard.UtilityOverclock.Overclock.preShieldEffect = assets.First(asset => asset.name == "TempleGuardOverclockCharge");

                    ModdedEntityStates.ContactLight.CargoHoldDoors.Charging.positionIndicatorPrefab = SetupContactLight.SetupCargoDoorIndicator(assets.First(asset => asset.name == "CargoDoorChargePositionIndicator"));

                    ModdedEntityStates.ContactLight.SwordHilt.SpawnPortal.portalContactLight = assets.First(asset => asset.name == "PortalContactLight");
                    Content.Interactables.SwordHilt = assets.First(asset => asset.name == "SwordHiltPortal");

                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseRings.BaseFireRings.cloneEffectPrefab = assets.First(prefab => prefab.name == "ProvidenceP2SpecialShadowClone");
                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseRings.BaseFireRings.slamEffect = assets.First(prefab => prefab.name == "ProviRingsSlamEffect");
                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseRings.BaseFireRings.teleportEffect = assets.First(prefab => prefab.name == "ProviTeleportEffect");
                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseRings.BaseFireRings.hitEffectPrefab = Addressables.LoadAssetAsync<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.OmniImpactVFX_prefab).WaitForCompletion();
                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseRings.BaseFireRings.effectList = new GameObject[] {
                        assets.First(prefab => prefab.name == "RingsExplosionEffect1") ,
                        assets.First(prefab => prefab.name == "RingsExplosionEffect2") ,
                        assets.First(prefab => prefab.name == "RingsExplosionEffect3") ,
                        assets.First(prefab => prefab.name == "RingsExplosionEffect4") ,
                        assets.First(prefab => prefab.name == "RingsExplosionEffect5") };


                    ModdedEntityStates.ContactLight.Providence.P1.Orbs.FireSingleOrb.projectilePrefab = assets.First(prefab => prefab.name == "OrbProjectile");

                    ModdedEntityStates.ContactLight.Providence.P1.Utility.Disappear.staticPredictedPositionEffect = assets.First(prefab => prefab.name == "ProviLandingEffect");

                    ModdedEntityStates.ContactLight.Providence.P2.Primary.ProjectileSwingsWithClones.cloneEffect = assets.First(prefab => prefab.name == "ProvidenceP2PrimaryShadowClone");

                    ModdedEntityStates.ContactLight.Providence.P2.Secondary.DashAttack.projectileClone = assets.First(prefab => prefab.name == "ProvidenceSecondaryCloneProjectile");

                    ModdedEntityStates.ContactLight.Providence.P2.Utility.FireClones.projectilePrefab = assets.First(prefab => prefab.name == "ProvidenceCloneUtilityPreProjectile");
                    ModdedEntityStates.ContactLight.Providence.P2.Utility.FireClones.predictedPositionEffect = assets.First(prefab => prefab.name == "ProviLandingEffect");

                    var orbProjectilePrefab = assets.First(prefab => prefab.name == "ProviTwoSwingsProjectile");
                    var chargeEffectPrefab = assets.First(prefab => prefab.name == "ProviProjectileChargeUp");
                    ModdedEntityStates.ContactLight.Providence.P1.Primary.TwoSwingsIntoProjectile.FireProjectiles.staticProjecilePrefab = orbProjectilePrefab;
                    ModdedEntityStates.ContactLight.Providence.P1.Primary.TwoSwingsIntoProjectile.FireProjectiles.staticEffectPrefab = chargeEffectPrefab;

                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseNewPrimary.BasePrepareAndFireProjectiles.effectPrefab = chargeEffectPrefab;
                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseNewPrimary.BasePrepareAndFireProjectiles.projectilePrefab = orbProjectilePrefab;

                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseNewPrimary.BaseProviSwing.swingEffectStaticPrefab = assets.First(prefab => prefab.name == "ProviSwingEffect");
                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseNewPrimary.BaseProviSwing.hitEffectPrefabStatic = Addressables.LoadAssetAsync<GameObject>("RoR2/Base/Merc/OmniImpactVFXSlashMerc.prefab").WaitForCompletion();

                    ModdedEntityStates.ContactLight.Providence.P2.Primary.TwoSwingsIntoProjectile.FireProjectiles.staticProjecilePrefab = orbProjectilePrefab;
                    ModdedEntityStates.ContactLight.Providence.P2.Primary.TwoSwingsIntoProjectile.FireProjectiles.staticEffectPrefab = chargeEffectPrefab;

                    ModdedEntityStates.ContactLight.Providence.P2.Primary.TwoSwingsIntoProjectile.LeftRightSwing.cloneProjectile = assets.First(prefab => prefab.name == "ProviShadowPrimary");
                    ModdedEntityStates.ContactLight.Providence.P2.Primary.TwoSwingsIntoProjectile.LeftRightSwing.effectPrefab = assets.First(prefab => prefab.name == "ProviSkullNormalIndicator");

                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseSkulls.BaseSkullsAttack.effectPrefab = assets.First(prefab => prefab.name == "ProviSkullNormalIndicator");
                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseSkulls.BaseSkullsAttack.effectPrefabRed = assets.First(prefab => prefab.name == "ProviSkullRedIndicator");
                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseSkulls.BaseSkullsAttack.projectileNormalPrefab = assets.First(prefab => prefab.name == "ProviShadowPrimary");
                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseSkulls.BaseSkullsAttack.projectileRedPrefab = assets.First(prefab => prefab.name == "ProviShadowRedPrimary");

                    ModdedEntityStates.ContactLight.Providence.P3.Special.RotatingLaserBegin.laserProjectile = assets.First(prefab => prefab.name == "LaserProjectilePrep");

                    ModdedEntityStates.ContactLight.Providence.P3.Utility.FireClones.projectilePrefab = assets.First(prefab => prefab.name == "ProvidenceCloneUtilityPreProjectile");
                    ModdedEntityStates.ContactLight.Providence.P3.Utility.FireClones.predictedPositionEffect = assets.First(prefab => prefab.name == "ProviLandingEffect");

                    ModdedEntityStates.ContactLight.Providence.P3.SwignWithFanClones.ProjectileSwingsWithClones.projectilePrefab = assets.First(prefab => prefab.name == "ProviShadowPrimary");
                    ModdedEntityStates.ContactLight.Providence.P3.SwignWithFanClones.ProjectileSwingsWithClones.effectPrefab = assets.First(prefab => prefab.name == "ProviSkullNormalIndicator");

                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseTwoSwingsIntoProjectile.BaseLeftRightSwing.swingEffectPrefab = assets.First(prefab => prefab.name == "ProviSwingEffect");
                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseTwoSwingsIntoProjectile.BaseLeftRightSwing.hitEffectPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/Base/Merc/OmniImpactVFXSlashMerc.prefab").WaitForCompletion();

                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseSkulls.BasePrepareAttack.portalEffectPrefab = assets.First(prefab => prefab.name == "ProviClonesPortalEffect");

                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseOverheadSmash.BaseAttack.waveProjectile = assets.First(prefab => prefab.name == "ProviLandingBouncingProjectile");
                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseOverheadSmash.BaseAttack.landingEffect = assets.First(prefab => prefab.name == "ProviRingsSlamEffect");

                    var teleportEffect = Addressables.LoadAssetAsync<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.TeleportOutBoom_prefab).WaitForCompletion();
                    ModdedEntityStates.ContactLight.Providence.P1.DeathState.teleportEffect = teleportEffect;
                    ModdedEntityStates.ContactLight.Providence.P2.DeathState.teleportEffect = teleportEffect;
                    ModdedEntityStates.ContactLight.Providence.P3.Spawn.teleportEffect = teleportEffect;
                    ModdedEntityStates.ContactLight.Providence.P3.Special.TeleportToCenter.teleportEffect = teleportEffect;

                    var brotherDeathEffect = Addressables.LoadAssetAsync<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Brother.BrotherDeathEffect_prefab).WaitForCompletion();
                    ModdedEntityStates.ContactLight.Providence.P1.DeathState.brotherDeathEffect = brotherDeathEffect;
                    ModdedEntityStates.ContactLight.Providence.P2.DeathState.brotherDeathEffect = brotherDeathEffect;
                    ModdedEntityStates.ContactLight.Providence.P3.DeathState.brotherDeathEffect = brotherDeathEffect;

                    ModdedEntityStates.ContactLight.Providence.P3.DeathState.swordProp = assets.First(prefab => prefab.name == "ProviSwordProp");

                    ModdedEntityStates.ContactLight.Mission.Phase1.speechControllerPrefab = assets.First(prefab => prefab.name == "ProvidenceSpeechControllerP1");
                    ModdedEntityStates.ContactLight.Mission.Phase3.speechControllerPrefab = assets.First(prefab => prefab.name == "ProvidenceSpeechControllerP2");
                    ModdedEntityStates.ContactLight.Mission.Phase4.speechControllerPrefab = assets.First(prefab => prefab.name == "ProvidenceSpeechControllerP3");

                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseNewPrimary.BasePrepareAndFireSpawnClones.effectPrefab = assets.First(prefab => prefab.name == "ProviSkullNormalIndicator");
                    ModdedEntityStates.ContactLight.Providence.BaseStates.BaseNewPrimary.BasePrepareAndFireSpawnClones.projectilePrefab = assets.First(prefab => prefab.name == "ProviShadowPrimary");

                    ModdedEntityStates.ContactLight.Providence.P3.NewPrimary.FireClones.effectPrefab = assets.First(prefab => prefab.name == "ProviSkullNormalIndicator");
                    ModdedEntityStates.ContactLight.Providence.P3.NewPrimary.FireClones.projectilePrefab = assets.First(prefab => prefab.name == "ProviShadowPrimary");
                }));

                yield return LoadAllAssetsAsync(assetBundleStagesAssets, args.progressReceiver, (Action<ItemDef[]>)((assets) =>
                {
                    Content.Items.AccessCard = assets.First(item => item.name == "AccessCard");
                    Content.Items.SwordShard = assets.First(item => item.name == "SwordShard");

                    itemList.Add(Content.Items.AccessCard);
                    itemList.Add(Content.Items.SwordShard);

                    if (Configuration.General.EnableAdrenalineCore.Value)
                    {
                        Content.Items.AdrenalineCore = assets.First(item => item.name == "AdrenalineCore");
                        if (Configuration.ContactLight.ContactLight.ForceUnlock.Value)
                        {
                            Content.Items.AdrenalineCore.unlockableDef = null;
                        }
                        itemList.Add(Content.Items.AdrenalineCore);
                    }
                }));

                yield return LoadAllAssetsAsync(assetBundleStagesAssets, args.progressReceiver, (Action<BuffDef[]>)((assets) =>
                {
                    bdList.AddRange(assets);
                    Content.Buffs.ProvidenceImmuneToDamage = assets.First(buff => buff.name == "ProvidenceImmuneToDamage");
                    Content.Buffs.ProvidenceImmuneToDamage.iconSprite = Addressables.LoadAssetAsync<Sprite>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common.texBuffGenericShield_tif).WaitForCompletion();
                    Content.Buffs.AdrenalineCoreProtection = assets.First(buff => buff.name == "bdAdrenalineCoreProtection");
                    Content.Buffs.TempleGuardOverclock = assets.First(buff => buff.name == "bdTempleGuardOverclock");
                    Content.Buffs.AdrenalineCoreLevels = assets.First(buff => buff.name == "bdAdrenalineCoreLevels");
                }));

                yield return LoadAllAssetsAsync(assetBundleStagesAssets, args.progressReceiver, (Action<UnlockableDef[]>)((assets) =>
                {
                    Content.Unlockables.Wardrobe = assets.First(unlockable => unlockable.cachedName == "Interactables.ER_Wardrobe.0");

                    unlockablesList.AddRange(assets);
                }));

                yield return LoadAllAssetsAsync(assetBundleStagesAssets, args.progressReceiver, (Action<GameEndingDef[]>)((assets) =>
                {
                    Content.GameEndings.EscapeIntoPast = assets.First(item => item.cachedName == "EscapedIntoThePast");

                    endingsList.AddRange(assets);
                }));

                yield return LoadAllAssetsAsync(assetBundleStagesAssets, args.progressReceiver, (Action<EquipmentDef[]>)((assets) =>
                {
                    Content.Equipment.EliteSlayer = assets.First(equipment => equipment.name == "EliteSlayer");
                    Equipment.EliteSlayer.EliteSlayer.EliteSlayerIndicator = Enemies.ContactLight.SetupContactLight.CreateEliteSlayerIndicator();

                    if (Configuration.ContactLight.ContactLight.ForceUnlock.Value)
                    {
                        Content.Equipment.EliteSlayer.unlockableDef = null;
                    }

                    equipmentList.AddRange(assets);
                }));

                yield return LoadAllAssetsAsync(assetBundleStagesAssets, args.progressReceiver, (Action<SpawnCard[]>)((assets) =>
                {
                    Content.InteractableSpawnCards.iscSwordShard = (InteractableSpawnCard)assets.First(sc => sc.name == "iscSwordShard");
                    Content.InteractableSpawnCards.iscSwordShardFree = (InteractableSpawnCard)assets.First(sc => sc.name == "iscSwordShardFree");
                }));

                yield return LoadAllAssetsAsync(assetBundleStagesAssets, args.progressReceiver, (Action<Sprite[]>)((assets) =>
                {
                }));

                yield return LoadAllAssetsAsync(assetBundleStagesAssets, args.progressReceiver, (Action<SkillFamily[]>)((assets) =>
                {
                    sfList.AddRange(assets);
                }));

                yield return LoadAllAssetsAsync(assetBundleStagesAssets, args.progressReceiver, (Action<CharacterSpawnCard[]>)((assets) =>
                {
                    Enemies.ContactLight.TempleGuard.TempleGuardBody.SetupDirectiorCard(assets);
                }));

                yield return LoadAllAssetsAsync(assetBundleStagesAssets, args.progressReceiver, (Action<SkillDef[]>)((assets) =>
                {
                    SetupContactLight.SetupSkills(assets);
                    TempleGuardBody.SetupSkills(assets);

                    ModdedEntityStates.ContactLight.Providence.P1.Special.OutroFireRings.replacementSkillDef = assets.First(skillDef => (skillDef as ScriptableObject).name == "ProvidenceSkullsP1");
                    ModdedEntityStates.ContactLight.Providence.P2.Special.OutroFireRings.replacementSkillDef = assets.First(skillDef => (skillDef as ScriptableObject).name == "ProvidenceSkullsP2");

                    sdList.AddRange(assets);
                }));

                yield return LoadAllAssetsAsync(assetBundleStagesAssets, args.progressReceiver, (Action<TMP_SpriteAsset[]>)((assets) =>
                {
                    foreach (var asset in assets)
                    {
                        TMP_Settings.defaultSpriteAsset.fallbackSpriteAssets.Add(asset);
                    }
                }));

                yield return LoadAllAssetsAsync(assetBundleStagesAssets, args.progressReceiver, (Action<InspectDef[]>)((assets) =>
                {
                    var chestIcon = Addressables.LoadAssetAsync<Sprite>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base.ChestIcon_1_png).WaitForCompletion();
                    var info = assets.First(asset => asset.name == "idGoldenBarrel");
                    info.Info.Visual = chestIcon;

                    info = assets.First(asset => asset.name == "idMedicalCabinet");
                    info.Info.Visual = chestIcon;

                    info = assets.First(asset => asset.name == "isdArmoryLocker");
                    info.Info.Visual = chestIcon;
                }));

                yield return LoadAllAssetsAsync(assetBundleStagesAssets, args.progressReceiver, (Action<AnimationCurveDef[]>)((assets) =>
                {
                    ModdedEntityStates.ContactLight.Providence.P1.NewPrimary.Swing1.acdPrefab = assets.First(acd => acd.name == "acdProviPrimaryForwardVelocitySwing1");
                    ModdedEntityStates.ContactLight.Providence.P1.NewPrimary.Swing2.acdPrefab = assets.First(acd => acd.name == "acdProviPrimaryForwardVelocitySwing2");

                    ModdedEntityStates.ContactLight.Providence.P2.NewPrimary.Swing1.acdPrefab = assets.First(acd => acd.name == "acdProviPrimaryForwardVelocitySwing1");
                    ModdedEntityStates.ContactLight.Providence.P2.NewPrimary.Swing2.acdPrefab = assets.First(acd => acd.name == "acdProviPrimaryForwardVelocitySwing2");

                    ModdedEntityStates.ContactLight.Providence.P3.NewPrimary.Swing1.acdPrefab = assets.First(acd => acd.name == "acdProviPrimaryForwardVelocitySwing1");
                    ModdedEntityStates.ContactLight.Providence.P3.NewPrimary.Swing2.acdPrefab = assets.First(acd => acd.name == "acdProviPrimaryForwardVelocitySwing1"); // yes, 1, because in p3 states are roughly the same lenght compared to previous phases
                }));

                Content.CostTypes.AccessCard = new CostTypeDef()
                {
                    name = "EnemiesReturnsKeycardCost",
                    costStringFormatToken = "ENEMIES_RETURNS_CONTACTLIGHT_COST_KEYCARD_FORMAT",
                    isAffordable = delegate (CostTypeDef costTypeDef, CostTypeDef.IsAffordableContext context)
                    {
                        if (context.activator)
                        {
                            var characterBody = context.activator.GetComponent<CharacterBody>();
                            if (characterBody)
                            {
                                var inventory = characterBody.inventory;
                                if (inventory && !inventory.inventoryDisabled)
                                {
                                    return inventory.GetItemCountEffective(Content.Items.AccessCard) > 0;
                                }
                            }
                        }
                        return false;
                    },
                    payCost = delegate (CostTypeDef.PayCostContext context, CostTypeDef.PayCostResults result)
                    {
                        if (context.activatorBody && context.activatorBody.inventory)
                        {
                            var inventory = context.activatorBody.inventory;
                            Inventory.ItemTransformation itemTransformation = new Inventory.ItemTransformation()
                            {
                                originalItemIndex = Content.Items.AccessCard.itemIndex,
                                newItemIndex = ItemIndex.None,
                                maxToTransform = 1,
                            };
                            if (itemTransformation.TryTransform(inventory, out var result2))
                            {
                                result.AddTakenItemsFromTransformation(in result2);
                            }
                        }
                    },
                    colorIndex = ColorCatalog.ColorIndex.VoidCoin
                };
            }
            yield break;
        }

        private void CreateContactLightMusic()
        {
            #region CoalescenceReturns
            var dioramaTrack = ScriptableObject.CreateInstance<SoundAPI.Music.CustomMusicTrackDef>();
            dioramaTrack.cachedName = "EnemiesReturns_ContactLight_CoalescenceReturns";
            dioramaTrack.CustomStates = new List<SoundAPI.Music.CustomMusicTrackDef.CustomState>();
            dioramaTrack.comment = "Maria Papageorgiou & Chris Christodoulou - Coalescence Returns.. | ROR Returns (2023)";

            dioramaTrack.CustomStates.Add(new SoundAPI.Music.CustomMusicTrackDef.CustomState
            {
                GroupId = 3811162539U, // gathered from the MOD's Init bank txt file, state group id for gameplaySondChoice
                StateId = 1406885390U // Unknown
            });
            dioramaTrack.CustomStates.Add(new SoundAPI.Music.CustomMusicTrackDef.CustomState
            {
                GroupId = 792781730U, // gathered from the GAME's Init bank txt file
                StateId = 2607556080U // gathered from the GAME's Init bank txt file
            });

            Content.MusicTracks.CoalescenceReturns = dioramaTrack;
            #endregion

            #region Coalescence
            var coalescence = ScriptableObject.CreateInstance<SoundAPI.Music.CustomMusicTrackDef>();
            coalescence.cachedName = "EnemiesReturns_ContactLight_Coalescence";
            coalescence.CustomStates = new List<SoundAPI.Music.CustomMusicTrackDef.CustomState>();
            coalescence.comment = "Chris Christodoulou - Coalescence [2023 Remaster] | ROR Returns (2023)";

            coalescence.CustomStates.Add(new SoundAPI.Music.CustomMusicTrackDef.CustomState
            {
                GroupId = 3811162539U, // gathered from the MOD's Init bank txt file, state group id for gameplaySondChoice
                StateId = 4061259333U // Coalescence
            });
            coalescence.CustomStates.Add(new SoundAPI.Music.CustomMusicTrackDef.CustomState
            {
                GroupId = 792781730U, // gathered from the GAME's Init bank txt file
                StateId = 89505537U // gathered from the GAME's Init bank txt file
            });

            Content.MusicTracks.Coalescence = coalescence;
            #endregion

            #region Precipitation
            var precipitation = ScriptableObject.CreateInstance<SoundAPI.Music.CustomMusicTrackDef>();
            precipitation.cachedName = "EnemiesReturns_ContactLight_Precipitation";
            precipitation.CustomStates = new List<SoundAPI.Music.CustomMusicTrackDef.CustomState>();
            precipitation.comment = "Chris Christodoulou - Precipitation [2023 Remaster] | ROR Returns (2023)";

            precipitation.CustomStates.Add(new SoundAPI.Music.CustomMusicTrackDef.CustomState
            {
                GroupId = 3811162539U, // gathered from the MOD's Init bank txt file, state group id for gameplaySondChoice
                StateId = 2859217581U // Coalescence
            });
            precipitation.CustomStates.Add(new SoundAPI.Music.CustomMusicTrackDef.CustomState
            {
                GroupId = 792781730U, // gathered from the GAME's Init bank txt file
                StateId = 89505537U // gathered from the GAME's Init bank txt file
            });

            Content.MusicTracks.Precipitation = precipitation;
            #endregion

            #region DoubleFuckingRainbowReturns
            var doubleRainbow = ScriptableObject.CreateInstance<SoundAPI.Music.CustomMusicTrackDef>();
            doubleRainbow.cachedName = "EnemiesReturns_ContactLight_DoubleFngRainbowreturns";
            doubleRainbow.CustomStates = new List<SoundAPI.Music.CustomMusicTrackDef.CustomState>();
            doubleRainbow.comment = "Chris Christodoulou - Double F-ing Rainbow Returns | ROR Returns (2023)";

            doubleRainbow.CustomStates.Add(new SoundAPI.Music.CustomMusicTrackDef.CustomState
            {
                GroupId = 3811162539U, // gathered from the MOD's Init bank txt file, state group id for gameplaySondChoice
                StateId = 3810378790U // DoubleFngRainbowreturns
            });
            doubleRainbow.CustomStates.Add(new SoundAPI.Music.CustomMusicTrackDef.CustomState
            {
                GroupId = 792781730U, // gathered from the GAME's Init bank txt file
                StateId = 89505537U // gathered from the GAME's Init bank txt file
            });

            Content.MusicTracks.DoubleFngRainbowReturns = doubleRainbow;
            #endregion
        }
    }
}
