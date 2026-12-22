using EntityStates;
using RoR2;
using RoR2.Projectile;
using System.Collections.Generic;
using UnityEngine;

namespace EnemiesReturns.ModdedEntityStates.ContactLight.Providence.BaseStates.BaseSkulls
{
    public abstract class BaseSkullsAttack : BaseState
    {
        public abstract string layerName { get; }

        public abstract string animationState { get; }

        public abstract string playbackRateParamName { get; }

        public static GameObject projectileNormalPrefab;

        public static GameObject projectileRedPrefab;

        public static GameObject effectPrefab;

        public static GameObject effectPrefabRed;

        public abstract float damageCoefficient { get; }

        public abstract float baseFireFrequency { get; }

        public abstract int projectilesToSpawn { get; }

        public abstract int additionalProjectilesPerPlayer { get; }

        public abstract float projectileSpeed { get; }

        public abstract float maxDistance { get; }

        public abstract bool canBeRed { get; }

        public abstract int spawnOnPlayerEachCount { get; }

        public abstract float minimalProjectileLifetime { get; }

        public abstract DamageTypeCombo damageType { get; }

        private int totalProjectiles;

        private List<CharacterBody> activePlayers;

        private float timer;

        private int projectilesSpawned;

        private Transform originPoint;

        public override void OnEnter()
        {
            base.OnEnter();

            activePlayers = Utils.GetActiveAndAlivePlayerBodies();
            totalProjectiles = projectilesToSpawn + additionalProjectilesPerPlayer * Mathf.Max(0, activePlayers.Count - 1);

            originPoint = FindModelChild("ClonesSpawnOrigin");
            if (!originPoint)
            {
                originPoint = gameObject.transform;
            }
            StartAimMode(totalProjectiles * baseFireFrequency);
        }

        public abstract EntityState GetNextState(); 

        public override void FixedUpdate()
        {
            base.FixedUpdate();

            if (projectilesSpawned >= totalProjectiles && isAuthority)
            {
                outer.SetNextState(GetNextState());
            }

            if (timer <= 0f)
            {
                PlayCrossfade(layerName, animationState, playbackRateParamName, baseFireFrequency, 0.1f);
                if (isAuthority)
                {
                    var projectileSpeed = this.projectileSpeed;

                    var targetBody = activePlayers[projectilesSpawned % activePlayers.Count];
                    if (!targetBody || !targetBody.healthComponent || !targetBody.healthComponent.alive)
                    {
                        projectilesSpawned++;
                        return;
                    }

                    bool isRed = canBeRed && ((projectilesSpawned / activePlayers.Count) % 2 != 0);
                    bool directSpawn = (projectilesSpawned / activePlayers.Count) % spawnOnPlayerEachCount == 0;

                    var xOffset = GetRandomOffset();
                    var zOffset = GetRandomOffset();
                    var yOffset = 3f; // magic number, so if the target is grounded skulls are fully above it and not half sumbmerged
                    bool isGrounded = true;

                    if (targetBody.characterMotor && !targetBody.characterMotor.isGrounded)
                    {
                        isGrounded = false;
                        yOffset = GetRandomOffset();
                        var distanceToFloor = maxDistance;
                        var distanceToCeiling = maxDistance;
                        if (Physics.Raycast(targetBody.footPosition, Vector3.down, out var hitInfo, maxDistance, LayerIndex.world.mask, QueryTriggerInteraction.UseGlobal))
                        {
                            distanceToFloor = Vector3.Distance(targetBody.footPosition, hitInfo.point);
                        }
                        if (Physics.Raycast(targetBody.footPosition, Vector3.up, out var hitInfo2, maxDistance, LayerIndex.world.mask, QueryTriggerInteraction.UseGlobal))
                        {
                            distanceToCeiling = Vector3.Distance(targetBody.footPosition, hitInfo2.point);
                        }
                        yOffset = Mathf.Clamp(yOffset, -distanceToFloor, distanceToCeiling);
                    }

                    var position = targetBody.footPosition + xOffset * Vector3.right + yOffset * Vector3.up + zOffset * Vector3.forward;
                    if (directSpawn)
                    {
                        position = targetBody.footPosition;
                        if (isGrounded)
                        {
                            position += Vector3.up * yOffset;
                        }
                    }
                    var distance = Vector3.Distance(originPoint.position, position);

                    var projectileLifetime = distance / projectileSpeed;
                    if(projectileLifetime < minimalProjectileLifetime)
                    {
                        projectileLifetime = minimalProjectileLifetime;
                        projectileSpeed = distance / projectileLifetime;
                    }
                    
                    var effectData = new EffectData()
                    {
                        genericFloat = projectileLifetime, // use EffectRetimer component on effect to rescale effect duration
                        origin = position,
                        rotation = Quaternion.identity,
                    };

                    EffectManager.SpawnEffect(isRed ? effectPrefabRed : effectPrefab, effectData, true);

                    var projectileInfo = new FireProjectileInfo()
                    {
                        crit = RollCrit(),
                        damage = damageStat * damageCoefficient,
                        fuseOverride = projectileLifetime,
                        maxDistance = distance,
                        owner = gameObject,
                        position = originPoint.position,
                        rotation = Util.QuaternionSafeLookRotation((position - originPoint.position).normalized),
                        useFuseOverride = true,
                        useSpeedOverride = true,
                        speedOverride = projectileSpeed,
                        projectilePrefab = projectileNormalPrefab,
                        damageTypeOverride = damageType
                    };
                    if (isRed)
                    {
                        projectileInfo.projectilePrefab = projectileRedPrefab;
                        projectileInfo.damage = 99999f;
                        projectileInfo.damageTypeOverride |= DamageType.NonLethal | DamageType.BypassArmor | DamageType.BypassBlock | DamageType.BypassOneShotProtection;
                        //projectileInfo.damageTypeOverride |= DamageType.NonLethal;
                    }

                    ProjectileManager.instance.FireProjectile(projectileInfo);

                    projectilesSpawned++;
                }
                timer += baseFireFrequency;
            }
            timer -= GetDeltaTime();
            float GetRandomOffset()
            {
                return UnityEngine.Random.Range(-maxDistance, maxDistance);
            }
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Death;
        }
    }
}
