# iStep Learning：脚部 IK 算法阅读指南

这是基于当前项目 `HoaxGames.FootIK` 原理实现的独立教学版，命名空间为 `IStepLearning`。原作者为 Kreshnik Halili / HoaxGames，原插件及其资源的权利和许可仍归原作者；本目录不授予原插件或示例素材新的分发许可。

学习前提是熟悉 C# 与 Unity 组件；本指南重点解释脚部 IK 算法。项目使用 Unity 6 Humanoid Animator，默认角色为单位缩放、根节点位于脚底基准附近。

## 1. 先运行，再读代码

1. 保存自己正在编辑的场景后，打开 `Demo/FootIkLearning.unity`，进入 Play Mode。
2. 青色角色使用教学版，橙色角色使用关闭倾斜的原版；两个角色使用相同动画和脚部尺寸/主要修正范围。
3. Game 面板可以关闭 Auto cycle，单独选择平地、单脚高差、台阶、斜坡、跳跃、蹲姿、移动平台。
4. 打开 Scene 窗口并开启 Gizmos。教学角色 `FootIkController` 的 **显示检测调试** 默认在示例中开启；新添加组件时默认关闭。
5. 暂停后旋转 Scene 相机观察最后一帧。无需选中角色。组件禁用或关闭开关后清理绘制。

示例所有地形、角色、材质、Prefab、Controller 都已在编辑器中保存。运行时驱动只移动已有对象。示例不是完整角色控制器：台阶行走使用演示路径，平台跟随由 Demo Director 提供。

## 2. 推荐阅读顺序

| 顺序 | 源文件 | 先理解的问题 |
| --- | --- | --- |
| 1 | `Runtime/FootIkController.cs` | 从动画读什么、什么时候写回、每个模块的先后关系 |
| 2 | `Runtime/IkData.cs` | 动画姿态、地面结果、最终 IK 目标为何需要分开 |
| 3 | `Runtime/GroundProbe.cs` | 接触点与扫掠中心为何不是同一个位置 |
| 4 | `Runtime/FootPlacementSolver.cs` | 体积探测、坡面厚度修正、保留动画抬脚 |
| 5 | `Runtime/BodyHeightSolver.cs` | 为什么只改脚位置会拉直腿，身体如何协调 |
| 6 | `Runtime/KneeHintSolver.cs` | 两段腿长如何决定膝盖位置和弯曲平面 |
| 7 | `Runtime/FootMotionFilter.cs` | 平滑、外推与防穿地分别解决什么问题 |
| 8 | `Runtime/IkActivationPolicy.cs` | 接地、动画状态与权重渐退的关系 |
| 9 | `Runtime/GroundMotionTracker.cs` | 如何减少小幅抖动并处理移动地面 |
| 10 | `Runtime/FootstepTracker.cs` | 不依赖动画事件，如何根据步长与落脚产生事件 |

`FootBoneBinding` 是 Animator 骨骼适配器，`ProbeDebugRecorder/Drawer` 是观察工具。`Adapters` 中的旧版特效桥接不参与核心求解。

```mermaid
flowchart TD
    Animator[Animator 动画姿态] --> Controller[FootIkController]
    Controller --> Activation[IkActivationPolicy]
    Controller --> Binding[FootBoneBinding 动画快照]
    Binding --> Placement[FootPlacementSolver]
    Placement --> Probe[IGroundProbe / GroundProbe]
    Probe --> Recorder[ProbeDebugRecorder]
    Recorder --> Drawer[Scene 绘制器]
    Placement --> Body[BodyHeightSolver]
    Body --> Filter[FootMotionFilter]
    Filter --> Knee[KneeHintSolver]
    Knee --> Output[Animator 脚 Goal / 膝盖 Hint / bodyPosition]
    Output --> Events[FootstepTracker 值快照事件]
    Events --> Adapter[LegacyEffectsBridge 可选]
```

Controller 不直接调用 Physics；绘制器也不调用 Physics。真正查询集中在 `GroundProbe.Cast`，因此可以可靠地把“一次检测”与“一条调试记录”对应起来。

## 3. 一帧的算法

### 动画快照与接地

在指定 Animator 层的 `OnAnimatorIK` 读取原脚位置、旋转、髋和膝盖位置，**在任何修正写入之前读取双脚**。整体 SphereCast 决定角色是否靠近支撑面；有效性策略额外检查动画状态和主动上升速度。

