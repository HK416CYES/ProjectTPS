using UnityEngine;

public class PlayerJumpState : PlayerStateBase
{
    public override void Enter()
    {
        base.Enter();
        SetRightHandConstraintWeight(0); // ?????????????
        playerModel.PlayStateAnimation("Jump");
        playerModel.SetRootMotion(OnRootMotion);
    }

    public override void Update()
    {
        base.Update();

        if (CheckAnimatorStateName("Jump", out float animationTime) && animationTime >= 0.8f)
        {
            playerModel.SwitchState(PlayerStates.Hover);
            return;
        }
        AirControl();
    }

    public override void Exit()
    {
        base.Exit();
        playerModel.SetRootMotion(null);
        playerController.isJumping = false;
    }

    private void AirControl()
    {
        Vector3 motion = Vector3.zero;
        if (playerController.moveInput.magnitude != 0)
        {
            Vector3 input = new(playerController.moveInput.x, 0, playerController.moveInput.y);
            Vector3 dir = Camera.main.transform.TransformDirection(input);
            motion.x = playerModel.HoverMoveSpeed * Time.deltaTime * dir.x;
            motion.z = playerModel.HoverMoveSpeed * Time.deltaTime * dir.z;

            PlayerRotateControlUpdate();
        }

        playerModel.cc.Move(motion);
    }

    protected override void OnRootMotion(Vector3 detlaPos, Quaternion detlaQuaternion)
    {
        detlaPos.y += playerController.gravity * Time.deltaTime;
        detlaPos.y += Mathf.Sqrt(-2 * playerController.jumpHeight * playerController.gravity * Time.deltaTime);
        playerModel.cc.Move(detlaPos);
    }
}
