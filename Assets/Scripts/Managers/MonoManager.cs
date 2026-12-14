using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MonoManager : SingleMonoBase<MonoManager>
{
    private Action updateActions;
    private Action lateUpdateActions;
    private Action fixedUpdateActions;

    public void AddUpdateAction(Action task)
    {
        updateActions += task;
    }
    public void RemoveUpdateAction(Action task)
    {
        updateActions -= task;
    }

    public void AddLateUpdateAction(Action task)
    {
        lateUpdateActions += task;
    }
    public void RemoveLateUpdateAction(Action task)
    {
        lateUpdateActions -= task;
    }

    public void AddFixedUpdateAction(Action task)
    {
        fixedUpdateActions += task;
    }
    public void RemoveFixedUpdateAction(Action task)
    {
        fixedUpdateActions -= task;
    }

    // Update is called once per frame
    void Update()
    {
        updateActions?.Invoke();
    }
    private void LateUpdate()
    {
        lateUpdateActions?.Invoke();
    }
    private void FixedUpdate()
    {
        fixedUpdateActions?.Invoke();
    }
}