接地结果与 IK 是否允许工作是两件事：例如跳跃动画可以让 IK 渐退，即使球扫还能够碰到地面。`ForceValid` 跳过状态门控，但不会跳过单脚探测。

### 脚掌 BoxCast 与辅助 SphereCast

设动画脚位置 P、根位置 O、角色向上方向 U：

```text
脚在根基准面上的投影 = P - Project(P - O, U)
盒扫起点 = 投影点 + U × (向上修正范围 + 盒半高 + 余量) + 前向 × 偏置
盒半尺寸 = (脚宽 / 2, 盒半高, 脚长 / 2)
```

BoxCast 模拟脚掌面积，旋转使用角色根朝向。命中后再用脚高作为 SphereCast 半径，比较法线并限制边缘情况下过高的坡面补偿。斜坡厚度补偿包含 `footHeight / cos(slopeAngle)`；角度和余弦需要限制以避免接近垂直时数值爆炸。

体积查询的 `hit.distance` 是形状中心移动的距离，`hit.point` 是碰撞表面接触点。Gizmos 会同时画出命中时形状与接触点，不能把接触点直接当成脚踝目标。

### 抬脚保留与身体协调

每脚保存 `GluedPosition`（最低贴地基准）和 `SurfacePoint`（身体/特效参考）。脚下有地面不意味着当前动画脚应该落地：先保留动画抬脚，只允许地面向上推高脚目标，再加入按各脚支撑高度计算的下降量，最后不允许低于贴地基准。

身体补偿采用较低的支撑高度：一脚在 -0.2、另一脚在 0 时身体下移；两脚都在高面时，若允许上升则选择较低的高面。过大落差会被限制。写入的是 `Animator.bodyPosition`，不会改变角色根或 CharacterController。

### 平滑与膝盖

平滑保存“相对本帧动画位置的偏移”，而不是绝对世界位置。这样角色平移不会拖着上一帧世界坐标走。支持指数插值与 SmoothDamp，参数刚度表示响应速率。

外推根据目标偏移的变化加快响应，不是预测未来步伐。防向下过冲在身体下降时更快收回过量下降偏移。脚踝使用：

```text
最终脚旋转 = 平滑后的地面增量旋转 × 动画脚旋转
```

膝盖由两段腿长 a、b 与髋脚距离 c 构造三角形：

```text
cos(alpha) = (b² + c² - a²) / (2bc)
膝盖 = 脚 + 髋脚单位方向 × b cos(alpha) + 弯曲单位方向 × b sin(alpha)
```

长度夹紧和退化回退确保有限输出。此计算只提供膝盖 Hint，最终腿骨旋转由 Animator 的 Humanoid IK 求解器决定。

## 4. 检测可视化图例

| 标记 | 含义 |
| --- | --- |
| 青色查询体 | 左脚检测 |
| 橙色查询体 | 右脚检测 |
| 紫色查询体 | 整体接地检测 |
| 起终点球 + 四条连接线 | SphereCast 的完整扫掠范围 |
| 起终点旋转盒 + 八条连接线 | BoxCast 的完整扫掠范围 |
| 带箭头线段 | Raycast 或体积扫掠的方向和长度 |
| 绿色接触形状/十字/箭头 | 命中时的查询体、接触点、法线 |
| 红色终点十字 | 未命中，但检测确实执行了 |
| 黄色线框小球 | 原始动画脚目标 |
| 青/橙实心点与膝盖十字 | 最终脚目标与 Hint |
| “本帧复用缓存” | 复用之前地形结果，本帧没有执行这只脚的查询 |

查询标签包含顺序、部位、名称和物理命中状态。物理命中可能被后续坡角过滤拒绝，因此绿色查询命中并不必然代表脚 IK 接受该地形。

每个实际处理的 IK 回调先开始调试帧；同一帧的多次回调追加记录，下一帧替换旧查询。关闭调试不会建立记录或拼接标签字符串。编辑器绘制代码使用 `UNITY_EDITOR` 隔离，Player 不包含 UnityEditor 引用。

若想持续观察两只脚的全部体积查询，可临时将 Probe / Movement Threshold 设为 0。通常平地静止时只有整体接地查询，双脚显示缓存结果，这是正常的优化行为。

## 5. 接入自己的角色

