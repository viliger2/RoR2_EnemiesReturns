using EnemiesReturns.Reflection;
using EntityStates;
using RoR2;
using RoR2.Projectile;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using static EnemiesReturns.ModdedEntityStates.ContactLight.Providence.BaseStates.BaseNewPrimary.BasePrepareAndFireSpawnClones;
using static RoR2.BrotherUltPattern;

namespace EnemiesReturns.ModdedEntityStates.ContactLight.Providence.P3.NewPrimary
{
    [RegisterEntityState]
    public class FireClones : BaseState
    {
        public static float baseDuration = 1.75f;

        public static float basePatternSetupDelay = 0.1f;

        public static float additionalEffectDuration = 0.8f;

        public static GameObject effectPrefab;

        public static GameObject projectilePrefab;

        public static Pattern[] patterns => new Pattern[]
        {
            new Circle()
            {
                count = Configuration.ContactLight.Providence.ProvidencePhase3.P3PrimaryCloneCircleCount.Value,
                radius = Configuration.ContactLight.Providence.ProvidencePhase3.P3PrimaryCloneCircleRadius.Value,
            },
            new Cross()
            {
                pointsPerArm = Configuration.ContactLight.Providence.ProvidencePhase3.P3PrimaryCloneCrossPointPerArm.Value,
                distance = Configuration.ContactLight.Providence.ProvidencePhase3.P3PrimaryCloneCrossPointDistanceBetween.Value,
                rotationInternal = 0f
            },
            new Cross()
            {
                pointsPerArm = Configuration.ContactLight.Providence.ProvidencePhase3.P3PrimaryCloneCrossPointPerArm.Value,
                distance = Configuration.ContactLight.Providence.ProvidencePhase3.P3PrimaryCloneCrossPointDistanceBetween.Value,
                rotationInternal = 45f
            },
            new Triangle()
            {
                rowCount = Configuration.ContactLight.Providence.ProvidencePhase3.P3PrimaryCloneTriangleRowCount.Value,
                distanceBetweenPoints =  Configuration.ContactLight.Providence.ProvidencePhase3.P3PrimaryCloneTriangleDistanceBetweenPoints.Value,
                distanceBetweenRows =  Configuration.ContactLight.Providence.ProvidencePhase3.P3PrimaryCloneTriangleDistanceBetweenRows.Value
            }
        };

        public static float damageCoefficient => Configuration.ContactLight.Providence.ProvidencePhase3.P3PrimaryCloneDamage.Value;

        public static float projectileLifetime => Configuration.ContactLight.Providence.ProvidencePhase3.P3PrimaryCloneLifetime.Value;

        public static float searchDistance => Configuration.ContactLight.Providence.ProvidencePhase3.P3PrimaryCloneSearchDistance.Value;

        public static float searchAngle => Configuration.ContactLight.Providence.ProvidencePhase3.P3PrimaryCloneMaxSearchAngle.Value;

        private float duration;

        private float patternSetupDelay;

        private Animator animator;

        private Transform originPoint;

        private Vector3[] spawnPoints = Array.Empty<Vector3>();

        private Vector3 prevPosition;

        private Vector3 currentPosition;

        private Transform target;

        private bool spawnedEffects;

        private bool spawnedProjectiles;

