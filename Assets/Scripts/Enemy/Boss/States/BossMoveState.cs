using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossMoveState : BossStateBase
{
    private enum MoveChildState
    {
        FastRun
    }
    private MoveChildState childState;
    private MoveChildState ChildState
    {
        get => childState;
        set
        {
            switch (value)
            {
                case MoveChildState.FastRun:
                    bossModel.PlayStateAnimation("FastRun");
                    bossController.navMeshAgent.speed = bossController.FastRunSpeed;
                    break;
                default:
                    break;
            }
            childState = value;
        }
    }

    private float distance; // ???????????????

    public override void Enter()
    {
        base.Enter();
        bossModel.SetRootMotion(OnRootMotion);
        ChildState = MoveChildState.FastRun;
        bossController.navMeshAgent.isStopped = false;
    }

    public override void Update()
    {
        base.Update();
        bossController.navMeshAgent.SetDestination(bossController.TargetPlayer.transform.position);
        distance = Vector3.Distance(bossModel.transform.position, bossController.TargetPlayer.transform.position);

        if (distance > bossController.TrackRange)
        {
            bossModel.SwitchState(BossStates.Idle);
            return;
        }
        if (distance <= bossController.StandAttackRange)
        {
            if (Physics.Raycast(bossController.transform.position + Vector3.up,
                bossController.TargetPlayer.transform.position - bossController.transform.position,
                out RaycastHit rayHit,
                bossController.StandAttackRange + 0.3f,
                LayerMask.GetMask("Player"))) // ?????????????????????????????????
            {
                bossModel.SwitchState(BossStates.Attack);
                return;
            }
        }

        switch (ChildState)
        {
            case MoveChildState.FastRun:
                FastRunUpdate();
                break;
            default:
                break;
        }
    }
    private void FastRunUpdate()
    {
    }

    public override void Exit()
    {
        base.Exit();
        bossModel.SetRootMotion(null);
        bossController.navMeshAgent.isStopped = true;
    }
}