1. 在具有有效 Humanoid Animator 的对象上添加 `FootIkController`，并启用对应 Animator 层的 IK Pass。
2. 不要在同一 Animator 同时启用原 FootIK、AdvancedGroundFootIK 或其他写入相同脚 Goal 的组件。
3. 先设置地面 Layer，排除角色自身 Collider，再调整 Foot Height、Length、Width 和 Forward Bias。
4. 设置最大脚部/身体修正范围；跳跃、翻滚等状态加入 Disabled States。配置状态名为短名称。
5. 根据角色骨骼选择 Hint Strategy。默认 AnimationHint，退化方向会回退。
6. 最后调整平滑、外推、蹲姿和脚步参数；先在平地验证再测试台阶和坡面。

```csharp
// 控制器位移后、Animator IK 前调用。平台位移必须是本帧世界位移，而不是速度。
footIk.AddPlatformDisplacement(platformDelta);
footIk.IsCrouching = isCrouching;
footIk.Validity = isJumping ? IkValidity.ForceInvalid : IkValidity.CheckGrounded;

// 传送完成或替换 Avatar 后调用，避免沿用上一地点的平滑状态。
footIk.ResetState();
```

公开入口包括 `Weight`、`BodyWeight`、`Validity`、`IsCrouching`、`Settings`、`Ground`、`LeftResult`、`RightResult`、`BodyOffset`、`ShowDetectionDebug`。修改动画状态数组后调用 ResetState 更新缓存哈希。禁用和重启会清理旧平滑和延迟事件。

脚步事件为 `FootstepStarted` 与 `FootstepStopped`，接地事件为 `GroundedEntered/Exited`。订阅应在 OnEnable，解除应在 OnDisable。事件结果是值快照，但其 Surface 仍是 Unity 对象引用，消费时应考虑物体可能被销毁。

### 可选特效与手部目标

`LegacyEffectsBridge` 在默认程序集编译，可把新事件交给旧版 EffectsPlayer，继续使用其 Layer/Tag 和 Terrain 筛选。核心无需引用 HoaxGames。示例动画副本移除了 Starter Assets 的旧 AnimationEvent，避免与基于 IK 的脚步重复触发；原动画未修改。

`BodyOffsetTargetCorrector` 基于保存的父级局部位置正确转换到世界空间，再叠加或抵消 `BodyOffset`。默认 LateUpdate，可改为手动调用以配合其他 IK 的执行顺序。它没有脊柱/肩部倾斜修正。

## 6. 与原版的差异与边界

- 已删除两类倾斜、肩部反向旋转和整体贴坡插件；保留脚踝自身贴坡。
- 核心为独立程序集和独立配置，不直接替换旧组件或迁移旧字段。
- 插值采用指数系数，零时间步保持状态；与旧版每帧 Lerp 不要求逐帧相同。
- 贴地完成度使用安全判定，避免零除；膝盖长度退化有回退；右脚蹲姿使用三维点积。
- 脚步延迟使用触发快照而非可变 IKResult；离地或禁用取消待发布事件。
- 缓存检查主/辅助平台变换与探测参数，不仅检查脚移动；未命中不会伪造地面接触。
- 平台补偿扣除被动位移，但不替控制器移动角色；没有世界空间支撑脚锁定，不能保证消除动画与移动速度不匹配引起的滑步。
- 不自动处理非单位缩放和动态重力控制器。几何计算使用角色 up，但模型尺度改变后需要重新标定尺寸。
- Game 面板使用简短英文标签以适配现有默认字体；完整中文解释在源码 Tooltip 和本文中。

## 7. 验证与维护

`Tests/Editor` 的 NUnit 测试覆盖无命中/陡坡、抬脚、身体高差、Hint 退化、平滑重置、事件快照、平台位移扣除、查询记录和调试无干扰。通过 Pipeline 执行：

```text
unity command --project-path <项目路径> test run --mode editor --filter IStepLearning.Tests --async-tests true
unity command --project-path <项目路径> test status
```

项目根 `AgentScripts` 中保留本次构建与验证脚本，方便审查：构建器拒绝覆盖已有示例；运行验证脚本在 Play Mode 中逐模式采样。场景资产变更必须通过 Unity Editor/Pipeline，不应手工编辑 YAML 或 meta。

新增检测算法时实现或扩展 `IGroundProbe`，不要绕过记录入口；新增身体行为放在独立求解模块，不往 Controller 堆放几何算法。新事件使用值快照，避免延迟消费者读到后续帧数据。
