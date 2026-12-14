using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class BossController : CharacterControlBase, ISkillOwner
{
    [HideInInspector] public CharacterController characterController;

    [HideInInspector] public NavMeshAgent navMeshAgent;
    public PlayerModelBase TargetPlayer => PlayerController.Instance.CurrentPlayerModel;
    [Tooltip("触发追踪的距离")] public float TriggerRange;
    [Tooltip("停止追踪的距离")] public float TrackRange;
    public float StandAttackRange;
    public float RunRange;
    public float FastRunSpeed;

    private void Start()
    {
        navMeshAgent = GetComponent<NavMeshAgent>();
        characterController = GetComponent<CharacterController>();
        currentModel.Init(this, enemyTagList); // 初始化Boss模型
    }

    /// <summary>
    /// Boss受伤方法
    /// </summary>
    public override bool Hurt(Skill_HitData hitData, ISkillOwner hurtSource)
    {
        base.Hurt(hitData, hurtSource);
        currentModel.SwitchState(BossStates.Hurt, true);
        Debug.Log("Boss Hurt");
        return true;
    }
}
