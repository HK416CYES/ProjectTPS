# iStep 脚部 IK 实现说明

本文依据当前项目源码静态分析，编写于 2026-11-07。分析对象是 `HoaxGames.FootIK` 及同目录辅助组件；描述的是本地实现，不代表其他版本。未为本文进入 Play Mode 或修改角色配置，参数表中的数值是源码初始值，不是场景实例的 Inspector 值。

## 1. 整体思路与项目位置

iStep 在动画已经提供的脚部姿态上，叠加地形适配：检测脚掌下方的碰撞表面，求出脚部位置和旋转目标，调整身体高度与膝盖弯曲方向，最后通过 Animator 的 Humanoid IK 接口交给 Unity 求解骨骼姿态。

它不自行生成走路动画，也不负责移动角色碰撞体。走路节奏、摆腿轨迹仍来自 Animator；主要写入 `Animator.bodyPosition/bodyRotation`、脚部 IK Goal、膝盖 IK Hint，以及部分脊柱和肩部骨骼旋转。核心不依赖 Animation Rigging 的 Two Bone IK Constraint。

当前项目中，`FootIK.cs` 的脚本 GUID 引用出现在以下序列化资源中：

- `Assets/Scenes/01-Game.unity`
- `Assets/Perfabs/CharolicSkin001.prefab`
- `Assets/Perfabs/HK416_New.prefab`
- `Assets/_HoaxGames/iStep_Demo_URP/iStepShowcaseDemoURP.unity`

这只证明资源包含该脚本引用，不代表这些实例此刻均启用。项目另有 `Assets/Scripts/Utils/GroundFootIK.cs` 中的 `AdvancedGroundFootIK`，属于另一套实现，不应与本文的 iStep 混淆。

| 文件 | 职责 |
| --- | --- |
| `Scripts/FootIK.cs` | 接地判断、双脚检测、身体补偿、平滑、膝盖 Hint、倾斜、事件 |
| `Scripts/IKResult.cs` | 单脚检测与修正结果，可复用的引用类型 |
| `Scripts/GroundedResult.cs` | 整体角色的接地与有效性结果 |
| `Scripts/AddonAdaptToSurfaceSlope.cs` | 滑行、爬行等动作的整体身体坡面适配 |
| `Scripts/GlobalIKTargetCorrector.cs` | 为其他 IK 目标应用或抵消身体位移 |
| `Scripts/EffectsPlayer.cs` | 根据事件播放音效、实例特效，并过滤地面 Layer/Tag |
| `Scripts/TerrainTextureDetector.cs` | 从 Terrain 混合贴图读取权重最大的纹理索引 |

## 2. 执行时序

`Awake()` 获取同对象 Animator，缓存 Humanoid 骨骼，识别腿部前向轴，创建左右脚结果对象，并缓存动画状态哈希。`Start()` 初始化脚掌尺寸。`FixedUpdate()` 只打开一次坡度采样标记，主要脚部计算发生在 `OnAnimatorIK()`，不是 FixedUpdate。

```mermaid
flowchart TD
    A[OnAnimatorIK 指定层] --> B[isValidAndGrounded 接地与状态检查]
    B --> C{接地且有效?}
    C -->|是| D[updateIK 双脚与身体修正]
    C -->|否| E[revertUpdateIK 渐退至动画姿态]
    D --> F[计算平面运动速度]
    E --> F
    F --> G[updateSlopeLeaning 坡面脊柱倾斜]
    G --> H[updateLeaning 运动与启停倾斜]
    H --> I[记录历史位置和平台状态]
```

`layerIdx` 必须等于 `m_animatorIkPassLayerIndex`（默认 0），对应 Animator 层需开启 IK Pass。初始化直接访问 Hips、Head、腿等 Humanoid 骨骼，因而需要有效的人形 Avatar；部分肩部访问也没有空引用保护。

## 3. 两级地面检测

### 3.1 整体接地：决定是否启用脚部修正

`isValidAndGrounded()` 将角色根位置作为 `feetZeroPos`，沿角色 `transform.up` 的反方向做 SphereCast。设半径为 r、检查距离为 d：

```text
origin = feetZeroPos + up * (r + d)
direction = -up
distance = 2 * d
groundedPosition = origin - up * (hit.distance + r)
```

