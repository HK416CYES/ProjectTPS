using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

public partial class PlayerController : CharacterControlBase, ISkillOwner, IHurt
{
    public static PlayerController Instance; // 单例模式

    #region 角色切换相关
    [Header("角色预制体")] public GameObject[] PlayerCharacters;
    // 角色预制体是否可以实例化的字典，防止多次切换角色时场景中存在多个相同角色
    [HideInInspector] public Dictionary<GameObject, bool> canCharacterInstantiateDict = new();
    public float NewCharacterHorizontalOffset; // 新角色生成的水平偏移
    public float NewCharacterVerticalOffset; // 新角色生成的垂直偏移
    private int currentCharacterIndex = 0; // 当前角色索引
    public int CurrentCharacterIndex
    {
        get => currentCharacterIndex;
        set
        {
            //防止索引越界
            if (value >= PlayerCharacters.Length) currentCharacterIndex = 0;
            else currentCharacterIndex = value;
        }
    }

    private Coroutine switchCameraTarget;
    [HideInInspector] public bool IsCharacterStarting = false; // 角色是否处于Start状态，防止切换角色后进入Move状态重复播放动画
    #endregion

    public PlayerModelBase CurrentPlayerModel { get => (PlayerModelBase)currentModel; set => currentModel = value; }
    private Transform cameraTransform; // 摄像机变换引用

    #region 物理相关
    [Header("物理参数")]
    public float gravity = -15;
    public float groundCheckDistance = 0.2f;
    public LayerMask groundLayer;
    [Tooltip("空气阻力")] public float airResistance;
    #endregion

    #region 瞄准相关
    [Tooltip("瞄准目标")] public Transform AimTarget;
    [Tooltip("射线检测最大距离")] public float maxRayDistance = 1000f; // 射线检测最大距离
    [Tooltip("射线检测层级")] public LayerMask raycastLayerMask = ~0; // 射线检测层级
    private Coroutine setAimConstraintCoroutine; // 设置瞄准约束的协程
    #endregion

    [Tooltip("翻滚CD时间")] public float rollCD; // 翻滚冷却时间
    [HideInInspector] public float rollCDTimer = -5; // 翻滚冷却计时器

    [Tooltip("闪避与突刺冷却时间")] public float DodgeAndSprintCDTime;
    [HideInInspector] public float dodgeAndSprintCDTimer = -5;

    [Tooltip("格挡反击最长等待时间")] public float waitCounterattackTime;
    [Tooltip("格挡弹反攻击")] public SkillConfig counterattackConfig;
    [Tooltip("最大格挡次数")] public int maxDefenseCount;

    [Tooltip("转向速度")] public float rotationSpeed = 300;
    [Tooltip("攻击时转向速度")] public float attackRotationSpeed = 500;
    [Tooltip("Z轴倾斜速度")] public float ZRotationSpeed = 20;
    [Tooltip("跑步转向时最大Z轴倾斜角")] public float maxZEulerAngleForRun = 15;
    [Tooltip("走路转向时最大Z轴倾斜角")] public float maxZEulerAngleForWalk = 7;
    [Tooltip("跳跃高度")] public float jumpHeight = 1;
    [Tooltip("悬空状态判定高度")] public float fallHeight = 0.5f; // 悬空高度
    [HideInInspector] public Vector3 localMovement; // 本地空间移动向量
    [HideInInspector] public Vector3 worldMovement; // 世界空间移动向量

