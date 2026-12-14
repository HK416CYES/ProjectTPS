using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerEscapeState : PlayerStateBase
{
    private Vector3 escapeMovement;

    private enum LeaveChildState
    {
        Turn,
        Run
    }
    private LeaveChildState childState;
    private LeaveChildState ChildState
    {
        get => childState; set
        {
            switch (value)
            {
                case LeaveChildState.Turn:
                    playerModel.PlayStateAnimation("Running Turn 180");
                    break;
                case LeaveChildState.Run:
                    playerModel.PlayStateAnimation("Standard Run", 0.1f);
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
        playerModel.transform.parent = null; // 防止逃跑时被敌人武器碰撞到后从父物体上获取IHurt接口，触发受伤逻辑

        playerController.CharacterSwitch();//通知PlayerController切换玩家

        playerModel.cc.excludeLayers = ~LayerMask.GetMask("Env"); // 只与Env产生碰撞

        //处理移动方向
        escapeMovement = new Vector3(-playerModel.transform.forward.x, 0, -playerModel.transform.forward.z);
        ChildState = LeaveChildState.Turn; // 进入状态时先播放转身动画

        playerModel.SetRootMotion(OnRootMotion);

    }

    public override void Update()
    {
        base.Update();
        switch (ChildState)
        {
            case LeaveChildState.Turn:
                OnTurnUpdate();
                break;
            case LeaveChildState.Run:
                OnRunUpdate();
                break;
            default:
                break;
        }
    }

    private void OnTurnUpdate()
    {
        if (CheckAnimatorStateName("Running Turn 180", out float animationTime) && animationTime >= 1)
        {
            ChildState = LeaveChildState.Run;
            return;
        }
    }

    private void OnRunUpdate()
    {
        #region 处理移动方向
        playerModel.transform.forward = Vector3.Lerp(playerModel.transform.forward, escapeMovement.normalized, playerController.rotationSpeed * 0.1f * Time.deltaTime);
        #endregion

        //TODO:销毁模型
        playerModel.DestoryCharacter(0.5f);
    }

    public override void Exit()
    {
        base.Exit();
    }

    protected override void OnRootMotion(Vector3 detlaPos, Quaternion detlaQuaternion)
    {
        base.OnRootMotion(detlaPos, detlaQuaternion);
        playerModel.transform.Rotate(detlaQuaternion.eulerAngles); // 应用旋转
    }
}