`GroundedResult` 将两个状态分开保存：`isGrounded` 表示检测到支撑面，`isValid` 表示当前动画/外部状态允许脚部 IK。失效动画列表与上升速度阈值均可阻止正常修正。注意：此整体检测没有执行脚部检测中的最大坡角过滤。

外部可以通过 `setIsValidAndShouldCheckForGrounded()` 切换：

- `CHECK_IS_GROUNDED`：按检测结果与动画状态判定。
- `FORCE_INVALID`：标记无效，但通常仍继续检测地面，供其他逻辑使用。
- `FORCE_VALID`：直接构造有效、接地结果并提前返回，跳过后续动画限制和地面检测；每只脚的实际探测仍在 `updateIK()` 中进行。

### 3.2 单脚检测：用脚掌体积探测支撑面

`updateIK()` 首先读取动画给出的脚部 IK 位置和旋转。设原始脚目标为 P，根位置为 O，角色向上方向为 U：

```text
ikBottomPoint = P - Project(P - O, U)
```

这里的 `ikBottomPoint` 是脚位置在根节点水平基准面上的投影，并不是骨骼模型的真实脚底点。`findNewIKPos()` 从该点上方发起 BoxCast，盒子横截面由脚宽、脚长决定，并沿角色前向增加 `m_ikFootForwardBias`。

```text
boxHalfHeight = max(footHeight * 0.01, 0.01)
castOrigin = ikBottomPoint + U * (maxIKCorrection + boxHalfHeight + margin)
             + characterForward * forwardBias
halfExtents = (footWidth/2, boxHalfHeight, footLength/2)
```

BoxCast 的朝向使用角色根旋转，而不是脚踝当前旋转。这样检测覆盖的是一块脚掌面积，能响应台阶边缘，而非仅检测脚踝下方一个点。

BoxCast 命中后还会执行一次 SphereCast，半径取脚高。辅助球扫用于修正边缘/斜面情况下的法线及落点高度：比较两次命中的坡角，必要时由命中点连线和向上方向构造候选法线，再限制过高的修正落点。

坡面几何补偿使用 `footHeight / cos(alpha)` 等项，使脚掌在斜坡上保持厚度间隙。代码对接近零的余弦值做保护，并分别设置：

- 地面识别坡角上限：超过后整个脚检测回退为无命中。
- 脚掌几何适配坡角上限：限制几何计算中的角度。
- 脚踝旋转上限：在后续旋转计算中独立限制。

`surfacePoint` 是经过几何和高度限制处理的效果/事件参考点，不保证等于物理查询返回的 `hit.point`。`primaryHitTransform` 来自 BoxCast，`secondaryHitTransform` 来自辅助 SphereCast。

## 4. 如何保留动画抬脚

检测结果区分两个位置：

| 字段 | 含义 |
| --- | --- |
| `gluedIKPos` | 根据地面得到的贴地位置基准 |
| `ikPos` | 保留动画姿态约束后的目标位置 |
| `isGlued` | 是否被认为接近贴地状态，后续还会更新 |

在 `findNewIKPos()` 中，如果地面目标低于原动画脚目标，`ikPos` 保留原动画位置，`isGlued=false`，同时仍保存较低的 `gluedIKPos`。这样迈步抬起的脚不会仅因脚下存在地面就被强行吸下去。上方障碍则可以抬高脚目标，但受到最大修正距离限制。

之后 `updateIK()` 根据每只脚的地面高度和身体补偿决定是否允许脚向下调整，再以 `gluedIKPos` 为最低贴地界限进行夹紧。因此，“不向下修正”只是第一阶段规则，不是最终目标永远不能下降。

这里的 glue 是贴地状态判断，不是持久的世界坐标脚锁。它没有固定支撑脚锚点来彻底消除动画滑步；动画速度与角色移动速度不匹配时，仍可能滑脚。

## 5. 身体高度与双脚联动

`updateIK()` 将左右脚 `surfacePoint` 相对根位置的差投影到角色向上方向，得到两个有符号高度偏移，再选取身体目标偏移：

- 任意一侧低于根基准面：优先向下补偿；两侧均较低时，取下降更多的一侧。
- 两侧均不低于根基准面，且允许身体升高：取升高较少的一侧。
- 双脚目标高差过大时：按代码分支丢弃一侧不合适的检测，避免身体为巨大落差过度调整。
- 一脚没有命中、另一脚命中较低地面时：为悬空侧提供相应的下降参考，但该侧命中 Transform 仍为空。

