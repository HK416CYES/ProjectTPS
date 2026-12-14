using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 宿主接口
/// </summary>
public interface IStateMachineOwner { }

/// <summary>
/// 状态机
/// </summary>
public class StateMachine
{
    private StateBase currentState; // 当前状态
    public StateBase CurrentState { get => currentState; }
    private IStateMachineOwner owner; // 当前宿主 
    private Dictionary<Type, StateBase> stateDict = new(); // 状态机字典

    public StateMachine(IStateMachineOwner owner)
    {
        this.owner = owner;
    }

    /// <summary>
    /// 进入状态
    /// </summary>
    /// <typeparam name="T">状态类</typeparam>
    public void EnterState<T>(bool reEnter) where T : StateBase, new()
    {
        if (currentState != null && currentState.GetType() == typeof(T) && !reEnter) return; // 防止重复进入新状态
        if (currentState != null) currentState.Exit(); // 退出旧状态
        currentState = LoadState<T>();
        currentState.Enter();
    }

    /// <summary>
    /// 从字典中加载状态
    /// </summary>
    /// <typeparam name="T">状态类</typeparam>
    /// <returns>状态实例</returns>
    private StateBase LoadState<T>() where T : StateBase, new()
    {
        Type stateType = typeof(T);
        //字典中没有状态则创建出新状态加入字典
        if (!stateDict.TryGetValue(stateType, out StateBase state))
        {
            state = new T();
            state.Init(owner);
            stateDict.Add(stateType, state);
        }
        return state;
    }

    /// <summary>
    /// 停止状态机
    /// </summary>
    public void Stop()
    {
        foreach (var state in stateDict.Values)
        {
            state.Destory();
        }
        stateDict.Clear();
    }

    public void ExitFinalState()
    {
        if (currentState != null) currentState.Exit();
    }

}
