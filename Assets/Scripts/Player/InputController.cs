using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class PlayerController
{
    private MyInputSystem input; // 输入系统
    [HideInInspector] public Vector2 moveInput; // 移动输入
    [HideInInspector] public Vector2 lookInput; // 鼠标输入
    [HideInInspector] public bool isSwordAttacking; // 冲刺输入
    [HideInInspector] public bool isSprint; // 冲刺输入
    [HideInInspector] public bool isRolling; // 翻滚输入
    [HideInInspector] public bool switchCharacter; // 角色切换输入
    [HideInInspector] public bool AimOrDodge; // 瞄准或闪避输入
    [HideInInspector] public bool isDefenseing; // 防御输入
    [HideInInspector] public bool isSpecialSkillAttack; // 特殊技释放输入
    [HideInInspector] public bool isJumping = false; // 当前是否在跳跃中
    [HideInInspector] public bool isCrouched = false; // 当前下蹲状态
    [HideInInspector] public bool isProned = false; // 当前趴下状态

    /// <summary>
    /// 输入系统每帧更新
    /// </summary>
    private void InputUpdate()
    {
        moveInput = input.Player.Move.ReadValue<Vector2>().normalized;
        lookInput = input.Player.Look.ReadValue<Vector2>();
        isSprint = input.Player.IsSprint.IsPressed();
        isDefenseing = input.Player.Defense.IsPressed();
        isSpecialSkillAttack = input.Player.SpecialAttack.IsPressed();
        switch (CurrentPlayerModel.weaponType)
        {
            case CharacterWeaponType.Cold:
                ColdInputUpdate();
                break;
            case CharacterWeaponType.Hot:
                HotInputUpdate();
                break;
            default:
                break;
        }

        if (input.Player.SwitchCharacter.IsPressed())
        {
            if (canCharacterInstantiateDict[PlayerCharacters[(CurrentCharacterIndex + 1) % PlayerCharacters.Length]])
            {
                // 如果下一个角色可以实例化，则允许切换角色
                switchCharacter = true;
            }
            else
            {
                switchCharacter = false;
            }
        }
        else switchCharacter = false;

        if (Time.time - rollCDTimer > rollCD) isRolling = input.Player.IsRolling.IsPressed();
        else isRolling = false; // 如果在冷却时间内，禁止翻滚

        input.Player.IsCrouching.performed += (context) => isCrouched = !isCrouched;
        input.Player.IsProneing.performed += (context) => isProned = !isProned;
        input.Player.IsJumping.performed += (context) =>
        {
            if (isCrouched) isCrouched = !isCrouched;
            else if (isProned) isProned = !isProned;
            else if (CurrentPlayerModel.cc.isGrounded) isJumping = !isJumping; // 只有在地面上才能跳跃
        };
    }
    /// <summary>
    /// 冷兵器输入更新
    /// </summary>
    private void ColdInputUpdate()
    {
        isSwordAttacking = input.Player.Fire.IsPressed();

        if (Time.time - dodgeAndSprintCDTimer > DodgeAndSprintCDTime) AimOrDodge = input.Player.AimOrDodge.IsPressed();
        else AimOrDodge = false;
    }
    /// <summary>
    /// 热兵器输入更新
    /// </summary>
    private void HotInputUpdate()
    {
        AimOrDodge = input.Player.AimOrDodge.IsPressed();
        if (input.Player.Fire.IsPressed())
        {
            //TODO:开火
        }
    }

    private void OnEnable()
    {
        input.Enable();
    }
    private void OnDisable()
    {
        input.Disable();
    }
}
