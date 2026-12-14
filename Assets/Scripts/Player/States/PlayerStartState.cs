using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerStartState : PlayerStateBase
{
    private enum StartChildState
    {
        Run,
        RunStop
    }
    private StartChildState childState;
    private StartChildState ChildState
    {
        get => childState;
        set
        {
            switch (value)
            {
                case StartChildState.Run:
                    playerModel.PlayStateAnimation("Move");
                    playerModel.animator.SetFloat("MoveValue", 2);
                    break;
                case StartChildState.RunStop:
                    playerModel.PlayStateAnimation("RunStop");
                    break;
                default:
                    break;
            }
            childState = value;
        }
    }

    private float delayTime = 0.25f; // ÑÓ³Ù»Ö¸´Íæ¼Ò¿ØÖÆ
    private float timer = 0;


    public override void Enter()
    {
        base.Enter();
        playerController.IsCharacterStarting = true;
        ChildState = StartChildState.Run;
        playerModel.SetRootMotion(OnRootMotion);
        timer = Time.time;
    }

    override public void Update()
    {
        base.Update();

        switch (ChildState)
        {
            case StartChildState.Run:
                OnRunUpdate();
                break;
            case StartChildState.RunStop:
                OnRunStopUpdate();
                break;
            default:
                break;
        }
    }

    private void OnRunUpdate()
    {
        if (Time.time - timer > delayTime)
        {
            if (playerController.moveInput.magnitude == 0)
            {
                ChildState = StartChildState.RunStop;
            }
            else
            {
                playerModel.SwitchState(PlayerStates.Move);
            }
            timer = 0;
        }
    }

    private void OnRunStopUpdate()
    {
        #region ¼ì²âRunStopÊÇ·ñ²¥·ÅÍê±Ï
        if (CheckAnimatorStateName("RunStop", out float animationTime))
        {
            if (animationTime >= 0.85f)
            {
                playerModel.SwitchState(PlayerStates.Idle);
                playerController.IsCharacterStarting = false;
            }
        }
        #endregion
    }

    public override void Exit()
    {
        base.Exit();
        playerModel.SetRootMotion(null);
    }
}
