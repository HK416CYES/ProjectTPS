using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossIdleState : BossStateBase
{
    public override void Enter()
    {
        base.Enter();
        bossModel.PlayStateAnimation("Idle", 0.45f);
        bossModel.SetRootMotion(OnRootMotion);
    }

    public override void Update()
    {
        base.Update();
        float distance = Vector3.Distance(bossModel.transform.position, bossController.TargetPlayer.transform.position);
        if (distance <= bossController.TriggerRange)
        {
            bossModel.SwitchState(BossStates.Move);
            return;
        }
    }

    public override void Exit()
    {
        base.Exit();
        bossModel.SetRootMotion(null);
    }

}