简化理解：左脚地面为 -0.2、右脚为 0 时，身体倾向下降 0.2；两侧分别为 +0.2、+0.4 且允许上升时，身体倾向上升 0.2。实际结果还受范围、权重与平滑影响。

最终身体位置的主要部分为：

```text
bodyPosition = animatedBodyPosition + globalOffset
             + (smoothedBodyOffset + configuredBodyOffset * U)
               * bodyPlacementWeight * bodyResetLerp
```

蹲姿补偿随后额外叠加 `m_crouchOffset`。这里操作的是 Animator 的身体位置，不是直接修改角色根 Transform 或 CharacterController。

## 6. 平滑、外推与权重

脚部和身体位置均可选 LERP 或 SMOOTH_DAMP：

```text
LERP:       offset = Lerp(offset, target, deltaTime * stiffness)
SMOOTH_DAMP: smoothTime = 1 / stiffness
```

脚部还会依据目标偏移与上一帧平滑偏移的差进行外推，加快上台阶或下行过程中脚目标抬升的响应。外推参数按角色本身是上行还是下行区分，不应理解成对未来落脚位置的轨迹预测。

当身体向下移动、平滑脚偏移比所需向下偏移更大时，`m_antiDownwardsIntersectionStiffness` 加速收回过量下降，减轻穿地。角色下行时，还根据动画脚尖朝向自动调整检测用脚高与脚长。

有效状态下 `m_feetResetLerp` 与 `m_bodyResetLerp` 渐近 1；失效时在 `revertUpdateIK()` 中渐近 0。脚位置、脚旋转和膝盖 Hint 的最终权重均为：

```text
weight = m_ikPlacementWeight * m_feetResetLerp
```

这使起跳、落地和禁用动画状态之间渐变切换。核心没有通过单独的左右脚动画曲线直接驱动接触权重。

## 7. 膝盖 Hint 与脚踝旋转

### 膝盖 Hint

提供三种弯曲方向来源：原 Animator Hint、腿骨方向、腿骨方向加脚方向影响。骨骼策略会在初始化时自动选择与角色前向最接近的腿部局部轴及正负号。

`calculateHintPos()` 根据大腿长度 a、小腿长度 b、修正后的髋到脚距离 c，利用余弦定理求膝盖位置：

```text
alpha = acos((b² + c² - a²) / (2bc))
knee = foot + cos(alpha) * b * footToHipDirection
            + sin(alpha) * b * perpendicularBendDirection
```

弯曲方向会随原髋脚方向到新髋脚方向的变化旋转，并重新投影到垂直平面。代码缩短不满足三角形条件的最长边，并对 NaN 提供回退。它生成的是膝盖 Hint，腿部最终骨骼求解仍由 Animator 完成。

### 脚踝旋转

用 `Cross(characterUp, groundNormal)` 获得旋转轴，求夹角、限制最大脚踝适配角，再 Slerp 平滑增量旋转：

```text
finalFootRotation = smoothedGroundDeltaRotation * animatedFootRotation
```

默认只在 `isGlued` 时贴合坡面，否则逐渐回到无修正旋转。`isGlued` 还会通过“当前偏移/目标偏移”的比例阈值或偏移绝对距离阈值置真，因此它不是精确的接触碰撞状态。

## 8. 抖动抑制与移动平台

当脚的位移不超过 `m_minimumMovementThreshold` 时，复用上一份检测结果，减少小幅动画噪声引发的落点变化。参数变化、地面 Transform 位移/旋转变化、身体补偿尚未收敛等条件可以强制重新检测。

每次被处理的 IK 回调通常执行一次整体 SphereCast；双脚均刷新且 BoxCast 命中时，再执行两个 BoxCast 和两个辅助 SphereCast，即核心路径最多五次查询，不计附加坡面组件。阈值主要节省脚部检测，不能跳过整个 OnAnimatorIK。

`characterExternalMovingPlatformOffsetVec` 可由外部传入本帧平台带来的角色位移，用于从速度、脚部位移和步长统计中扣除被动运动；回调结束后会重置为零。核心不会替角色控制器自动搬运角色，也没有独立保存平台局部空间脚锁。当前项目 C# 搜索未发现核心之外对此属性的赋值调用。

