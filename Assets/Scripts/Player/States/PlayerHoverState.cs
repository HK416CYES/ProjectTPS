using System.Collections;
using UnityEngine;

public class PlayerHoverState : PlayerStateBase
{
    private enum HoverChildState
    {
        Loop,
        Land
    }

    private HoverChildState childState;
    private HoverChildState ChildState
    {
        get => childState;
        set
        {
            switch (value)
            {
                case HoverChildState.Loop:
                    playerModel.PlayStateAnimation("Hover");
                    break;
                case HoverChildState.Land:
                    playerModel.PlayStateAnimation("Land");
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
        //playerModel.footStepAudioSource.Stop(); // 停止脚步声
        playerModel.SetRootMotion(OnRootMotion);
        SetRightHandConstraintWeight(0); // 关闭右手瞄准约束

        if (Physics.Raycast(playerModel.transform.position + Vector3.up * 0.2f,
                Vector3.down,
                playerController.fallHeight + 0.2f))
        {
            ChildState = HoverChildState.Land;
            return;
        }
        else
        {
            ChildState = HoverChildState.Loop;
            return;
        }
    }

    public override void Update()
    {
        base.Update();

        switch (ChildState)
        {
            case HoverChildState.Loop:
                #region 落地检测
                if (Physics.Raycast(playerModel.transform.position + Vector3.up * 0.2f,
                    Vector3.down,
                    playerController.groundCheckDistance + 1.2f))
                {
                    ChildState = HoverChildState.Land;
                    break;
                }
                #endregion
                AirControl();
                break;
            case HoverChildState.Land:
                #region 落地动画完成检测
                if (CheckAnimatorStateName("Land", out float animationTime))
                {
                    if (animationTime >= 0.38f)
                    {
                        playerModel.SwitchState(PlayerStates.Idle);
                        break;
                    }
                }
                #endregion
                AirControl();
                break;
            default:
                break;
        }
    }

    public override void Exit()
    {
        base.Exit();
        playerModel.SetRootMotion(null);
        SetRightHandConstraintWeight(1); // 恢复右手瞄准约束
        playerModel.HoverMoveSpeed = playerModel.InitHoverMoveSpeed;
    }

    private void AirControl()
    {
        Vector3 motion = Vector3.zero;
        if (playerController.moveInput.magnitude != 0)
        {
            Vector3 input = new(playerController.moveInput.x, 0, playerController.moveInput.y);
            Vector3 dir = Camera.main.transform.TransformDirection(input);
            motion.x = playerModel.HoverMoveSpeed * Time.deltaTime * dir.x;
            motion.z = playerModel.HoverMoveSpeed * Time.deltaTime * dir.z;

            PlayerRotateControlUpdate();
        }

        playerModel.cc.Move(motion);
    }

    protected override void OnRootMotion(Vector3 detlaPos, Quaternion detlaQuaternion)
    {
        switch (ChildState)
        {
            case HoverChildState.Loop: // 下落状态下模拟重力
                detlaPos.y += playerController.gravity * Time.deltaTime;
                playerModel.cc.Move(detlaPos);
                break;
            case HoverChildState.Land: // 落地状态下确保每帧都有重力，防止因为过度而产生悬空卡顿
                if (Mathf.Abs(detlaPos.y) < Mathf.Abs(playerController.gravity * Time.deltaTime))
                {
                    detlaPos = new Vector3(detlaPos.x, playerController.gravity * Time.deltaTime, detlaPos.z);
                }
                playerModel.cc.Move(detlaPos);
                break;
            default:
                break;
        }

    }
}
