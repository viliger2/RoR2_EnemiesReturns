using EnemiesReturns.Reflection;
using RoR2;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace EnemiesReturns.ModdedEntityStates.ContactLight.RechargableInteractable.GaussCannon
{
    [RegisterEntityState]
    public class Recharging : RechargableInteractable.Recharging
    {
        public override float baseDuration { get => 30f; set => base.baseDuration = 30f; }
    }
}