示例 `iStep_Demo_URP/LeaningPlatform/LeaningPlatform.cs` 在触发器进入/退出时临时调整旋转刚度、防穿地刚度、贴地距离阈值和 CharacterController skinWidth，属于示例联动，不是核心 IK 算法。

## 9. 脚步事件与特效

`updateEvents()` 根据脚目标与参考地面的竖直距离、累计平面移动距离和左右脚交替规则触发脚步，而非依赖动画剪辑里的 Animation Event。

触发条件主要是：脚足够接近地面（小于脚高加事件容差），累计距离超过 `m_stepLength`，且满足左右交替规则。静止后可重置部分交替限制。一侧 Start 触发时，同时触发另一侧 Stop；Stop 因而不等于精确的离地瞬间。

事件可以延迟，通过 UnityEvent 将 `IKResult` 交给 `EffectsPlayer.play(IKResult)`。EffectsPlayer 根据地面 Layer/Tag、Terrain 主纹理筛选效果，使用脚骨或 `surfacePoint/normal` 定位音频与特效；地形纹理检测器在 Start 缓存整张 Alphamap，此后查询不会自动更新缓存。

`IKResult` 是持续复用的 class。延迟脚步事件在等待结束后读取当前结果，EffectsPlayer 也可能继续持有该引用，所以它不是触发瞬间的不可变快照。需要固定位置的脚印时，应另行设计结果快照和生命周期。

## 10. 身体倾斜与其他 IK 协同

`updateSlopeLeaning()` 支持整体接地法线、双脚平均法线、双脚修正高度差三种输入。坡度量乘以上/下坡强度和运动速度，通过固定采样队列求平均，再平滑作用到脊柱指定轴；可让双肩反向抵消。默认上下坡强度均为 0。

`updateLeaning()` 将角色平面速度或速度变化量转为前后/左右倾斜，支持启停倾斜、脊柱倾斜和身体下蹲，并修正膝盖 Hint。默认相关强度为 0，是否实际启用取决于实例配置。

`AddonAdaptToSurfaceSlope` 用于需要全身贴坡的动作：将指定动作加入普通脚 IK 的失效名单，使用整体接地结果旋转身体，并可用额外 SphereCast 命中点三角化法线。其 `FORCE_INVALID` 状态仍可取得地面信息，正是两级状态拆分的用途。它与 FootIK 都使用 OnAnimatorIK，集成时需确认脚本执行顺序，避免读取上一轮接地结果。

`GlobalIKTargetCorrector` 读取 `fullBodyOffset` 或手/肩偏移，并根据 `m_negate` 取反，用于补偿武器或手部 IK 目标。它支持 Update、FixedUpdate、LateUpdate 和手动更新；应结合其他 IK 的执行顺序选用。

## 11. 关键参数与排查顺序

以下为源码默认值。修改场景实例时，应先确认模型单位与角色根基准面，再调尺寸和距离，最后调平滑。

| 参数 | 默认值 | 作用 |
| --- | --- | --- |
| `m_collisionLayerMask` / Trigger | Default 层 / Ignore | 决定哪些 Collider 参与检测 |
| `m_ikFootHeight/Length/Width` | 0.1 / 0.24 / 0.085 | 脚底间隙、检测脚掌尺寸 |
| `m_ikFootForwardBias` | 0.065 | 检测中心沿角色前向偏移 |
| `m_ikMaxCorrection` / margin | 0.5 / 0.05 | 上方检测修正范围和余量 |
| `m_bodyPositionMaxCorrection` | 0.7 | 身体/双脚落差处理范围 |
| `m_checkGroundedDistance/Radius` | 0.7 / 0.2 | 整体接地球扫范围 |
| `m_ikPlacementWeight` / body weight | 1 / 1 | 脚 IK 与身体修正影响程度 |
| 脚位置 / 脚旋转 / 身体刚度 | 8 / 8 / 8 | 平滑响应速度 |
| 向上 / 向下外推系数 | 1 / 2.5 | 降低脚目标响应滞后 |
| `m_minimumMovementThreshold` | 0.003 | 小位移时复用检测结果 |
| 贴地比例 / 距离阈值 | 0.7 / 0.055 | 旋转适配等逻辑的贴地判定 |
| 地面坡角 / 几何适配坡角上限 | 81° / 79° | 拒绝过陡地面、限制几何修正 |
| `m_maxAnkleRotationAdaptionAngle` | 90° | 限制脚踝坡面旋转 |
| `m_autoUngroundUpwardsVelocity` | -1 | 默认关闭上升速度自动离地 |
| `m_stepLength` / 事件高度容差 | 0.7 / 0.05 | 脚步事件触发节奏 |

