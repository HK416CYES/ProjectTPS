using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerAttackState : PlayerStateBase
{
    private int currentAttackIndex = -1;
    public int CurrentAttackIndex
    {
        get => currentAttackIndex; set
        {
            if (value >= playerController.standAttackConfigs.Length) currentAttackIndex = 0;
            else currentAttackIndex = value;
        }
    }

    public override void Enter()
    {
        base.Enter();
        SetRightHandConstraintWeight(0);
        currentAttackIndex = -1; // 初始化攻击索引
        StandAttack();
        playerModel.SetRootMotion(OnRootMotion);
    }

    public override void Update()
    {
        base.Update();
        #region 确保取消约束
        if (playerModel.rightHandConstraint.weight != 0)
        {
            playerModel.rightHandConstraint.weight = 0;
        }
        #endregion

        #region 待机检测
        if (CheckAnimatorStateName(
            playerController.standAttackConfigs[currentAttackIndex].AnimationName, out float animationTime) &&
            animationTime >= playerController.standAttackConfigs[currentAttackIndex].AnimationEndCheckRate)
        {
            playerModel.SwitchState(PlayerStates.Idle);
            return;
        }
        #endregion

        #region 旋转逻辑
        if (playerController.CurrentSkillConfig.ReleaseData.CanRotate)
        {
            //计算本地空间移动方向与模型正前方之间的夹角
            float rad = Mathf.Atan2(playerController.localMovement.x, playerController.localMovement.z);
            //旋转到移动方向
            playerModel.transform.Rotate(0, rad * playerController.attackRotationSpeed * Time.deltaTime, 0);
        }
        #endregion

        #region 角色切换检测
        if (playerController.switchCharacter)
        {
            playerModel.SwitchState(PlayerStates.Escape);
            return;
        }
        #endregion

        if (playerController.CanSwitchSkill)
        {
            #region 技能检测
            if (playerController.isSpecialSkillAttack)
            {
                if (playerController.CheckAndEnterSkillState()) return;
            }
            #endregion

            #region 普攻检测
            if (playerController.isSwordAttacking)
            {
                StandAttack();
                return;
            }
            #endregion
        }
    }

    public override void Exit()
    {
        base.Exit();
        playerController.SkillCanSwitch();
        playerModel.SetRootMotion(null);
        SetRightHandConstraintWeight(1);
    }

    /// <summary>
    /// 普攻方法
    /// </summary>
    private void StandAttack()
    {
        CurrentAttackIndex++;
        playerController.StartAttack(playerController.standAttackConfigs[CurrentAttackIndex]);
    }
}
