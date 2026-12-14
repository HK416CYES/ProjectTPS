using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 单例模式限定器
/// </summary>
public class SingleMonoBase<T> : MonoBehaviour where T : SingleMonoBase<T>
{
    public static T Instance;

    protected virtual void Awake()
    {
        if (Instance == null)
        {
            Instance = (T)this;
        }
        else
        {
            Debug.LogError($"{typeof(T).Name}已经存在！");
            Destroy(gameObject);
        }
    }

    protected virtual void OnDestroy()
    {
        Instance = null;
    }
}