| 现象 | 优先检查 |
| --- | --- |
| 完全没有脚部适配 | Humanoid Avatar、Animator IK Pass、层索引、组件启用状态、失效动画列表 |
| 地面有碰撞但脚不响应 | 检测 Layer、Trigger 设置、接地距离、脚部最大坡角 |
| 脚掌悬浮或脚尖穿坡 | 脚高、脚长、前向偏移、根节点是否在脚底基准面 |
| 台阶边缘抖动 | 移动阈值、身体修正容差、外推强度、Collider 几何 |
| 起跳后脚仍贴地 | 上升速度自动离地阈值、跳跃动画禁用配置、接地范围 |
| 膝盖反折 | Hint 策略、骨骼朝向、目标是否超出腿长 |
| 平台带动时误判移动 | 外部平台位移是否逐帧提供，控制器是否负责平台跟随 |
| 持枪/手部 IK 随身体漂移 | GlobalIKTargetCorrector 的偏移类型、符号和执行时序 |
| 脚步音效节奏不准 | 步长与速度、接近地面阈值、交替规则、延迟和 Layer/Tag 筛选 |

## 12. 本地实现的边界与待验证点

以下是源码可见的限制或风险，不等于已经复现的运行故障；本文未修改这些逻辑。

- 多数距离直接使用世界单位，没有统一乘角色缩放。改变角色尺寸后应重新核对参数。
- 没有通用的每脚接触锁定或完整移动平台跟随求解；不能将检测缓存理解成无滑步保证。
- `isGlued` 的比例计算在目标偏移为零时可能出现 NaN/Infinity，旁边的距离条件会影响最终判断，不能把比值直接当作可靠进度。
- 蹲姿分支对右脚使用 `Vector2.Dot(m_ikRightOffset, m_transform.up)`，左脚使用 `Vector3.Dot`。常规 Y-up 下可能不明显，但角色倾斜时丢失 Z 分量值得专项验证。
- `GlobalIKTargetCorrector` 开启局部初始偏移时，将保存的 localPosition 直接加到世界位置，没有通过父级 Transform 转换；父级旋转/缩放时需验证。
- 骨骼、坡度平均队列长度与 SmoothDamp 刚度等配置存在使用前提，不能假定任意输入都能安全回退。
- 多个组件写同一个 Animator 的身体或脚 IK 时可能互相覆盖。项目中的 `AdvancedGroundFootIK` 与 iStep 若同时启用，需要明确谁负责最终输出。

## 13. 源码阅读入口

以下行号按本文编写时的版本记录，后续修改可能偏移；可用方法名定位。

| 文件 / 方法 | 参考行 | 阅读目的 |
| --- | --- | --- |
| `FootIK.cs` / `Awake`、`OnAnimatorIK` | 446、503 | 初始化与主流程 |
| `FootIK.cs` / `updateIK` | 955 | 双脚检测、身体、平滑、Hint 与旋转 |
| `FootIK.cs` / `calculateHintPos` | 1450 | 余弦定理求膝盖 Hint |
| `FootIK.cs` / `updateEvents` | 1524 | 脚步距离与交替事件 |
| `FootIK.cs` / `revertUpdateIK` | 1621 | 无效或离地时渐退 |
| `FootIK.cs` / `findNewIKPos` | 1701 | BoxCast、SphereCast 与坡面几何 |
| `FootIK.cs` / `isValidAndGrounded` | 1871 | 整体接地与动画状态限制 |
| `FootIK.cs` / `updateSlopeLeaning`、`updateLeaning` | 610、724 | 坡面与运动倾斜 |

后续验证可选择平地、单脚台阶、上下坡、起跳落地、旋转平台与持枪动作逐项观察。本文交付范围为源码分析说明，不包含这些场景的运行验收。
