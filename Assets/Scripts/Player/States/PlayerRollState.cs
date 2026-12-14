using System.Collections;
using UnityEngine;

public class PlayerRollState : PlayerStateBase
{
    private bool isRotating = false; // 是否正在翻滚

    public override void Enter()
    {
        base.Enter();
        SetRightHandConstraintWeight(0); // 关闭右手瞄准约束
        #region 判断玩家输入方向
        if (playerController.moveInput.magnitude != 0)
        {
            Vector3 inputDir = new(playerController.moveInput.x, 0, playerController.moveInput.y);
            MonoManager.Instance.StartCoroutine(DoRotate(inputDir));
        }
        else
        {
            playerModel.PlayStateAnimation("Roll");
            playerModel.SetRootMotion(OnRootMotion);
        }
        #endregion

    }

    private IEnumerator DoRotate(Vector3 inputDir)
    {
        isRotating = true;
        playerModel.PlayStateAnimation("Roll");
        playerModel.SetRootMotion(OnRootMotion);

        //获取相机旋转值y
        float y = Camera.main.transform.rotation.eulerAngles.y;
        //使四元数与向量相乘：表示让这个向量按照这个四元数所表达的角度进行旋转后得到的新的向量
        Vector3 targetDirt = Quaternion.Euler(0, y, 0) * inputDir;
        Quaternion targetRotation = Quaternion.LookRotation(targetDirt);
        float rate = 0;
        while (rate < 1)
        {
            rate += Time.deltaTime * 5; // 10倍速旋转
            playerModel.transform.rotation = Quaternion.Slerp(playerModel.transform.rotation, targetRotation, rate);
            yield return null;
        }

        isRotating = false;
    }

    public override void Update()
    {
        base.Update();
        if (isRotating) return;

        #region 翻滚结束检测
        if (CheckAnimatorStateName("Roll", out float animatonTime) && animatonTime >= 0.75f)
        {
            if (playerController.isCrouched)
            {
                playerModel.SwitchState(PlayerStates.Crouched);
                return;
            }
            if (playerController.moveInput.magnitude == 0)
            {
                playerModel.SwitchState(PlayerStates.Idle);
                return;
            }
            else
            {
                playerModel.SwitchState(PlayerStates.Move);
                return;
            }
        }
        #endregion
    }

    public override void Exit()
    {
        base.Exit();
        SetRightHandConstraintWeight(1); // 恢复右手瞄准约束
        playerModel.SetRootMotion(null);
        playerController.rollCDTimer = Time.time;
    }
}
