using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossStateBase : StateBase
{
    protected BossController bossController;
    protected BossModel bossModel;

    public override void Init(IStateMachineOwner owner)
    {
        bossModel = owner as BossModel;
        bossController = bossModel.gameObject.GetComponentInParent<BossController>();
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
        detlaPos.y = bossModel.gravity * Time.deltaTime;
        bossController.characterController.Move(detlaPos);
    }

    #region 动画检测
    /// <summary>
    /// 检查当前是否在播放该动画
    /// </summary>
    /// <param name="stateName">动画名</param>
    /// <returns></returns>
    protected virtual bool CheckAnimatorStateName(string stateName)
    {
        //出于动画过度阶段的考虑，优先判断下一个状态
        AnimatorStateInfo nextInfo = bossModel.animator.GetNextAnimatorStateInfo(0);
        if (nextInfo.IsName(stateName))
        {
            return true;
        }

        AnimatorStateInfo currentInfo = bossModel.animator.GetCurrentAnimatorStateInfo(0);
        return currentInfo.IsName(stateName);
    }
    /// <summary>
    /// 检查当前是否在播放该动画，并返回播放进度
    /// </summary>
    /// <param name="stateName">动画名</param>
    /// <param name="normalizedTime">播放进度</param>
    /// <returns></returns>
    protected virtual bool CheckAnimatorStateName(string stateName, out float normalizedTime)
    {
        //出于动画过度阶段的考虑，优先判断下一个状态
        AnimatorStateInfo nextInfo = bossModel.animator.GetNextAnimatorStateInfo(0);
        if (nextInfo.IsName(stateName))
        {
            normalizedTime = nextInfo.normalizedTime;
            return true;
        }

        AnimatorStateInfo currentInfo = bossModel.animator.GetCurrentAnimatorStateInfo(0);
        normalizedTime = currentInfo.normalizedTime;
        return currentInfo.IsName(stateName);
    }
    #endregion
}
