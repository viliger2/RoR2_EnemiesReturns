using EnemiesReturns.ModdedEntityStates.ContactLight.Providence.P1.Utility;
using EnemiesReturns.Reflection;
using EntityStates;
using RoR2.Skills;
using System;
using System.Collections.Generic;
using System.Text;

namespace EnemiesReturns.ModdedEntityStates.ContactLight.Providence.P1.Special
{
    [RegisterEntityState]
    public class OutroFireRings : BaseState
    {
        public static float baseDuration = 1f;

        public static SkillDef replacementSkillDef;

        public static bool goIntoLeap = true;

        private float duration;

        public override void OnEnter()
        {
            base.OnEnter();
            duration = baseDuration / attackSpeedStat;

            PlayCrossfade("Gesture, Override", "ExitFireRing", "swordSlam.attack", duration, 0.2f);
            var genericSkill = (skillLocator ? skillLocator.secondary : null);
            if (genericSkill)
            {
                genericSkill.SetSkillOverride(outer, replacementSkillDef, RoR2.GenericSkill.SkillOverridePriority.Contextual);
            }
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if(isAuthority && fixedAge > duration)
            {
                if (goIntoLeap)
                {
                    outer.SetNextState(new SearchForTarget());
                }
                else 
                { 
                    outer.SetNextStateToMain();
                }
            }
        }

        public override void OnExit()
        {
            base.OnExit();
            PlayCrossfade("Gesture, Override", "BufferEmpty", 0.1f);
        }

    }
}
