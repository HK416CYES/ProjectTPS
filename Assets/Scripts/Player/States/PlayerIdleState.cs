using UnityEngine;

public class PlayerIdleState : PlayerStateBase
{
    public override void Enter()
    {
        base.Enter();
        playerModel.PlayStateAnimation("Idle", 0.45f);
        playerModel.SetRootMotion(OnRootMotion);
    }

    public override void Update()
    {
        base.Update();

        #region Ãé×¼»òÉÁ±Ü¼ì²â
        if (playerController.AimOrDodge)
        {
            switch (playerModel.weaponType)
            {
                case CharacterWeaponType.Cold:
                    playerModel.SwitchState(PlayerStates.Dodge);
                    break;
                case CharacterWeaponType.Hot:
                    playerModel.SwitchState(PlayerStates.Aiming);
                    break;
            }
            return;
        }
        #endregion

        #region ·ÀÓù¼ì²â
        if (playerController.isDefenseing && playerModel.weaponType == CharacterWeaponType.Cold)
        {
            playerModel.SwitchState(PlayerStates.Defense);
        }
        #endregion

        #region ¼¼ÄÜ¼ì²â
        if (playerController.isSpecialSkillAttack)
        {
            if (playerController.CheckAndEnterSkillState()) return;
        }
        #endregion

        #region ¿ª»ð¼ì²â
        if (playerController.isSwordAttacking)
        {
            playerModel.SwitchState(PlayerStates.Attack);
            return;
        }
        #endregion

        #region ½ÇÉ«ÇÐ»»¼ì²â
        if (playerController.switchCharacter)
        {
            playerModel.SwitchState(PlayerStates.Escape);
            return;
        }
        #endregion

        #region ÒÆ¶¯¼ì²â
        if (playerController.moveInput.magnitude != 0)
        {
            playerModel.SwitchState(PlayerStates.Move);
            return;
        }
        #endregion

        #region ÌøÔ¾¼ì²â
        if (playerController.isJumping)
        {
            playerModel.HoverMoveSpeed = 0;
            playerModel.SwitchState(PlayerStates.Jump);
            return;
        }
        #endregion

        #region ÏÂ¶×¼ì²â
        if (playerController.isCrouched)
        {
            playerModel.SwitchState(PlayerStates.Crouched);
            return;
        }
        #endregion

        #region Å¿ÏÂ¼ì²â
        if (playerController.isProned)
        {
            playerModel.SwitchState(PlayerStates.Proned);
            return;
        }
        #endregion

        #region ·­¹ö¼ì²â
        if (playerController.isRolling)
        {
            playerModel.SwitchState(PlayerStates.Roll);
        }
        #endregion
    }

    public override void Exit()
    {
        base.Exit();
        playerModel.SetRootMotion(null);
    }

}
