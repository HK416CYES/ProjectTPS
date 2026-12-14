using UnityEngine;

public class PlayerCrouchedState : PlayerStateBase
{
    private bool needResetCrouchStateOnExit = true; // 退出时是否需要重置蹲下状态，确保翻滚结束后依旧保持蹲下状态

    private enum CrouchedChildState
    {
        Idle,
        Move
    }
    private CrouchedChildState childState;
    private CrouchedChildState ChildState
    {
        get => childState; set
        {
            switch (value)
            {
                case CrouchedChildState.Idle:
                    playerModel.PlayStateAnimation("Crouched Idle");
                    break;
                case CrouchedChildState.Move:
                    playerModel.PlayStateAnimation("Crouched Walking");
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
        playerModel.SetRootMotion(OnRootMotion);
        switch (playerModel.weaponType)
        {
            case CharacterWeaponType.Cold:
                SetRightHandConstraintWeight(0); // 关闭右手瞄准约束
                break;
            case CharacterWeaponType.Hot:
                SetRightHandConstraintWeight(1); // 保持右手瞄准约束
                playerModel.SwitchHandConstraintState(PlayerStates.Crouched); // 切换右手约束状态
                break;
        }
        needResetCrouchStateOnExit = true;
        if (playerController.moveInput.magnitude == 0)
        {
            ChildState = CrouchedChildState.Idle;
        }
        else
        {
            ChildState = CrouchedChildState.Move;
        }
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

        #region 翻滚检测
        if (playerController.isRolling)
        {
            needResetCrouchStateOnExit = false;
            playerModel.SwitchState(PlayerStates.Roll);
            return;
        }
        #endregion

        #region 起身检测
        if (!playerController.isCrouched)
        {
            playerModel.SwitchState(PlayerStates.Idle);
            return;
        }
        #endregion

        #region 趴下检测
        if (playerController.isProned)
        {
            playerModel.SwitchState(PlayerStates.Proned);
            return;
        }
        #endregion


        switch (ChildState)
        {
            case CrouchedChildState.Idle:
                OnIdleUpdate();
                break;
            case CrouchedChildState.Move:
                OnMoveUpdate();
                break;
            default:
                break;
        }
    }

    /// <summary>
    /// 待机更新方法
    /// </summary>
    private void OnIdleUpdate()
    {
        //蹲下待机转蹲下移动
        if (playerController.moveInput.magnitude != 0)
        {
            ChildState = CrouchedChildState.Move;
            return;
        }
    }
    /// <summary>
    /// 移动更新方法
    /// </summary>
    private void OnMoveUpdate()
    {
        //蹲下移动转蹲下待机
        if (playerController.moveInput.magnitude == 0)
        {
            ChildState = CrouchedChildState.Idle;
            return;
        }

        PlayerRotateControlUpdate();
    }

    public override void Exit()
    {
        base.Exit();
        SetRightHandConstraintWeight(1); // 恢复右手瞄准约束
        if (playerModel.weaponType==CharacterWeaponType.Hot)
        {
            playerModel.SwitchHandConstraintState(PlayerStates.Idle); // 切换右手约束状态
        }
        playerModel.SetRootMotion(null);
        if (needResetCrouchStateOnExit) playerController.isCrouched = false;
    }
}
