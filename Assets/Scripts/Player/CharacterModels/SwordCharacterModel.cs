using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations.Rigging;

/// <summary>
/// 玩家冷武器模型基类
/// </summary>
public class SwordCharacterModel : PlayerModelBase
{
    private ISkillOwner skillOwner; // 技能拥有者接口

    [SerializeField] private SwordController[] Swords; // 角色刀剑控制器数组

    #region 约束相关
    public Transform rightDefensePos;
    #endregion

    [Header("特殊技配置文件")] public SkillInfo SpecialSkillInfo;
    private GameObject specialSkillObject; // 技能特效物体

    public override void Init(ISkillOwner skillOwner, List<string> enemyTagList)
    {
        weaponType = CharacterWeaponType.Cold;

        this.skillOwner = skillOwner;
        for (int i = 0; i < Swords.Length; i++)
        {
            Swords[i].Init(enemyTagList, skillOwner.OnHit); // 初始化武器控制器，为每一把武器传入敌人标签列表和命中回调
        }
        SwitchState(PlayerStates.Idle);

        PlayStateAnimation("NullState", layer: 1);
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
            case PlayerStates.Attack:
                stateMachine.EnterState<PlayerAttackState>(reEnter);
                break;
            case PlayerStates.Escape:
                stateMachine.EnterState<PlayerEscapeState>(reEnter);
                break;
            case PlayerStates.Start:
                stateMachine.EnterState<PlayerStartState>(reEnter);
                break;
            case PlayerStates.Hurt:
                stateMachine.EnterState<PlayerHurtState>(reEnter);
                break;
            case PlayerStates.Defense:
                stateMachine.EnterState<PlayerDefenseState>(reEnter);
                break;
            case PlayerStates.Dodge:
                stateMachine.EnterState<PlayerDodgeState>(reEnter);
                break;
            case PlayerStates.SKillAttack:
                stateMachine.EnterState<PlayerSkillAttackState>(reEnter);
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
                break;
            case PlayerStates.Proned:
                break;
            case PlayerStates.Defense:
                handSwitchCoroutine = StartCoroutine(DoSwitchHandConstraintState(rightDefensePos, null));
                break;
            default:
                handSwitchCoroutine = StartCoroutine(DoSwitchHandConstraintState(rightIdlePos, leftIdlePos));
                break;
        }
    }

    #region 动画事件
    private void SpecialSkillStart()
    {
        PlayerController.Instance.SpawnSkillObject(SpecialSkillInfo.skillConfig.ReleaseData.SpawnObj, out specialSkillObject);
    }
    private void SpecialSkillStop()
    {
        if (specialSkillObject != null) Destroy(specialSkillObject);
    }

    private void StartSkillHit(int weaponIndex)
    {
        skillOwner?.StartSkillHit(weaponIndex);
        Swords[weaponIndex].StartSkillHit();
    }

    private void StopSkillHit(int weaponIndex)
    {
        skillOwner?.StopSkillHit(weaponIndex);
        Swords[weaponIndex].StopSkillHit();
    }

    private void SkillCanSwitch()
    {
        skillOwner?.SkillCanSwitch();
    }
    #endregion
}
