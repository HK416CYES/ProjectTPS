using System.Collections;
using System.Collections.Generic;
using Unity.IO.LowLevel.Unsafe;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// 玩家状态的基类
/// </summary>
public class PlayerStateBase : StateBase
{
    //当前的角色控制器与模型
    protected PlayerController playerController;
    protected PlayerModelBase playerModel;

    private float rightHandConstraintWeightResetSpeed = 1; // 右手瞄准约束恢复速度
    private Coroutine rightHandConstraintCoroutine; // 用于控制右手约束权重的协程

    public override void Init(IStateMachineOwner owner)
    {
        playerController = PlayerController.Instance;
        playerModel = owner as PlayerModelBase;
    }

    public override void Enter()
    {
        MonoManager.Instance.AddUpdateAction(Update);
        MonoManager.Instance.AddLateUpdateAction(LateUpdate);
        MonoManager.Instance.AddFixedUpdateAction(FixedUpdate);
    }

    public override void Destory() { }


    public override void Exit()
    {
        MonoManager.Instance.RemoveUpdateAction(Update);
        MonoManager.Instance.RemoveLateUpdateAction(LateUpdate);
        MonoManager.Instance.RemoveFixedUpdateAction(FixedUpdate);
    }

    public override void Update() { }

    public override void LateUpdate() { }

    public override void FixedUpdate() { }

    protected virtual void OnRootMotion(Vector3 detlaPos, Quaternion detlaQuaternion)
    {
        detlaPos.y += playerController.gravity * Time.deltaTime;
        playerModel.cc.Move(detlaPos);
    }

    protected virtual void PlayerRotateControlUpdate()
    {
        //计算本地空间移动方向与模型正前方之间的夹角
        float rad = Mathf.Atan2(playerController.localMovement.x, playerController.localMovement.z);
        //旋转到移动方向
        playerModel.transform.Rotate(0, rad * playerController.rotationSpeed * Time.deltaTime, 0);
    }

    #region 动画检测
    /// <summary>
    /// 检查当前是否在播放该动画
    /// </summary>
    /// <param name="stateName">动画名</param>
    /// <returns></returns>
    protected virtual bool CheckAnimatorStateName(string stateName, int layer = 0)
    {
        //出于动画过度阶段的考虑，优先判断下一个状态
        AnimatorStateInfo nextInfo = playerModel.animator.GetNextAnimatorStateInfo(layer);
        if (nextInfo.IsName(stateName))
        {
            return true;
        }

        AnimatorStateInfo currentInfo = playerModel.animator.GetCurrentAnimatorStateInfo(layer);
        return currentInfo.IsName(stateName);
    }
    /// <summary>
    /// 检查当前是否在播放该动画，并返回播放进度
    /// </summary>
    /// <param name="stateName">动画名</param>
    /// <param name="normalizedTime">播放进度</param>
    /// <returns></returns>
    protected virtual bool CheckAnimatorStateName(string stateName, out float normalizedTime, int layer = 0)
    {
        //出于动画过度阶段的考虑，优先判断下一个状态
        AnimatorStateInfo nextInfo = playerModel.animator.GetNextAnimatorStateInfo(layer);
        if (nextInfo.IsName(stateName))
        {
            normalizedTime = nextInfo.normalizedTime;
            return true;
        }

        AnimatorStateInfo currentInfo = playerModel.animator.GetCurrentAnimatorStateInfo(layer);
        normalizedTime = currentInfo.normalizedTime;
        return currentInfo.IsName(stateName);
    }
    #endregion

    #region 右手约束控制
    /// <summary>
    /// 匀速设置右手约束的协程
    /// </summary>
    /// <param name="value"></param>
    protected void SetRightHandConstraintWeight(float value = 1)
    {
        if (rightHandConstraintCoroutine != null)
        {
            MonoManager.Instance.StopCoroutine(rightHandConstraintCoroutine); // 停止之前的协程
        }
        rightHandConstraintCoroutine = MonoManager.Instance.StartCoroutine(DoSetRightHandConstraintWeight(value));
    }
    /// <summary>
    /// 匀速设置右手约束权重的协程
    /// </summary>
    /// <returns></returns>
    private IEnumerator DoSetRightHandConstraintWeight(float value)
    {
        while (playerModel.rightHandConstraint.weight != value)
        {
            playerModel.rightHandConstraint.weight = Mathf.MoveTowards(
                playerModel.rightHandConstraint.weight, value, rightHandConstraintWeightResetSpeed * Time.deltaTime);
            yield return null;
        }
    }
    #endregion

}