    [HideInInspector] public TargetTrackController targetTrackController;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Debug.LogError($"{typeof(PlayerController).Name}已经存在！");
            Destroy(gameObject);
        }
        input = new MyInputSystem();
        for (int i = 0; i < PlayerCharacters.Length; i++)
        {
            canCharacterInstantiateDict.Add(PlayerCharacters[i], true); // 默认所有角色都可以实例化
        }
        targetTrackController = GetComponent<TargetTrackController>();
    }

    private void Start()
    {
        raycastLayerMask = ~LayerMask.GetMask("Player", "StampedePrevention"); // 默认不检测玩家层
        Cursor.lockState = CursorLockMode.Locked;
        cameraTransform = Camera.main.transform;
        CurrentPlayerModel.Init(this, enemyTagList); // 初始化玩家模型
        if (CurrentPlayerModel.weaponType == CharacterWeaponType.Hot) ExitAim();
    }

    private void Update()
    {
        InputUpdate();
        MoveTowardsUpdate();
    }

    /// <summary>
    /// 移动方向每帧更新
    /// </summary>
    private void MoveTowardsUpdate()
    {
        Vector3 cameraForwardProjection = new Vector3(
            cameraTransform.forward.x, 0, cameraTransform.forward.z).normalized; // 摄像机前方在水平面上的投影
        worldMovement = cameraForwardProjection * moveInput.y +
            cameraTransform.right * moveInput.x; // 世界空间移动向量
        localMovement = CurrentPlayerModel.transform.InverseTransformVector(worldMovement); // 本地空间移动向量
    }

    #region 瞄准相关
    /// <summary>
    /// 进入瞄准状态时调用
    /// </summary>
    public void EnterAim()
    {
        CameraController cc = CameraController.Instance;
        GunCharacterModel model = (GunCharacterModel)CurrentPlayerModel;

        //同步瞄准相机与自由相机的角度
        model.aimingCameraRevolutionTrans.eulerAngles = new Vector3(cc.freeLookCamera.m_YAxis.Value * 44.076f + (-17.24f),
            model.aimingCameraRevolutionTrans.eulerAngles.y,
            model.aimingCameraRevolutionTrans.eulerAngles.z);

        //设置相机优先级，使瞄准相机生效
        cc.freeLookCamera.Priority = 0;
        cc.aimingCamera.Priority = 100;
        //启动瞄准约束
        if (setAimConstraintCoroutine != null) StopCoroutine(setAimConstraintCoroutine);
        setAimConstraintCoroutine = StartCoroutine(SetAimConstraint(1));
    }
    /// <summary>
    /// 退出瞄准状态时调用
    /// </summary>
    public void ExitAim()
    {
        CameraController cc = CameraController.Instance;
        GunCharacterModel model = (GunCharacterModel)CurrentPlayerModel;

        //同步自由相机与瞄准相机的角度
        if (CameraController.GetSingedAngle(model.aimingCameraRevolutionTrans.eulerAngles).x < -17.24f)
        {
            cc.freeLookCamera.m_YAxis.Value = 0;
        }
        else if (CameraController.GetSingedAngle(model.aimingCameraRevolutionTrans.eulerAngles).x > 26.836f)
        {
            cc.freeLookCamera.m_YAxis.Value = 1;
        }
        else
        {
            cc.freeLookCamera.m_YAxis.Value =
                (CameraController.GetSingedAngle(model.aimingCameraRevolutionTrans.eulerAngles).x
                - (-17.24f)) / 44.076f;
        }
        cc.freeLookCamera.m_XAxis.Value =
            cc.aimingCamera.transform.eulerAngles.y;

        //设置相机优先级，使自由相机生效
        cc.freeLookCamera.Priority = 100;
        cc.aimingCamera.Priority = 0;
        cc.ClearFreeCameraInput(); // 清除自由相机输入，防止切换后相机跳动
        cc.RestoreFreeCameraInput(cc.DefaultCinemachineBlendTime); // 恢复自由相机输入
        //关闭瞄准约束
        if (setAimConstraintCoroutine != null) StopCoroutine(setAimConstraintCoroutine);
        setAimConstraintCoroutine = StartCoroutine(SetAimConstraint(0));
    }
    private IEnumerator SetAimConstraint(float finalWeight, float durationTime = 0.4f)
    {
        if (CurrentPlayerModel is GunCharacterModel modelOfGun)
        {
            float startRightHandWeight = modelOfGun.rightHandAimConstraint.weight;
            float startBodyWeight = modelOfGun.bodyAimConstraint.weight;
            float timer = 0;

            while (timer < durationTime)
            {
                timer += Time.deltaTime;
                float t = timer / durationTime;

                modelOfGun.rightHandAimConstraint.weight = Mathf.Lerp(startRightHandWeight, finalWeight, t);
                modelOfGun.bodyAimConstraint.weight = Mathf.Lerp(startBodyWeight, finalWeight, t);

                yield return null;
            }

            modelOfGun.rightHandAimConstraint.weight = finalWeight;
            modelOfGun.bodyAimConstraint.weight = finalWeight;
        }
        else
        {
            Debug.LogError($"当前角色类型<{CurrentPlayerModel.GetType()}>不应触发该方法!");
        }
    }
    #endregion

    public override void OnHit(IHurt target, Vector3 hitPos)
    {
        base.OnHit(target, hitPos);
        //Skill_AttackData attackData = CurrentSkillConfig.AttackData[0];
        //if (attackData.ScreenImpulseValue != 0) ScreenImpulse(attackData.ScreenImpulseValue);
        //if (attackData.ChromaticAberrationValue != 0)
        //    PostProcessManager.Instance.ChromaticAberrationEF(attackData.ChromaticAberrationValue);
    }

    /// <summary>
    /// 玩家受伤方法
    /// </summary>
    public override bool Hurt(Skill_HitData hitData, ISkillOwner hurtSource)
    {
        if (IsCharacterStarting) return false; // 防止角色刚生成时被击中
        base.Hurt(hitData, hurtSource);

        bool isDefense = CurrentPlayerModel.currentPlayerState == PlayerStates.Defense;
        if (isDefense)
        {
            Transform enemyTransform = ((CharacterControlBase)hurtSource).ModelTransform;
            Vector3 enemyToPlayerDir = (ModelTransform.position - enemyTransform.position).normalized;
            float dot = Vector3.Dot(ModelTransform.forward, enemyToPlayerDir);
            if (dot > 0)
            {
                isDefense = false;
            }
            else
            {
                PlayerDefenseState defenseState = (PlayerDefenseState)currentModel.stateMachine.CurrentState;
                defenseState.HurtWithDefense();
            }
        }
        Debug.Log("Player Hurt");
        if (!isDefense) CurrentPlayerModel.SwitchState(PlayerStates.Hurt, true);
        return !isDefense;
    }


    /// <summary>
    /// 检查并进入技能状态
    /// </summary>
    /// <returns>进入成功返回True，失败返回False</returns>
    public bool CheckAndEnterSkillState()
    {
        if (!CanSwitchSkill) return false;

        SkillInfo skillInfo;
        if (currentModel is SwordCharacterModel swordCharacterModel) // 检查当前模型是否为冷兵器角色
        {
            skillInfo = swordCharacterModel.SpecialSkillInfo;
            if (skillInfo == null) return false;

            //检测所有技能有无CD
            if (skillInfo.currentTime == 0)
            {
                swordCharacterModel.SwitchState(PlayerStates.SKillAttack, true);
                PlayerSkillAttackState skillAttackState = (PlayerSkillAttackState)CurrentPlayerModel.stateMachine.CurrentState;
                skillAttackState.InitData(skillInfo);
                //让技能进入CD
                skillInfo.currentTime = skillInfo.CDTime;
                StartCoroutine(SkillCDTimeUpdate(skillInfo)); // 开始计算CD时间
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// 技能CD时间计算协程
    /// </summary>
    /// <param name="skillInfo">技能信息</param>
    /// <returns></returns>
    private IEnumerator SkillCDTimeUpdate(SkillInfo skillInfo)
    {
        while (skillInfo.currentTime != 0)
        {
            skillInfo.currentTime = Mathf.Clamp(skillInfo.currentTime - Time.deltaTime, 0, skillInfo.CDTime);
            //skillInfo.CDMaskImage.fillAmount = skillInfo.currentTime / skillInfo.CDTime;
            yield return null;
        }
        skillInfo.currentTime = 0;
    }

    #region 角色切换
    public void CharacterSwitch()
    {
        canCharacterInstantiateDict[PlayerCharacters[CurrentCharacterIndex]] = false; // 旧角色不可实例化，直到正式销毁完毕 

        if (setAimConstraintCoroutine != null) StopCoroutine(setAimConstraintCoroutine); // 停止可能还未结束的协程

        CurrentCharacterIndex++;

        CurrentPlayerModel.StopStateMachine();

        GameObject newCharacter = CheckAndInstantiateNewCharacter();

        CurrentPlayerModel = newCharacter.GetComponent<PlayerModelBase>();
        CurrentPlayerModel.Init(this, enemyTagList); // 初始化玩家模型
        CurrentPlayerModel.SwitchState(PlayerStates.Start); // 切换到开始状态

        if (switchCameraTarget != null) StopCoroutine(switchCameraTarget);
        switchCameraTarget = StartCoroutine(CameraController.Instance.SwitchTarget(CurrentPlayerModel.transform)); // 切换相机目标
    }
    /// <summary>
    /// 检查并生成新角色，避免生成时穿模
    /// </summary>
    /// <returns>新角色的游戏物体</returns>
    private GameObject CheckAndInstantiateNewCharacter()
    {
        Vector3 instantiateoffset = CurrentPlayerModel.transform.right * NewCharacterHorizontalOffset -
            CurrentPlayerModel.transform.forward * NewCharacterVerticalOffset;
        //新角色生成的位置
        Vector3 instantiatePos = CurrentPlayerModel.transform.position + instantiateoffset;
        Ray ray = new(currentModel.transform.position + Vector3.up, instantiateoffset);
        if (Physics.Raycast(ray, out RaycastHit raycastHit, instantiateoffset.magnitude))
        {
            instantiatePos = raycastHit.point - Vector3.up;
        }
        return Instantiate(PlayerCharacters[CurrentCharacterIndex], instantiatePos,
            CurrentPlayerModel.transform.rotation, this.transform);
    }
    #endregion

    protected void OnDestroy()
    {
        Instance = null;
    }
}