        public override void OnEnter()
        {
            base.OnEnter();
            duration = baseDuration / attackSpeedStat;
            patternSetupDelay = duration * basePatternSetupDelay;

            animator = GetModelAnimator();

            if (isAuthority)
            {
                target = FindTarget();
                currentPosition = target.position;
            }

            PlayCrossfade("Gesture, Override", "ProjectileSummon", "combo.playbackRate", duration, 0.1f);

            originPoint = FindModelChild("ClonesSpawnOrigin");
            if (!originPoint)
            {
                originPoint = gameObject.transform;
            }
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (isAuthority && fixedAge < patternSetupDelay)
            {
                prevPosition = currentPosition;
                currentPosition = target.position;
            }

            if(isAuthority && fixedAge > patternSetupDelay && !spawnedEffects)
            {
                if (isAuthority)
                {
                    SetupPattern();
                    SpawnEffects();
                    StartAimMode();
                }
                spawnedEffects = true;
            }

            if(isAuthority && animator.GetFloat("FireProjectiles.attack") > 0.9f)
            {
                if (!spawnedProjectiles)
                {
                    FireProjectiles();
                }
                spawnedProjectiles = true;
            }

            if (!spawnedEffects)
            {
                characterDirection.forward = GetAimRay().direction.normalized;
            }

            if (isAuthority && fixedAge > duration)
            {
                outer.SetNextStateToMain();
            }
        }

        public override void OnExit()
        {
            base.OnExit();
            PlayAnimation("Gesture, Override", "BufferEmpty");
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }

        private void FireProjectiles()
        {
            foreach (var target in spawnPoints)
            {
                var distance = Vector3.Distance(target, originPoint.position);

                var projectileInfo = new FireProjectileInfo()
                {
                    crit = RollCrit(),
                    damage = damageStat * damageCoefficient,
                    fuseOverride = projectileLifetime,
                    maxDistance = distance,
                    owner = gameObject,
                    position = originPoint.position,
                    rotation = Util.QuaternionSafeLookRotation((target - originPoint.position).normalized),
                    useFuseOverride = true,
                    useSpeedOverride = true,
                    speedOverride = distance / projectileLifetime,
                    projectilePrefab = projectilePrefab,
                    damageTypeOverride = DamageTypeCombo.GenericPrimary
                };

                ProjectileManager.instance.FireProjectile(projectileInfo);
            }
        }

        private Transform FindTarget()
        {
            BullseyeSearch search = new BullseyeSearch();
            search.teamMaskFilter = TeamMask.allButNeutral;
            if (teamComponent)
            {
                search.teamMaskFilter.RemoveTeam(teamComponent.teamIndex);
            }
            search.maxDistanceFilter = searchDistance;
            search.maxAngleFilter = searchAngle;
            var aimRay = GetAimRay();
            search.searchOrigin = aimRay.origin;
            search.searchDirection = aimRay.direction;
            search.filterByLoS = false;
            search.sortMode = BullseyeSearch.SortMode.Angle;
            search.RefreshCandidates();
            search.FilterByPlayers();
            var hurtBox = search.GetResults().FirstOrDefault();
            if (hurtBox)
            {
                return hurtBox.healthComponent.transform;
            }
            else
            {
                foreach (var ai in characterBody.master.aiComponents)
                {
                    if (!ai.currentEnemy.characterBody)
                    {
                        continue;
                    }

                    return ai.currentEnemy.characterBody.transform;
                }
            }

            return base.transform;
        }

        private void SetupPattern()
        {
            if (!target)
            {
                return;
            }

            var center = target.position;
            if (target.gameObject.TryGetComponent<CharacterBody>(out var body))
            {
                center = body.corePosition;
                if (body.characterMotor && body.characterMotor.isGrounded)
                {
                    center += Vector3.up * 3f; // magic number, so if the target is grounded skulls are fully above it and not half sumbmerged
                }
            }

            var pattern = patterns[UnityEngine.Random.Range(0, patterns.Length)];

            pattern.center = center;
            pattern.direction = (currentPosition - prevPosition).normalized;
            spawnPoints = pattern.Generate();
        }

        private void SpawnEffects()
        {
            if (!effectPrefab)
            {
                return;
            }

            foreach (var target in spawnPoints)
            {
                if (effectPrefab)
                {
                    var effectData = new EffectData()
                    {
                        genericFloat = projectileLifetime + additionalEffectDuration,
                        origin = target,
                        rotation = Quaternion.identity,
                    };

                    EffectManager.SpawnEffect(effectPrefab, effectData, true);
                }
            }
        }
    }
}
