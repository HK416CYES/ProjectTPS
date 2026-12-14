using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerAimingState : PlayerStateBase
{
    #region 动画机参数
    private float aimingX = 0;
    private float aimingY = 0;
    private float transitionSpeed = 5;
    #endregion

    public override void Enter()
    {
        base.Enter();
        //模型快速旋转至相机方向
        playerModel.transform.rotation = Quaternion.Euler(0, Camera.main.transform.eulerAngles.y, 0);
        playerModel.PlayStateAnimation("Aiming");
        playerModel.PlayStateAnimation("Rifle Idle Aiming", layer: 1);
        playerController.EnterAim();
        SetRightHandConstraintWeight(1); // 保持右手约束
        playerModel.SwitchHandConstraintState(PlayerStates.Aiming); // 切换右手约束状态
        playerModel.SetRootMotion(OnRootMotion);
    }

    public override void Update()
    {
        base.Update();
        ((GunCharacterModel)playerModel).AimingCameraColliderUpdate();

        playerModel.transform.localEulerAngles += new Vector3(
            0, playerController.lookInput.x * CameraController.Instance.aimingCameraSensitivity * Time.deltaTime, 0);
        ((GunCharacterModel)playerModel).AimingCameraControlUpdate();

        AimingTargetUpdate();

        #region 瞄准取消检测
        if (!playerController.AimOrDodge)
        {
            playerModel.SwitchState(PlayerStates.Idle);
            return;
        }
        #endregion

        #region 移动输入
        aimingX = Mathf.Lerp(aimingX, playerController.moveInput.x, transitionSpeed * Time.deltaTime);
        aimingY = Mathf.Lerp(aimingY, playerController.moveInput.y, transitionSpeed * Time.deltaTime);
        playerModel.animator.SetFloat("AimingX", aimingX);
        playerModel.animator.SetFloat("AimingY", aimingY);
        #endregion
    }

    /// <summary>
    /// 从屏幕中心发射射线确认瞄准位置
    /// </summary>
    private void AimingTargetUpdate()
    {
        Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, playerController.maxRayDistance, playerController.raycastLayerMask) &&
            !hit.transform.CompareTag("Player"))
        {
            ////更新瞄准目标位置
            //playerController.AimTarget.position = hit.point;
            playerController.AimTarget.position = ray.origin + ray.direction * playerController.maxRayDistance;
        }
        else
        {
            playerController.AimTarget.position = ray.origin + ray.direction * playerController.maxRayDistance;
        }
    }

    public override void Exit()
    {
        base.Exit();
        playerModel.PlayStateAnimation("Rifle Idle Normal", layer: 1);
        playerModel.SetRootMotion(null);
        playerModel.SwitchHandConstraintState(PlayerStates.Idle); // 切换右手约束状态
        playerController.ExitAim();
    }
}
