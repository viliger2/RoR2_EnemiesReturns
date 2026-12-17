using EnemiesReturns.Configuration;
using EnemiesReturns.Configuration.Judgement;
using EnemiesReturns.Configuration.LynxTribe;
using EnemiesReturns.Items.AdrenalineCore;
using LookingGlass.ItemStatsNameSpace;
using RoR2;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using StatType = LookingGlass.ItemStatsNameSpace.ItemStatsDef.ValueType;
using Units = LookingGlass.ItemStatsNameSpace.ItemStatsDef.MeasurementUnits;

namespace EnemiesReturns.ModCompats
{
    // Stat lines LookingGlass shows under item descriptions. Values follow each item's code, not its description.
    // Every method touching LookingGlass types is NoInlining so nothing loads unless LookingGlass is installed.
    public class LookingGlassCompat
    {
        public const string PLUGIN_GUID = "droppod.lookingglass";

        private static bool? _enabled;

        public static bool enabled
        {
            get
            {
                if (_enabled == null)
                {
                    _enabled = BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey(PLUGIN_GUID);
                }
                return (bool)_enabled;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        public static void Hooks()
        {
            ItemCatalog.availability.CallWhenAvailable(RegisterItemStats);
            EquipmentCatalog.availability.CallWhenAvailable(RegisterEquipmentStats);
        }

        private struct Line
        {
            public string description; 
            public int valueType; 
            public int units;
            public Line(string d, StatType v, Units u) 
            { 
                description = d; 
                valueType = (int)v; 
                units = (int)u; 
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static ItemStatsDef Create(Line[] lines)
        {
            var def = new ItemStatsDef();
            foreach (var l in lines) 
            { 
                def.descriptions.Add(l.description); 
                def.valueTypes.Add((StatType)l.valueType); 
                def.measurementUnits.Add((Units)l.units); 
            }
            return def;
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static void AddItem(ItemDef item, Func<int, List<float>> values, params Line[] lines)
        {
            if (!item || item.itemIndex == ItemIndex.None)
            {
                return; // disabled in config
            }
            var def = Create(lines); 
            def.calculateValuesFlat = values;
            ItemDefinitions.allItemDefinitions[(int)item.itemIndex] = def;
        }

        // Proc chances LookingGlass should show luck-adjusted.
        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static void AddChanceItem(ItemDef item, Func<float, int, List<float>> values, params Line[] lines)
        {
            if (!item || item.itemIndex == ItemIndex.None)
            {
                return;
            }
            var def = Create(lines); 
            def.hasChance = true; 
            def.calculateValuesNew = (luck, count, proc) => values(luck, count);
            ItemDefinitions.allItemDefinitions[(int)item.itemIndex] = def;
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static void AddEquipment(EquipmentDef equip, Func<List<float>> values, params Line[] lines)
        {
            if (!equip || equip.equipmentIndex == EquipmentIndex.None)
            {
                return;
            }
            var def = Create(lines); 
            def.calculateValuesFlat = _ => values();
            ItemDefinitions.allEquipmentDefinitions[(int)equip.equipmentIndex] = def;
        }

        // Same rerolls as Util.CheckRoll. chance is 0..1.
        private static float ChanceWithLuck(float chance, float luck)
        {
            chance = Math.Min(chance, 1f);
            int rolls = (int)Math.Ceiling(luck);
            if (rolls > 0)
            {
                return 1f - (float)Math.Pow(1f - chance, rolls + 1);
            }
            if (rolls < 0)
            {
                return (float)Math.Pow(chance, -rolls + 1);
            }
            return chance;
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static void RegisterItemStats()
        {
            try
            {
                AddChanceItem(
                    Content.Items.ColossalCurl, 
                    (luck, count) => new List<float>
                    {
                        ChanceWithLuck(Colossus.KnurlProcChance.Value / 100f, luck),
                        Colossus.KnurlDamage.Value + Colossus.KnurlDamagePerStack.Value * (count - 1)
                    },
                    new Line("Chance: ", StatType.Utility, Units.Percentage), 
                    new Line("TOTAL Damage: ", StatType.Damage, Units.Percentage));

                // Same as BaseFireExplosion: damage + damagePerStack * (stack - 1).
                var lanternLines = new List<Line>
                {
                    new Line("Pillar Damage: ", StatType.Damage, Units.Percentage),
                    new Line("Radius: ", StatType.Utility, Units.Meters),
                    new Line("Explosion Delay: ", StatType.Utility, Units.Seconds)
                };
                if (Ifrit.SpawnPillarOnChampionKillEliteKills.Value)
                {
                    lanternLines.Add(new Line("Elite Kill Chance: ", StatType.Utility, Units.Percentage));
                }
                AddChanceItem(Content.Items.SpawnPillarOnChampionKill, (luck, count) =>
                    {
                        var values = new List<float>
                        {
                            Ifrit.SpawnPillarOnChampionKillDamage.Value + Ifrit.SpawnPillarOnChampionKillDamagePerStack.Value * (count - 1),
                            Ifrit.SpawnPillarOnChampionKillRadius.Value,
                            Ifrit.SpawnPillarOnChampionKillChargeTime.Value
                        };
                        if (Ifrit.SpawnPillarOnChampionKillEliteKills.Value)
                        {
                            values.Add(ChanceWithLuck(Ifrit.SpawnPillarOnChampionKillEliteChance.Value / 100f, luck));
                        }
                        return values;
                    }, lanternLines.ToArray());

                // Tribesmen get BoostDamage/BoostHp items (+10% each); both only grow past the 4th stack (LynxFetishItemBehavior).
                AddItem(Content.Items.LynxFetish, count => new List<float>
                    {
                        Math.Min(count, 4),
                        (LynxTotem.LynxFetishBonusDamage.Value + LynxTotem.LynxFetishBonusDamagePerStack.Value * Math.Max(0, count - 4)) / 10f,
                        (LynxTotem.LynxFetishBonusHP.Value + LynxTotem.LynxFetishBonusHPPerStack.Value * Math.Max(0, count - 4)) / 10f
                    },
                    new Line("Max Tribesmen: ", StatType.Utility, Units.Number),
                    new Line("Tribesman Bonus Damage: ", StatType.Damage, Units.Percentage),
                    new Line("Tribesman Bonus Health: ", StatType.Health, Units.Percentage));

                // Points per level shrink hyperbolically, same as AdrenalineCoreMasterComponent.SetItemCount.
                AddItem(Content.Items.AdrenalineCore, count => new List<float>
                    {
                        AdrenalineCoreMasterComponent.defaultMaxLevel + AdrenalineCoreMasterComponent.perStackMaxLevel * (count - 1),
                        AdrenalineCoreMasterComponent.pointsPerLevel * (1f - Util.ConvertAmplificationPercentageIntoReductionNormalized(AdrenalineCoreMasterComponent.itemCountModifier / 100f * (count - 1))),
                        AdrenalineCoreMasterComponent.attackSpeedPerLevel / 100f,
                        AdrenalineCoreMasterComponent.movementSpeedPerLevel / 100f
                    },
                    new Line("Max Level: ", StatType.Utility, Units.Number),
                    new Line("Points per Level: ", StatType.Utility, Units.Number),
                    new Line("Attack Speed per Level: ", StatType.Damage, Units.Percentage),
                    new Line("Movement Speed per Level: ", StatType.Utility, Units.Percentage));
            }
            catch (Exception e)
            {
                Log.Error("Failed to register LookingGlass item stats: " + e);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static void RegisterEquipmentStats()
        {
            try
            {
                // Bonus hit against Aeonians is damage * MithrixHammerAeonianBonusDamage, used by both boss weapons.
                AddEquipment(
                    Content.Equipment.MithrixHammer, 
                    () => new List<float> 
                    { 
                        Judgement.MithrixHammerDamageCoefficient.Value, 
                        Judgement.MithrixHammerAeonianBonusDamage.Value 
                    },
                    new Line("Damage: ", StatType.Damage, Units.Percentage), 
                    new Line("Bonus Damage vs Aeonians: ", StatType.Damage, Units.Percentage));

                AddEquipment(
                    Content.Equipment.VoidlingWeapon, 
                    () => new List<float> { 
                        Judgement.VoidlingWeaponDamageCoefficient.Value, 
                        Judgement.VoidlingWeaponBulletRange.Value, 
                        Judgement.MithrixHammerAeonianBonusDamage.Value 
                    },
                    new Line("Damage: ", StatType.Damage, Units.Percentage), 
                    new Line("Range: ", StatType.Utility, Units.Meters), 
                    new Line("Bonus Damage vs Aeonians: ", StatType.Damage, Units.Percentage));

                AddEquipment(
                    Content.Equipment.EliteAeonian, 
                    () => new List<float> 
                    { 
                        UnityEngine.Mathf.Clamp01(Judgement.AeonianEliteStunAndFreezeReduction.Value) 
                    },
                    new Line("Stun and Freeze Reduction: ", StatType.Utility, Units.Percentage));
            }
            catch (Exception e)
            {
                Log.Error("Failed to register LookingGlass equipment stats: " + e);
            }
        }
    }
}
