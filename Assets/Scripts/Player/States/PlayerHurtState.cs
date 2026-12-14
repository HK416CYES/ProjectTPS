using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerHurtState : PlayerStateBase
{
    private Skill_HitData HitData => playerController.HitData;
    private Transform SourceTrans => playerController.HurtSource.ModelTransform;
    private float hardTimer = 0; // 僵直时间计时器

    private enum HurtChildState
    {
        NormalHurt, //普通受伤
        Down, // 被击倒
        Rise // 起身
    }
    private HurtChildState childState;
    private HurtChildState ChildState
    {
        get => childState;
        set
        {
            switch (value)
            {
                case HurtChildState.NormalHurt:
                    //获取攻击来向并播放对应受伤动画
                    Vector3 hitDict = (SourceTrans.position - playerModel.transform.position).normalized;
                    playerModel.animator.SetFloat("HitDictX", hitDict.x);
                    playerModel.animator.SetFloat("HitDictY", hitDict.z);
                    playerModel.PlayStateAnimation("Hurt");
                    break;
                case HurtChildState.Down:
                    Vector3 lookAtPos1 = new(SourceTrans.position.x, playerModel.transform.position.y, SourceTrans.position.z);
                    playerModel.transform.LookAt(lookAtPos1); // 受击时看向攻击源
                    playerModel.PlayStateAnimation("Down");
                    break;
                case HurtChildState.Rise:
                    playerModel.PlayStateAnimation("Rise");
                    Vector3 lookAtPos2 = new(SourceTrans.position.x, playerModel.transform.position.y, SourceTrans.position.z);
                    playerModel.transform.LookAt(lookAtPos2); // 起身时看向攻击源
                    break;
                default:
                    break;
            }
            childState = value;
        }
    }

    public override void Enter()
    {
        base.Enter();
        hardTimer = Time.time;
        if (HitData.Down)
        {
            ChildState = HurtChildState.Down;
        }
        else
        {
            ChildState = HurtChildState.NormalHurt;
        }
        playerModel.SetRootMotion(OnRootMotion);
    }

    public override void Update()
    {
        base.Update();
        #region 角色切换检测
        if (playerController.switchCharacter)
        {
            playerModel.SwitchState(PlayerStates.Escape);
            return;
        }
        #endregion

        switch (ChildState)
        {
            case HurtChildState.NormalHurt:
                if (CheckAnimatorStateName("Hurt", out float animationTime1) && animationTime1 >= 0.7f)
                {
                    SwitchToIdle();
                    return;
                }
                break;
            case HurtChildState.Down:
                if (CheckAnimatorStateName("Down", out float animationTime2) && animationTime2 >= 1)
                {
                    ChildState = HurtChildState.Rise;
                }
                break;
            case HurtChildState.Rise:
                //检测起身动画播放完毕
                if (CheckAnimatorStateName("Rise", out float animationTime3) && animationTime3 >= 0.85f)
                {
                    SwitchToIdle();
                    return;
                }
                break;
            default:
                break;
        }
    }

    /// <summary>
    /// 检测后切换到Idle
    /// </summary>
    private void SwitchToIdle()
    {
        if (Time.time - hardTimer > HitData.HardTime) // 检测僵直是否结束
        {
            playerModel.SwitchState(PlayerStates.Idle);
        }
    }

    public override void Exit()
    {
        base.Exit();
        playerModel.SetRootMotion(null);
    }
}
