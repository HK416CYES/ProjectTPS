using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossModel : ModelBase
{
    private BossStates currentBossState;
    private ISkillOwner skillOwner; // 技能拥有者接口
    [SerializeField] private SwordController Sword; // 角色刀剑控制器数组
    [Tooltip("重力")] public float gravity;

    public override void Init(ISkillOwner skillOwner, List<string> enemyTagList)
    {
        this.skillOwner = skillOwner;
        Sword.Init(enemyTagList, skillOwner.OnHit); // 初始化武器控制器，为每一把武器传入敌人标签列表和命中回调
        SwitchState(BossStates.Idle);

        //PlayStateAnimation("NullState", layer: 1);
    }

    public override void SwitchState(BossStates state, bool reEnter = false)
    {
        switch (state)
        {
            case BossStates.Idle:
                stateMachine.EnterState<BossIdleState>(reEnter);
                break;
            case BossStates.Hurt:
                stateMachine.EnterState<BossHurtState>(reEnter);
                break;
            case BossStates.Attack:
                stateMachine.EnterState<BossAttackState>(reEnter);
                break;
            case BossStates.Move:
                stateMachine.EnterState<BossMoveState>(reEnter);
                break;
            default:
                Debug.Log($"没有该状态：{state}！");
                break;
        }
        currentBossState = state;
    }

    protected override void OnAnimatorMove()
    {
        base.OnAnimatorMove();
        BossController boss = (BossController)skillOwner;
        boss.navMeshAgent.nextPosition = boss.transform.position; // 防止根运动与导航冲突
    }

    #region 动画事件
    //private void FootStep()
    //{
    //    //skillOwner.OnFootStep();
    //    footStepAudioSource.Stop();
    //    AudioClipConfig audioClipConfig = footAudioConfig.GetRandomClip();
    //    footStepAudioSource.PlayOneShot(audioClipConfig.audioClip, audioClipConfig.audioVolume);
    //}

    private void StartSkillHit(int weaponIndex)
    {
        skillOwner?.StartSkillHit(weaponIndex);
        Sword.StartSkillHit();
    }

    private void StopSkillHit(int weaponIndex)
    {
        skillOwner?.StopSkillHit(weaponIndex);
        Sword.StopSkillHit();
    }

    private void SkillCanSwitch()
    {
        skillOwner?.SkillCanSwitch();
    }
    #endregion
}
