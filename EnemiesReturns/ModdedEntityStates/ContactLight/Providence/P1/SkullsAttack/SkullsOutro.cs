using EnemiesReturns.ModdedEntityStates.ContactLight.Providence.BaseStates.BaseSkulls;
using EnemiesReturns.ModdedEntityStates.ContactLight.Providence.P1.Special;
using EnemiesReturns.Reflection;
using EntityStates;
using RoR2;
using System;
using System.Collections.Generic;
using System.Text;

namespace EnemiesReturns.ModdedEntityStates.ContactLight.Providence.P1.SkullsAttack
{

    [RegisterEntityState]
    public class SkullsOutro : BaseSkullOutro
    {
        public override float baseDuration => 1.5f;

        public override string layerName => "Gesture, Override";

        public override string animationStateName => "SummonSkullsExit";

        public override void OnExit()
        {
            base.OnExit();
            var genericSkill = (skillLocator ? skillLocator.secondary : null);
            if (genericSkill)
            {
                genericSkill.UnsetSkillOverride(outer, OutroFireRings.replacementSkillDef, GenericSkill.SkillOverridePriority.Contextual);
            }
        }

        public override EntityState GetNextState()
        {
            return EntityStateCatalog.InstantiateState(ref outer.mainStateType);
        }
    }
}
