using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 状态基类
/// </summary>
public abstract class StateBase
{
    /// <summary>
    /// 初始化
    /// </summary>
    /// <param name="owner">状态机宿主</param>
    public abstract void Init(IStateMachineOwner owner);
    public abstract void Enter();
    public abstract void Update();
    public abstract void LateUpdate();
    public abstract void FixedUpdate();
    public abstract void Exit();
    public abstract void Destory();

}
