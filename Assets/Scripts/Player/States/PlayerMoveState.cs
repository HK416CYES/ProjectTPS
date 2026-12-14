using System.Collections;
using UnityEngine;

public class PlayerMoveState : PlayerStateBase
{
    private enum MoveChildState
    {
        Move,
        Stop,
        Sprint
    }
    private MoveChildState childState;
    private MoveChildState ChildState
    {
        get => childState;
        set
        {
            switch (value)
            {
                case MoveChildState.Move:
                    if (!playerController.IsCharacterStarting) // 从Start状态切换过来时，防止重复播放Move动画
                    {
                        playerModel.PlayStateAnimation("Move");
                    }
                    break;
                case MoveChildState.Stop:
                    playerModel.transform.localEulerAngles = new Vector3(0, playerModel.transform.localEulerAngles.y, 0); // 重置Z轴旋转
                    playerModel.PlayStateAnimation("RunStop");
                    break;
                case MoveChildState.Sprint:
                    playerModel.transform.localEulerAngles = new Vector3(0, playerModel.transform.localEulerAngles.y, 0); // 重置Z轴旋转
                    if (++sprintcount >= 2) // 一段奔跑下冲刺次数超过2次后，禁止冲刺
                    {
                        canSprint = false;
                        sprintcount = 0;
                    }
                    playerController.dodgeAndSprintCDTimer = Time.time;
                    SetRightHandConstraintWeight(0);
                    playerModel.rightHandConstraint.weight = 0;
                    playerModel.PlayStateAnimation("Sprint", 0.1f);
                    break;
                default:
                    break;
            }
            childState = value;
        }
    }

    private float moveValue = 0;
    private int sprintcount = 0; // 冲刺次数，限制连续冲刺次数
    private bool canSprint = true; // 是否可以冲刺

    public override void Enter()
    {
        base.Enter();
        playerModel.SetRootMotion(OnRootMotion);
        ChildState = MoveChildState.Move;
        sprintcount = 0;
        canSprint = true;
        if (playerController.IsCharacterStarting) // 从Start状态切换过来时，防止moveValue归零
        {
            moveValue = 2;
            playerController.IsCharacterStarting = false;
        }
        else
        {
            moveValue = 0;
        }
    }

    public override void Update()
    {
        base.Update();
        #region 技能检测
        if (playerController.isSpecialSkillAttack)
        {
            if (playerController.CheckAndEnterSkillState()) return;
        }
        #endregion

        #region 开火检测
        if (playerController.isSwordAttacking)
        {
            playerModel.SwitchState(PlayerStates.Attack);
            return;
        }
        #endregion

        #region 瞄准或闪避检测
        if (playerController.AimOrDodge)
        {
            switch (playerModel.weaponType)
            {
                case CharacterWeaponType.Cold:
                    if (!playerController.isSprint) // 未按下冲刺键但按下闪避键时进入闪避
                    {
                        playerModel.SwitchState(PlayerStates.Dodge);
                        return;
                    }
                    break;
                case CharacterWeaponType.Hot:
                    playerModel.SwitchState(PlayerStates.Aiming);
                    return;
            }
        }
        #endregion

        #region 防御检测
        if (playerController.isDefenseing && playerModel.weaponType == CharacterWeaponType.Cold)
        {
            playerModel.SwitchState(PlayerStates.Defense);
        }
        #endregion

        #region 角色切换检测
        if (playerController.switchCharacter)
        {
            playerModel.SwitchState(PlayerStates.Escape);
            return;
        }
        #endregion

        #region 跳跃检测
        if (playerController.isJumping)
        {
            playerModel.HoverMoveSpeed += moveValue;
            playerModel.SwitchState(PlayerStates.Jump);
            return;
        }
        #endregion

        #region 翻滚检测
        if (playerController.isRolling)
        {
            playerModel.SwitchState(PlayerStates.Roll);
        }
        #endregion

        #region 下蹲检测
        if (playerController.isCrouched)
        {
            playerModel.SwitchState(PlayerStates.Crouched);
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
            case MoveChildState.Move:
                OnMoveUpdate();
                break;
            case MoveChildState.Stop:
                OnStopUpdate();
                break;
            case MoveChildState.Sprint:
                if (CheckAnimatorStateName("Sprint", out float animatonTime) && animatonTime >= 0.8f)
                {
                    ChildState = MoveChildState.Move;
                    SetRightHandConstraintWeight(1);
                }
                break;
            default:
                break;
        }
    }

