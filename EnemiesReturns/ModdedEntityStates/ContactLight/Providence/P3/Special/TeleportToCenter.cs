using EnemiesReturns.Reflection;
using EntityStates;
using RoR2;
using UnityEngine;

namespace EnemiesReturns.ModdedEntityStates.ContactLight.Providence.P3.Special
{
    [RegisterEntityState]
    public class TeleportToCenter : BaseState
    {
        public static float baseDuration => 3f;

        public static GameObject teleportEffect;

        private Transform modelTransform;

        public override void OnEnter()
        {
            base.OnEnter();
            PlayCrossfade("Gesture, Override", "BeamInitTeleport", 0.1f);

            modelTransform = GetModelTransform();
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (fixedAge > baseDuration && isAuthority)
            {
                outer.SetNextState(new RotatingLaserBegin());
            }
        }

        private void SpawnTeleportEffect()
        {
            var data = new EffectData()
            {
                origin = FindModelChild("TeleportEffectOrigin").position,
                rotation = Quaternion.identity,
            };
            EffectManager.SpawnEffect(teleportEffect, data, false);
        }

        public override void OnExit()
        {
            base.OnExit();
            PlayCrossfade("Gesture, Override", "BufferEmpty", 0.1f);
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Death;
        }

        private void HideModel()
        {
            if (!modelTransform)
            {
                return;
            }
            var characterModel = modelTransform.GetComponent<CharacterModel>();
            var hurtboxGroup = modelTransform.GetComponent<HurtBoxGroup>();

            if (characterModel)
            {
                characterModel.invisibilityCount++;
            }
            if (hurtboxGroup)
            {
                hurtboxGroup.hurtBoxesDeactivatorCounter++;
            }
        }

        private void ShowModel()
        {
            if (!modelTransform)
            {
                return;
            }
            var characterModel = modelTransform.GetComponent<CharacterModel>();
            var hurtboxGroup = modelTransform.GetComponent<HurtBoxGroup>();

            if (characterModel)
            {
                characterModel.invisibilityCount--;
            }
            if (hurtboxGroup)
            {
                hurtboxGroup.hurtBoxesDeactivatorCounter--;
            }
        }
    }
}
