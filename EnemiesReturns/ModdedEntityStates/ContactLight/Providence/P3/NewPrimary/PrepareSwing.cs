using EnemiesReturns.Reflection;
using EntityStates;
using RoR2.Projectile;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using static EnemiesReturns.ModdedEntityStates.ContactLight.Providence.BaseStates.BaseNewPrimary.BasePrepareAndFireSpawnClones;

namespace EnemiesReturns.ModdedEntityStates.ContactLight.Providence.P3.NewPrimary
{
    [RegisterEntityState]
    public class PrepareSwing : BaseState
    {
        public static float baseDuration => Configuration.ContactLight.Providence.ProvidencePhase3.P3PrimaryPreSwingDuration.Value;

        private float duration;

        public override void OnEnter()
        {
            base.OnEnter();
            duration = baseDuration / attackSpeedStat;
            PlayCrossfade("Gesture, Override", "SwingPrep", "combo.playbackRate", duration, 0.1f);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();

            if (isAuthority && fixedAge > duration)
            {
                outer.SetNextState(new Swing1());
            }

            characterDirection.forward = GetAimRay().direction.normalized;
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }
}
