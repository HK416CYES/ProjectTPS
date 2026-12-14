using Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

public class PlayerSkillAttackState : PlayerStateBase
{
    private SkillInfo skillInfo; // 技能的信息
    private CinemachineInputProvider cinemachineInput; // Cinemachine输入系统控制器，用于改变XYAxis
    private InputActionReference XY_Action; // 输入系统鼠标控制配置文件，cinemachineInput中XYAxis的缓存

    public void InitData(SkillInfo skillInfo)
    {
        this.skillInfo = skillInfo;
        ChangeCameraOnEnter();
        playerModel.PlayStateAnimation(this.skillInfo.skillConfig.AnimationName);
        StartSkill();
    }

    public override void Enter() // 所有Enter中的skillInfo相关操作放入InitData方法中进行！Enter先于InitData调用
    {
        base.Enter();
        playerController.CanSwitchSkill = false; // 防止玩家立刻切换技能
        SetRightHandConstraintWeight(0);
        playerModel.rightHandConstraint.weight = 0;
        playerModel.SetRootMotion(OnRootMotion);
    }

    public override void Update()
    {
        base.Update();
        #region 待机检测
        if (CheckAnimatorStateName(skillInfo.skillConfig.AnimationName, out float animationTime) && animationTime >= 1)
        {
            //回到待机
            playerModel.SwitchState(PlayerStates.Idle);
            return;
        }
        #endregion

        #region 攻击检测
        if (CheckStandAttack())
        {
            playerModel.SwitchState(PlayerStates.Attack);
            return;
        }
        #endregion

        #region 技能检测
        if (playerController.isSpecialSkillAttack)
        {
            if (playerController.CheckAndEnterSkillState()) return;
        }
        #endregion

        #region 旋转逻辑
        if (skillInfo.skillConfig.ReleaseData.CanRotate)
        {
            PlayerRotateControlUpdate();
        }
        #endregion

        if (playerController.CanSwitchSkill)
        {
            #region 跳跃检测
            if (playerController.isJumping)
            {
                playerModel.HoverMoveSpeed = 0;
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
        }

    }

    private bool CheckStandAttack()
    {
        return playerController.isSwordAttacking && playerController.CanSwitchSkill;
    }

    public override void Exit()
    {
        base.Exit();
        ChangeCameraOnExit();
        SetRightHandConstraintWeight(1);
        playerModel.SetRootMotion(null);
        playerController.SkillCanSwitch();
        skillInfo = null;
    }

    private void StartSkill()
    {
        //playerController.StartAttack(skillConfig);
        Debug.Log("玩家释放了特殊技!");
    }

    /// <summary>
    /// 进入时的相机改变方法
    /// </summary>
    private void ChangeCameraOnEnter()
    {
        CameraController.Instance.ClearFreeCameraInput(); // 清空相机输入，防止移动相机

        #region 设置技能相机看向目标，同步位置
        CameraController.Instance.SkillCamera.LookAt = playerModel.transform;
        CameraController.Instance.SkillCamera.transform.position = new Vector3(
            CameraController.Instance.freeLookCamera.transform.position.x,
            skillInfo.SkillCameraTransform.position.y,
            CameraController.Instance.freeLookCamera.transform.position.z);
        #endregion

        //设置相机过渡时间后改变相机优先级（切换相机）
        CameraController.Instance.SetCinemachineBrainBlendTime(skillInfo.SkillCameraBlendTime);
        CameraController.Instance.SkillCamera.Priority = CameraController.Instance.freeLookCamera.Priority + 10;
    }
    /// <summary>
    /// 退出时的相机改变方法
    /// </summary>
    private void ChangeCameraOnExit()
    {
        CameraController.Instance.RestoreFreeCameraInput(); // 恢复相机输入

        //改变相机优先级（切换相机）完成后设置相机过渡时间
        CameraController.Instance.SetCinemachineBrainBlendTime(
            CameraController.Instance.DefaultCinemachineBlendTime, skillInfo.SkillCameraBlendTime);
        CameraController.Instance.SkillCamera.Priority = CameraController.Instance.freeLookCamera.Priority - 10;
    }
}