    /// <summary>
    /// 在Move子状态中每帧调用
    /// </summary>
    private void OnMoveUpdate()
    {
        PlayerRotateControlUpdate();

        #region 突刺检测
        // 冷兵器按下了冲刺键和闪避键时进入突刺
        if (playerController.isSprint &&
            playerModel.weaponType == CharacterWeaponType.Cold &&
            playerController.AimOrDodge &&
            canSprint)
        {
            ChildState = MoveChildState.Sprint;
            return;
        }
        #endregion

        #region 停下检测
        if (playerController.moveInput.magnitude == 0)
        {
            if (moveValue >= 0.7f)
            {
                ChildState = MoveChildState.Stop;
            }
            else
            {
                playerModel.SwitchState(PlayerStates.Idle);
            }
            return;
        }
        #endregion

        #region 处理奔跑
        if (playerController.isSprint)
        {
            moveValue = Mathf.Lerp(moveValue, 2, playerModel.Walk2RunTransitionSpeed * Time.deltaTime);
        }
        else
        {
            canSprint = true;
            sprintcount = 0;
            moveValue = Mathf.Lerp(moveValue, 0, playerModel.Walk2RunTransitionSpeed * Time.deltaTime);
        }
        playerModel.animator.SetFloat("MoveValue", moveValue);
        #endregion
    }
    /// <summary>
    /// 在Stop子状态中每帧调用
    /// </summary>
    private void OnStopUpdate()
    {
        #region 检测RunStop是否播放完毕
        if (CheckAnimatorStateName("RunStop", out float animationTime))
        {
            if (animationTime >= 0.85f)
            {
                playerModel.SwitchState(PlayerStates.Idle);
            }
        }
        #endregion
    }

    public override void Exit()
    {
        base.Exit();
        playerModel.transform.localEulerAngles = new Vector3(0, playerModel.transform.localEulerAngles.y, 0); // 退出移动状态时重置Z轴旋转
        playerModel.SetRootMotion(null);
    }

    protected override void PlayerRotateControlUpdate()
    {
        //计算本地空间移动方向与模型正前方之间的夹角
        float rad = Mathf.Atan2(playerController.localMovement.x, playerController.localMovement.z);
        float turnValue = Mathf.Clamp(-rad / (Mathf.PI * 0.33f), -1, 1); // 计算转向幅度
        float currentZRotation = turnValue *
            (playerController.isSprint ? playerController.maxZEulerAngleForRun : playerController.maxZEulerAngleForWalk);

        // Y轴水平旋转增量（基于世界空间）
        float yAngleDelta = rad * playerController.rotationSpeed * Time.deltaTime;
        Quaternion yRotationDelta = Quaternion.AngleAxis(yAngleDelta, Vector3.up);
        playerModel.transform.rotation = yRotationDelta * playerModel.transform.rotation;

        // 平滑插值计算Z轴倾斜旋转（基于局部空间）
        Quaternion currentLocalRotation = playerModel.transform.localRotation;
        Quaternion targetLocalRotation = Quaternion.Euler(currentLocalRotation.eulerAngles.x,
            currentLocalRotation.eulerAngles.y,
            currentZRotation);
        playerModel.transform.localRotation = Quaternion.Slerp(currentLocalRotation, targetLocalRotation,
            playerController.ZRotationSpeed * Time.deltaTime);
    }
}
