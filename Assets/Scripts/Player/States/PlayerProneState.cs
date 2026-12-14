using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;

public class PlayerProneState : PlayerStateBase
{
    private enum ProneChildState
    {
        Idle,
        Move,
        Crouch2Prone,
        Prone2Crouch
    }
    private ProneChildState childState;
    private ProneChildState ChildState
    {
        get => childState; set
        {
            switch (value)
            {
                case ProneChildState.Idle:
                    playerModel.PlayStateAnimation("Prone Idle");
                    break;
                case ProneChildState.Move:
                    playerModel.PlayStateAnimation("Prone Forward");
                    break;
                case ProneChildState.Crouch2Prone:
                    playerModel.PlayStateAnimation("Crouch To Prone");
                    break;
                case ProneChildState.Prone2Crouch:
                    playerModel.PlayStateAnimation("Prone To Crouch");
                    break;
                default:
                    break;
            }
            childState = value;
        }
    }

    private float animationTime; // 动画播放进度

    public override void Enter()
    {
        base.Enter();
        SetRightHandConstraintWeight(0); // 关闭右手瞄准约束
        ChildState = ProneChildState.Crouch2Prone;
        playerModel.PlayStateAnimation("NullState", layer: 1);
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

        #region 确保取消约束
        if (playerModel.rightHandConstraint.weight != 0)
        {
            playerModel.rightHandConstraint.weight = 0;
        }
        #endregion

        PlayerStates outState = PlayerStates.Idle; // 起身后切换到的状态

        #region 起身检测
        if (!playerController.isProned && ChildState != ProneChildState.Prone2Crouch)
        {
            ChildState = ProneChildState.Prone2Crouch;
            outState = PlayerStates.Idle;
        }
        if (playerController.isCrouched && ChildState != ProneChildState.Prone2Crouch)
        {
            ChildState = ProneChildState.Prone2Crouch;
            outState = PlayerStates.Crouched;
        }
        #endregion

        switch (ChildState)
        {
            case ProneChildState.Idle:
                OnIdleUpdate();
                break;
            case ProneChildState.Move:
                OnMoveUpdate();
                break;
            case ProneChildState.Crouch2Prone:
                #region 确保过度动画播放完毕后趴下
                if (CheckAnimatorStateName("Crouch To Prone", out animationTime))
                {
                    if (animationTime >= 0.6f)
                    {
                        ChildState = ProneChildState.Idle;
                    }
                }
                #endregion
                break;
            case ProneChildState.Prone2Crouch:
                #region 确保过度动画播放完毕后再起身
                if (CheckAnimatorStateName("Prone To Crouch", out animationTime))
                {
                    if (animationTime >= 0.7f)
                    {
                        playerModel.SwitchState(outState);
                        return;
                    }
                }
                #endregion
                break;
            default:
                break;
        }

    }

    private void OnMoveUpdate()
    {
        if (playerController.moveInput.magnitude == 0)
        {
            ChildState = ProneChildState.Idle;
        }

        PlayerRotateControlUpdate();
    }
    private void OnIdleUpdate()
    {
        if (playerController.moveInput.magnitude != 0)
        {
            ChildState = ProneChildState.Move;
        }
    }

    public override void Exit()
    {
        base.Exit();
        switch (playerModel.weaponType)
        {
            case CharacterWeaponType.Cold:
                break;
            case CharacterWeaponType.Hot:
                playerModel.PlayStateAnimation("Rifle Idle Normal", layer: 1);
                break;
        }
        SetRightHandConstraintWeight(1); // 恢复右手瞄准约束
        playerController.isProned = false;
        playerModel.SetRootMotion(null);
    }

}
