using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : SingleMonoBase<CameraController>
{
    [Tooltip("Cinemachine相机控制")] public CinemachineBrain cinemachineBrain;
    public float CurrentCinemachineBrainBlendTime
    {
        get => cinemachineBrain.m_DefaultBlend.m_Time;
        private set => cinemachineBrain.m_DefaultBlend.m_Time = value;
    }
    [Tooltip("正常视角相机")] public CinemachineFreeLook freeLookCamera;
    [Tooltip("瞄准视角相机")] public CinemachineVirtualCamera aimingCamera;
    [Tooltip("瞄准相机位置")] public Transform newAimingPosTrans;
    [Tooltip("瞄准相机灵敏度")] public float aimingCameraSensitivity = 6;
    [Tooltip("瞄准相机最大仰角")] public float aimingCameraMaxElevationAngle = -40;
    [Tooltip("瞄准相机最大俯角")] public float aimingCameraMaxDepressionAngle = 70;
    [Tooltip("技能视角相机")] public CinemachineVirtualCamera SkillCamera;
    [Tooltip("相机跟随目标组")] public CinemachineTargetGroup TargetGroup;
    [Tooltip("相机切换目标过渡时间")] public float CameraExcessiveTime;
    [Tooltip("屏幕振动源")] public CinemachineImpulseSource impulseSource;

    [HideInInspector] public float DefaultCinemachineBlendTime { get; private set; }

    private CinemachineInputProvider cinemachineInput; // Cinemachine输入系统控制器，用于改变XYAxis
    private InputActionReference XY_Action; // 输入系统鼠标控制配置文件，cinemachineInput中XYAxis的缓存

    protected override void Awake()
    {
        base.Awake();
        DefaultCinemachineBlendTime = CurrentCinemachineBrainBlendTime;
        cinemachineInput = GetComponentInChildren<CinemachineInputProvider>();
        XY_Action = cinemachineInput.XYAxis;
    }

    /// <summary>
    /// 切换相机目标
    /// </summary>
    /// <param name="newCharacterTransform">新目标</param>
    /// <returns></returns>
    public IEnumerator SwitchTarget(Transform newCharacterTransform)
    {
        int newindex = TargetGroup.m_Targets[0].target == null ? 0 : 1; // 新目标索引，0号元素为空则为0，反之则为1
        int oldindex = newindex == 0 ? 1 : 0; // 旧目标索引，与新目标索引相反

        TargetGroup.m_Targets[newindex].target = newCharacterTransform; // 设置新目标
        while (TargetGroup.m_Targets[newindex].weight != 1 || TargetGroup.m_Targets[oldindex].weight != 0)
        {
            // 平滑过渡权重
            TargetGroup.m_Targets[newindex].weight = Mathf.Lerp(Mathf.Abs(TargetGroup.m_Targets[newindex].weight),
                1, Time.deltaTime * CameraExcessiveTime);
            TargetGroup.m_Targets[oldindex].weight = Mathf.Lerp(Mathf.Abs(TargetGroup.m_Targets[oldindex].weight),
                0, Time.deltaTime * CameraExcessiveTime);
            yield return null;
        }

        if (TargetGroup.m_Targets[oldindex].target != null)
        {
            TargetGroup.RemoveMember(TargetGroup.m_Targets[oldindex].target.transform); // 删除旧目标
        }
    }

    public void SetCinemachineBrainBlendTime(float blendTime)
    {
        CurrentCinemachineBrainBlendTime = blendTime;
    }
    public void SetCinemachineBrainBlendTime(float blendTime, float delayTime)
    {
        StartCoroutine(DoSetCinemachineBrainBlendTime(blendTime, delayTime));
    }
    private IEnumerator DoSetCinemachineBrainBlendTime(float blendTime, float delayTime)
    {
        yield return new WaitForSecondsRealtime(delayTime);
        CurrentCinemachineBrainBlendTime = blendTime;
    }

    /// <summary>
    /// 返回欧拉角的有符号角度（-180~180）
    /// </summary>
    /// <param name="eulerAngles"></param>
    /// <returns></returns>
    public static Vector3 GetSingedAngle(Vector3 eulerAngles)
    {
        Vector3 unsingedAngle;
        unsingedAngle.x = eulerAngles.x > 180 ? eulerAngles.x - 360 : eulerAngles.x;
        unsingedAngle.y = eulerAngles.y > 180 ? eulerAngles.y - 360 : eulerAngles.y;
        unsingedAngle.z = eulerAngles.z > 180 ? eulerAngles.z - 360 : eulerAngles.z;
        return unsingedAngle;
    }

    /// <summary>
    /// 清空自由视角相机输入，防止移动相机
    /// </summary>
    public void ClearFreeCameraInput()
    {
        cinemachineInput.XYAxis = null;
    }

    /// <summary>
    /// 恢复自由相机输入
    /// </summary>
    public void RestoreFreeCameraInput()
    {
        cinemachineInput.XYAxis = XY_Action;
    }
    public void RestoreFreeCameraInput(float delayTime)
    {
        StartCoroutine(DoRestoreFreeCameraInput(delayTime));
    }
    private IEnumerator DoRestoreFreeCameraInput(float delayTime)
    {
        yield return new WaitForSecondsRealtime(delayTime);
        cinemachineInput.XYAxis = XY_Action;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        CurrentCinemachineBrainBlendTime = DefaultCinemachineBlendTime;
    }
}
