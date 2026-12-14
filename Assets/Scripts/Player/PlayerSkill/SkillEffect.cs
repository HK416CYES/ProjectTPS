using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SkillEffect : MonoBehaviour
{
    public float DestoryTime = 1f; // 销毁时间
    private void Start()
    {
        // 在指定时间后销毁
        Destroy(gameObject, DestoryTime);
    }
}
