using EnemiesReturns.ModdedEntityStates.Colossus;
using EnemiesReturns.Reflection;
using EntityStates;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace EnemiesReturns.ModdedEntityStates.ContactLight.Providence
{
    [RegisterEntityState]
    public class MainState : GenericCharacterMain
    {
        public override void Update()
        {
            base.Update();
            if (base.isAuthority && base.characterMotor.isGrounded && characterBody.isPlayerControlled)
            {
                if (Input.GetKeyDown(EnemiesReturns.Configuration.ContactLight.Providence.ProvidencePhase1.TauntKey.Value))
                {
                    this.outer.SetInterruptState(new TauntPlayer(), InterruptPriority.Any);
                }
                if (Input.GetKeyDown(EnemiesReturns.Configuration.ContactLight.Providence.ProvidencePhase1.AuraFarmKey.Value))
                {
                    this.outer.SetInterruptState(new AuraFarmPlayer(), InterruptPriority.Any);
                }
            }
        }
    }
}
