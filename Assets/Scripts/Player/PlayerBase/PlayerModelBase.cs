using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Animations.Rigging;

public enum CharacterWeaponType
{
    Cold,
    Hot
}

/// <summary>
/// 玩家模型基类
/// </summary>
public class PlayerModelBase : ModelBase, IStateMachineOwner
{
    [Header("角色武器类型")] public CharacterWeaponType weaponType; // 角色类型

    [HideInInspector] public CharacterController cc;

    public PlayerStates currentPlayerState; // 当前状态
    protected RigBuilder rigBuilder; // 约束构建器

    #region 水平速度相关
    [Tooltip("走路与跑步的过度时间")] public float Walk2RunTransitionSpeed = 5;
    [Tooltip("初始悬空状态移动速度")] public float InitHoverMoveSpeed;
    public float HoverMoveSpeed; // 实际悬空状态移动速度
    [HideInInspector] public Vector3 horizontalVelocity; // 水平速度
    #endregion

    #region 约束相关
    protected Coroutine handSwitchCoroutine; // 用于控制手部约束权重的协程

    public TwoBoneIKConstraint rightHandConstraint; // 正常状态下右手约束

    public GameObject rightTarget; // 右手目标物体
    public Transform rightIdlePos; // 右手目标默认位置
    public Transform rightCrouchedPos; // 右手目标蹲下位置

    public GameObject leftTarget; // 左手目标物体
    public Transform leftIdlePos; // 左手目标默认位置
    public Transform leftCrouchedPos; // 左手目标蹲下位置
    #endregion

    protected override void Awake()
    {
        base.Awake();
        cc = GetComponent<CharacterController>();
        HoverMoveSpeed = InitHoverMoveSpeed;
        rigBuilder = GetComponent<RigBuilder>();
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.rigidbody == null || hit.rigidbody.isKinematic) return;

        hit.rigidbody.AddForceAtPosition(hit.moveDirection * 10, hit.point);
    }

    /// <summary>
    /// 延时销毁角色
    /// </summary>
    public void DestoryCharacter(float delayTime)
    {
        Invoke(nameof(DoDestroy), delayTime);
    }
    private void DoDestroy()
    {
        PlayerController pc = PlayerController.Instance;
        int newIndex = pc.CurrentCharacterIndex - 1 < 0 ? pc.PlayerCharacters.Length - 1 : pc.CurrentCharacterIndex - 1; // 上一个角色的索引
        pc.canCharacterInstantiateDict[pc.PlayerCharacters[newIndex]] = true; // 上一个角色可以再实例化
        stateMachine.ExitFinalState();
        Destroy(gameObject);
    }

    /// <summary>
    /// 切换双手位置的协程，由子类调用
    /// </summary>
    /// <param name="rightFinalTrans">右手最终位置</param>
    /// <param name="leftFinalTrans">左手最终位置</param>
    /// <param name="durationTime">切换所需时间</param>
    /// <returns></returns>
    protected IEnumerator DoSwitchHandConstraintState(Transform rightFinalTrans, Transform leftFinalTrans, float durationTime = 2)
    {
        bool DoRight = rightFinalTrans ? true : false;
        bool DoLeft = leftFinalTrans ? true : false;
        if (!DoRight && !DoLeft) yield break; // 如果左右手目标位置都为空则直接退出

        Transform rightStartTrans = rightTarget.transform;
        Transform leftStartTrans = leftTarget.transform;
        float timer = 0;

        while (timer < durationTime)
        {
            timer += Time.deltaTime;
            float t = timer / durationTime;

            if (DoRight)
            {
                rightTarget.transform.SetPositionAndRotation(
                    Vector3.Lerp(rightStartTrans.position, rightFinalTrans.position, t),
                    Quaternion.Slerp(rightStartTrans.rotation, rightFinalTrans.rotation, t));
            }
            if (DoLeft)
            {
                leftTarget.transform.SetPositionAndRotation(
                    Vector3.Lerp(leftStartTrans.position, leftFinalTrans.position, t),
                    Quaternion.Slerp(leftStartTrans.rotation, leftFinalTrans.rotation, t));
            }
            yield return null;
        }

        // 确保最终状态精确
        if (DoRight) rightTarget.transform.SetPositionAndRotation(rightFinalTrans.position, rightFinalTrans.rotation);
        if (DoLeft) leftTarget.transform.SetPositionAndRotation(leftFinalTrans.position, leftFinalTrans.rotation);
    }

    public void StopStateMachine()
    {
        stateMachine.Stop();
    }

    #region 由子类重写
    /// <summary>
    /// 切换右手锚点位置
    /// </summary>
    public virtual void SwitchHandConstraintState(PlayerStates playerStates)
    {
        Debug.LogError("未实现该方法！");
    }
    #endregion
}
