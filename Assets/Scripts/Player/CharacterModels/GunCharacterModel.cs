using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations.Rigging;

/// <summary>
/// 玩家热武器模型基类
/// </summary>
public class GunCharacterModel : PlayerModelBase
{
    #region 约束相关
    public MultiAimConstraint bodyAimConstraint; // 瞄准状态下身体约束
    public MultiAimConstraint rightHandAimConstraint; // 瞄准状态下右手约束

    public Transform rightAimingPos; // 右手目标瞄准位置

    public Transform leftAimingPos; // 左手目标瞄准位置

    [Tooltip("瞄准相机公转点位置")] public Transform aimingCameraRevolutionTrans; // 瞄准相机公转点位置
    [Tooltip("瞄准相机位置")] public Transform aimingCameraPosTransform; // 瞄准相机位置
    #endregion

    public override void Init(ISkillOwner skillOwner, List<string> enemyTagList)
    {
        SwitchState(PlayerStates.Idle);

        weaponType = CharacterWeaponType.Hot;

        PlayStateAnimation("Rifle Idle Normal", layer: 1);
        WeightedTransformArray weightedTransforms = new()
        {
            new WeightedTransform(PlayerController.Instance.AimTarget, 1)
        };
        bodyAimConstraint.data.sourceObjects = weightedTransforms;
        rightHandAimConstraint.data.sourceObjects = weightedTransforms;
        rigBuilder.Build();
    }

    public override void SwitchState(PlayerStates state, bool reEnter = false)
    {
        switch (state)
        {
            case PlayerStates.Idle:
                stateMachine.EnterState<PlayerIdleState>(reEnter);
                break;
            case PlayerStates.Move:
                stateMachine.EnterState<PlayerMoveState>(reEnter);
                break;
            case PlayerStates.Jump:
                stateMachine.EnterState<PlayerJumpState>(reEnter);
                break;
            case PlayerStates.Hover:
                stateMachine.EnterState<PlayerHoverState>(reEnter);
                break;
            case PlayerStates.Crouched:
                stateMachine.EnterState<PlayerCrouchedState>(reEnter);
                break;
            case PlayerStates.Proned:
                stateMachine.EnterState<PlayerProneState>(reEnter);
                break;
            case PlayerStates.Roll:
                stateMachine.EnterState<PlayerRollState>(reEnter);
                break;
            case PlayerStates.Escape:
                stateMachine.EnterState<PlayerEscapeState>(reEnter);
                break;
            case PlayerStates.Start:
                stateMachine.EnterState<PlayerStartState>(reEnter);
                break;
            case PlayerStates.Aiming:
                stateMachine.EnterState<PlayerAimingState>(reEnter);
                break;
            case PlayerStates.Hurt:
                stateMachine.EnterState<PlayerHurtState>(reEnter);
                break;
            default:
                Debug.LogError($"没有状态：{state}");
                break;
        }
        currentPlayerState = state;
    }

    /// <summary>
    /// 切换右手锚点位置
    /// </summary>
    public override void SwitchHandConstraintState(PlayerStates playerStates)
    {
        if (handSwitchCoroutine != null)
        {
            StopCoroutine(handSwitchCoroutine);
        }
        switch (playerStates)
        {
            case PlayerStates.Crouched:
                handSwitchCoroutine = StartCoroutine(DoSwitchHandConstraintState(rightCrouchedPos, leftCrouchedPos));
                break;
            case PlayerStates.Proned:
                break;
            case PlayerStates.Aiming:
                handSwitchCoroutine = StartCoroutine(DoSwitchHandConstraintState(rightAimingPos, leftAimingPos));
                break;
            default:
                handSwitchCoroutine = StartCoroutine(DoSwitchHandConstraintState(rightIdlePos, leftIdlePos));
                break;
        }
    }

    /// <summary>
    /// 瞄准相机控制
    /// </summary>
    public void AimingCameraControlUpdate()
    {
        CameraController cc = CameraController.Instance;

        // 控制瞄准相机公转点垂直方向旋转
        aimingCameraRevolutionTrans.eulerAngles += new Vector3(-PlayerController.Instance.lookInput.y * cc.aimingCameraSensitivity * Time.deltaTime, 0, 0);

        #region 垂直旋转越界检测
        if (CameraController.GetSingedAngle(aimingCameraRevolutionTrans.eulerAngles).x < cc.aimingCameraMaxElevationAngle)
        {
            Debug.Log(CameraController.GetSingedAngle(aimingCameraRevolutionTrans.eulerAngles).x);
            aimingCameraRevolutionTrans.eulerAngles = new(360 + cc.aimingCameraMaxElevationAngle,
                aimingCameraRevolutionTrans.eulerAngles.y, aimingCameraRevolutionTrans.eulerAngles.z);
        }
        else if (CameraController.GetSingedAngle(aimingCameraRevolutionTrans.eulerAngles).x > cc.aimingCameraMaxDepressionAngle)
        {
            Debug.Log(CameraController.GetSingedAngle(aimingCameraRevolutionTrans.eulerAngles).x);
            aimingCameraRevolutionTrans.eulerAngles = new(cc.aimingCameraMaxDepressionAngle,
                aimingCameraRevolutionTrans.eulerAngles.y, aimingCameraRevolutionTrans.eulerAngles.z);
        }
        #endregion

        //同步相机旋转（应用公转点旋转到相机）
        cc.aimingCamera.transform.eulerAngles = new Vector3(aimingCameraPosTransform.eulerAngles.x,
            aimingCameraPosTransform.eulerAngles.y,
            cc.aimingCamera.transform.eulerAngles.z);
    }

    /// <summary>
    /// 瞄准相机射线检测，防止穿模
    /// </summary>
    public void AimingCameraColliderUpdate()
    {
        // 计算模型在以相机为基础的XoZ平面上的位置
        Vector3 modelXoZPos = new(transform.position.x, aimingCameraPosTransform.position.y, transform.position.z);
        // XoZ平面上模型与相机的二维矢量
        Vector3 XoZDirction = aimingCameraPosTransform.position - modelXoZPos;
        // 定义射线
        Ray ray = new(modelXoZPos, XoZDirction);
        if (Physics.Raycast(ray, out RaycastHit hit, XoZDirction.magnitude, LayerMask.GetMask("Env")))
        {
            CameraController.Instance.aimingCamera.Follow = null;
            CameraController.Instance.aimingCamera.transform.position = hit.point - XoZDirction.normalized * 0.3f;
        }
        else
        {
            CameraController.Instance.aimingCamera.Follow = aimingCameraPosTransform;
        }
    }

}
