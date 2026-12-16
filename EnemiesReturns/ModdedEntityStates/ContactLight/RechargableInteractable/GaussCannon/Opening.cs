using EnemiesReturns.Reflection;
using EntityStates;
using RoR2;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace EnemiesReturns.ModdedEntityStates.ContactLight.RechargableInteractable.GaussCannon
{
    [RegisterEntityState]
    public class Opening : RechargableInteractable.Opening
    {
        public override EntityState GetNextState()
        {
            return new Recharging();
        }
    }
}
