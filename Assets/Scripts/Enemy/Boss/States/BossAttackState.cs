using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossAttackState : BossStateBase
{
    private int currentAttackIndex = -1;
    public int CurrentAttackIndex
    {
        get => currentAttackIndex; set
        {
            if (value >= bossController.standAttackConfigs.Length) currentAttackIndex = 0;
            else currentAttackIndex = value;
        }
    }

    public override void Enter()
    {
        base.Enter();
        currentAttackIndex = -1; // ?????????????
        StandAttack();
        bossModel.SetRootMotion(OnRootMotion);
    }

    public override void Update()
    {
        base.Update();
        float distance = Vector3.Distance(bossModel.transform.position, bossController.TargetPlayer.transform.position);

        if (distance < bossController.StandAttackRange && bossController.CanSwitchSkill)
        {
            StandAttack();
        }

        //??????????????????????
        if (distance > bossController.StandAttackRange)
        {
            bossModel.SwitchState(BossStates.Move);
            return;
        }
    }

    public override void Exit()
    {
        base.Exit();
        bossController.SkillCanSwitch();
        bossModel.SetRootMotion(null);
    }

    /// <summary>
    /// ???????
    /// </summary>
    private void StandAttack()
    {
        Vector3 lookAtPos = new Vector3(bossController.TargetPlayer.transform.position.x, bossController.transform.position.y,
            bossController.TargetPlayer.transform.position.z);
        bossController.transform.LookAt(lookAtPos); // ????????????
        CurrentAttackIndex++;
        bossController.StartAttack(bossController.standAttackConfigs[CurrentAttackIndex]);
    }
}
