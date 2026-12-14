using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using UnityEngine;

public class PlayerDodgeState : PlayerStateBase
{
    private Vector3 closestTargetDirction; // 最近目标的方向

    public override void Enter()
    {
        base.Enter();
        playerController.dodgeAndSprintCDTimer = Time.time;

        if (!playerController.targetTrackController.haveTarget)
        {
            playerModel.animator.SetFloat("ClosestTargetDictionX", 0);
            playerModel.animator.SetFloat("ClosestTargetDictionY", -1);
        }
        else
        {
            closestTargetDirction = playerModel.transform.InverseTransformDirection(
                (playerModel.transform.position - playerController.targetTrackController.closestTarget.transform.position)
                .normalized);
            playerModel.animator.SetFloat("ClosestTargetDictionX", closestTargetDirction.x);
            playerModel.animator.SetFloat("ClosestTargetDictionY", closestTargetDirction.z);
        }

        SetRightHandConstraintWeight(0);
        playerModel.rightHandConstraint.weight = 0;
        playerModel.PlayStateAnimation("Dodge", 0.1f);
        playerModel.SetRootMotion(OnRootMotion);
    }

    public override void Update()
    {
        base.Update();
        if (CheckAnimatorStateName("Dodge", out float animationTime) && animationTime >= 0.8f)
        {
            playerModel.SwitchState(PlayerStates.Idle);
        }
    }

    public override void Exit()
    {
        base.Exit();
        SetRightHandConstraintWeight(1);
        playerModel.SetRootMotion(null);
    }

}
