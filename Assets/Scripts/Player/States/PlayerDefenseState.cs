using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerDefenseState : PlayerStateBase
{
    private enum DefenseChildStates
    {
        Start,
        Loop,
        WaitCounterattack,
        Counterattack,
        HitBreak
    }
    private DefenseChildStates childState;
    private DefenseChildStates ChildState
    {
        get => childState;
        set
        {
            switch (value)
            {
                case DefenseChildStates.Start:
                    SetRightHandConstraintWeight(0);
                    playerModel.rightHandConstraint.weight = 0; // 取消右手约束，防止Start动画失效
                    playerModel.PlayStateAnimation("DefenseStart", layer: 1);
                    break;
                case DefenseChildStates.Loop:
                    SetRightHandConstraintWeight(1); // 开启右手约束，防止Loop动画失效
                    playerModel.PlayStateAnimation("DefenseLoop", layer: 1);
                    break;
                case DefenseChildStates.WaitCounterattack:
                    waitCounterattackTimer = Time.time; // 更新格挡弹反等待开始时间
                    SetRightHandConstraintWeight(0);
                    playerModel.rightHandConstraint.weight = 0; // 取消右手约束，防止Hit动画失效
                    playerModel.PlayStateAnimation("DefenseHit", layer: 1);
                    break;
                case DefenseChildStates.Counterattack:
                    SetRightHandConstraintWeight(0);
                    playerModel.rightHandConstraint.weight = 0; // 取消右手约束，防止CounterAttack动画失效
                    playerModel.PlayStateAnimation("NullState", layer: 1);
                    playerController.StartAttack(playerController.counterattackConfig);
                    break;
                case DefenseChildStates.HitBreak:
                    SetRightHandConstraintWeight(0);
                    playerModel.rightHandConstraint.weight = 0;
                    playerModel.PlayStateAnimation("DefenseHitBreak");
                    playerModel.PlayStateAnimation("NullState", layer: 1);
                    break;
                default:
                    break;
            }
            childState = value;
        }
    }

    private float waitCounterattackTimer = 0; // 格挡弹反等待时间计时器
    private int defenseSuccessCount = 0; // 防御成功计数器

    #region 动画机参数
    private float aimingX = 0;
    private float aimingY = 0;
    private float transitionSpeed = 5;
    #endregion

    public override void Enter()
    {
        base.Enter();
        playerModel.PlayStateAnimation("Aiming");
        ChildState = DefenseChildStates.Start;
        playerModel.SetRootMotion(OnRootMotion);
        playerModel.SwitchHandConstraintState(PlayerStates.Defense);
        defenseSuccessCount = 0;
    }

    public override void Update()
    {
        base.Update();
        //模型快速旋转至相机方向
        playerModel.transform.rotation = Quaternion.Euler(0, Camera.main.transform.eulerAngles.y, 0);

        #region 格挡取消检测
        if (!playerController.isDefenseing)
        {
            playerModel.SwitchState(PlayerStates.Idle);
        }
        #endregion

        #region 移动输入
        aimingX = Mathf.Lerp(aimingX, playerController.moveInput.x, transitionSpeed * Time.deltaTime);
        aimingY = Mathf.Lerp(aimingY, playerController.moveInput.y, transitionSpeed * Time.deltaTime);
        playerModel.animator.SetFloat("AimingX", aimingX);
        playerModel.animator.SetFloat("AimingY", aimingY);
        #endregion

        switch (ChildState)
        {
            case DefenseChildStates.Start:
                if (CheckAnimatorStateName("DefenseStart", out float startAnimationTime, 1) && startAnimationTime >= 1)
                {
                    ChildState = DefenseChildStates.Loop;
                    break;
                }
                break;
            case DefenseChildStates.Loop:
                break;
            case DefenseChildStates.WaitCounterattack:
                #region Hit动画播放完毕检测
                if (CheckAnimatorStateName("DefenseHit", out float hitAnimationTime, 1) && hitAnimationTime >= 0.9f)
                {
                    SetRightHandConstraintWeight(1); // 开启右手约束，防止Loop动画失效
                    playerModel.PlayStateAnimation("DefenseLoop", layer: 1);
                    hitAnimationTime = 0;
                }
                #endregion
                #region 格挡弹反超时检测
                if (Time.time - waitCounterattackTimer > playerController.waitCounterattackTime)
                {
                    ChildState = DefenseChildStates.Loop;
                    break;
                }
                #endregion
                #region 反击检测
                if (playerController.isSwordAttacking) // 反击检测
                {
                    ChildState = DefenseChildStates.Counterattack;
                    break;
                }
                #endregion
                break;
            case DefenseChildStates.Counterattack:
                #region 格挡弹反攻击结束检测
                if (CheckAnimatorStateName(playerController.counterattackConfig.AnimationName, out float animationTime) && animationTime >= 1)
                {
                    playerModel.SwitchState(PlayerStates.Idle);
                    return;
                }
                else if (playerController.CanSwitchSkill && playerController.isSwordAttacking)
                {
                    playerModel.SwitchState(PlayerStates.Attack);
                    return;
                }
                #endregion
                break;
            case DefenseChildStates.HitBreak:
                if (CheckAnimatorStateName("DefenseHitBreak", out float hitBreakAnimationTime) && hitBreakAnimationTime >= 0.85f)
                {
                    playerModel.SwitchState(PlayerStates.Idle);
                    return;
                }
                break;
            default:
                break;
        }
    }

    public override void Exit()
    {
        base.Exit();
        playerModel.SetRootMotion(null);
        SetRightHandConstraintWeight(1);
        playerModel.SwitchHandConstraintState(PlayerStates.Idle);
        playerModel.PlayStateAnimation("NullState", layer: 1);
    }

    /// <summary>
    /// 在格挡成功状态下被击中的回调方法，使子状态切换为等待弹反
    /// </summary>
    public void HurtWithDefense()
    {
        defenseSuccessCount++;
        if (defenseSuccessCount >= playerController.maxDefenseCount) // 如果防御成功次数达到最大次数，则退出防御状态
        {
            defenseSuccessCount = 0;
            ChildState = DefenseChildStates.HitBreak;
            return;
        }
        if (ChildState == DefenseChildStates.Loop)
        {
            ChildState = DefenseChildStates.WaitCounterattack;
        }
    }

}
