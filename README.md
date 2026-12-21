# 2D 横版动作游戏 Demo

基于 **Unity 2022.3 LTS** 开发的 2D 横版动作游戏原型：玩家可移动、跳跃、冲刺与三段连击；场景中的骷髅敌人由**手写有限状态机（FSM）**驱动，发现玩家后追击，进入攻击范围后挥砍。

## 演示

**玩家动作** —— 移动 / 跳跃 / 空中冲刺 / 三段连击

![玩家动作演示](docs/player-demo.gif)

**玩家死亡** —— 被骷髅连续击中 3 次 → 播放 `PlayerDead` 动画 → 2 秒后重载场景

![玩家死亡演示](docs/player-death.gif)

**骷髅兵死亡** —— 玩家连续命中 3 次 → 受击闪白 / 击退 → `SkeletonDead` 倒地动画 → 1.25 秒后销毁

![骷髅兵死亡演示](docs/skeleton-death.gif)

> 均为当前版本（新背景、石砖地面与平台素材，骷髅 0.75s 攻击间隔 + 受击不改变玩家朝向）实际运行画面录制。

本 README 重点说明两件事：

1. **敌人的状态机设计**（含状态流转、动画契约、攻击不可打断的处理）
2. **“玩家推不动小怪、但小怪能挡住玩家”的碰撞调试过程与最终参数**

---

## 快速开始

1. 用 Unity Hub 以 **Unity 2022.3.62f3c1** 打开本目录
2. 打开 `Assets/Scenes/SampleScene.unity`
3. 点击 Play

首次打开时，编辑器脚本会自动完成一次敌人装配（Animator、EnemyAnimEvents、控制器），也可以在菜单里手动执行：

- `Tools → Skeleton Enemy → 一键装配到场景`
- `Tools → Skeleton Enemy → 重建动画片段`

### 操作

| 操作 | 按键 |
|---|---|
| 移动 | `A / D` 或 `← / →` |
| 跳跃 | `Space` |
| 从空中平台下落 | 站在单向平台上按住 `S` 或 `↓` 再按 `Space` |
| 冲刺 | `Left Shift` |
| 攻击（三段连击） | 鼠标左键 |

---

## 工程信息

| 项 | 值 |
|---|---|
| Unity | 2022.3.62f3c1（2D Core 模板） |
| 渲染管线 | Built-in（未使用 URP） |
| 色彩空间 | Linear |
| 输入系统 | 旧版 Input Manager（`activeInputHandler = 0`） |
| 场景 | `Assets/Scenes/SampleScene.unity`（唯一场景） |
| 像素单位 | 16 PPU，相机正交 size = 8 |

### 目录结构

```
My project/
├─ Assets/
│  ├─ Scenes/SampleScene.unity      场景
│  ├─ FSM/
│  │  ├─ IState.cs                  状态接口
│  │  └─ StateMachine.cs            状态机外壳
│  ├─ Entity.cs                     角色基类（刚体/动画/碰撞检测/翻转）
│  ├─ Player.cs                     玩家
│  ├─ PlayerStates.cs               玩家状态（Idle/Move/Dash/Attack）
│  ├─ PlayerAnimEvents.cs           玩家动画事件
│  ├─ Enemy_Skeleton.cs             骷髅敌人
│  ├─ SkeletonStates.cs             敌人状态（Patrol/Chase/Attack）
│  ├─ EnemyAnimEvents.cs            敌人动画事件
│  ├─ Animate Animatioins/          动画片段 + 控制器
│  ├─ Editor/SkeletonEnemySetup.cs  一键装配 / 重建动画
│  ├─ Graphics/                     贴图（已切片）
│  ├─ Graphics/Backgrounds/         背景层 layer_1 / layer_2
│  └─ Material/SlippyMat.physicsMaterial2D
├─ Packages/manifest.json
└─ ProjectSettings/
```

### 背景层

场景用了两个独立的 Sorting Layer 放背景（都排在 `Default` 之前，按 远 → 近 渲染）：

| Sorting Layer | 场景物体 | 贴图 | 放置 |
|---|---|---|---|
| `BackgroundFar` | `Background_Far` | `Assets/Graphics/Backgrounds/layer_1.png`（320×180，夜空+月亮） | 初始 (−7.2, −2.58)，随相机 0.9× 视差；scale 1.48（顶边固定在 y = 9.26）；PPU 11.25 → 42.1×23.68 世界单位 |
| `BackgroundNear` | `Background_Near` | `Assets/Graphics/Backgrounds/layer_2.png`（320×131，透明城堡） | 初始 (−5.6, −5.611)，随相机 0.7× 视差；scale 1.6（顶边仍对齐 y ≈ 3.70，底部延到画面外）；PPU 11.25 → 45.51×18.63 世界单位 |
| `Default` | 平台 / player / Enemy_Skeleton | — | 游戏内容，始终在背景之上 |

- 两个背景的 `Sorting Order` 都是 0，前后完全由 Sorting Layer 决定：`BackgroundFar → BackgroundNear → Default`
- 背景贴图为 Single 模式、Point 过滤、不压缩、PPU 11.25；相机 `orthographic size = 8`（视野高 16；本工程 Game 视图 702×302 ≈ 2.32:1，视野宽 37.19 世界单位）
- `Main Camera` 挂了 `CameraFollow`（`CameraFollow.cs`）：`LateUpdate` 用 `Mathf.SmoothDamp` 平滑跟随玩家 X（`offsetX = 0.6`、`smoothTime = 0.18`），`minX = -8` / `maxX = 8` 限制镜头范围；Y 固定 0.06，跳跃时画面不上下晃
- 两个背景分别挂 `ParallaxLayer`（`ParallaxLayer.cs`）：每帧 `x = 相机 x × horizontalFactor`，远层 0.9×、近层 0.7×；Far 放大 1.48、Near 放大 1.6，按镜头范围 −8 ~ 8 和视差偏移计算，背景可铺满不超过约 2.53:1 的宽高比（覆盖当前 2.32:1 的 Game 视图四边），同时保留远慢近快的视差与原来的顶边构图

### 额外地块

场景在 `Platforms_Extra` 下新增了 8 块悬浮平台（Ground 层，可站立、可被地面射线检测；贴图已换成 RPG 素材的 `platform_1..4` 横板件，成品在 `Assets/Graphics/Platforms/`，厚 0.30 ~ 0.425）：

| 平台 | 顶面 y | x 范围 | 起跳来源 / 抬升 |
|---|---|---|---|
| `Platform_Left_1` | −2.40 | −16.0 ~ −13.4 | 左地面，+1.74 |
| `Platform_Left_2` | −0.90 | −12.9 ~ −10.3 | Left_1，+1.50 |
| `Platform_Left_3` | 0.70 | −16.4 ~ −13.6 | Left_2，+1.60 |
| `Platform_Left_4` | 2.30 | −12.2 ~ −9.8 | Left_3，+1.60 |
| `Platform_Right_1` | −0.85 | 4.9 ~ 8.3 | 中央高台 `Ground_Center`，+1.85 |
| `Platform_Right_2` | 0.90 | 9.0 ~ 12.0 | Right_1，+1.75 |
| `Platform_Right_3` | 2.30 | 5.5 ~ 8.1 | Right_2，+1.40 |
| `Platform_Right_4` | 3.75 | 2.5 ~ 5.0 | Right_3，+1.45 |

- 玩家最大跳高约 2.275（`jumpForce = 12.5`、`gravityScale = 3.5` → g ≈ 34.3；原 jumpForce 12 时为 2.097）；每级抬升 1.40 ~ 1.85、水平间隙 0.5 ~ 1.4，均可普通跳跃到达
- 左右两条路线都是左右交错上升：上一级不压在下级正上方，站上下一级时不会被上一级卡头
- 没有与旧地形 / 其他新平台重叠；右侧 `Right_1` 底边 y = −1.275，高于站在右地面的玩家碰撞体顶部（≈ −1.89）和骷髅顶部（≈ −2.39），不影响地面行走与巡逻
- 8 块悬浮平台都挂了 `PlatformEffector2D`（`useOneWay = true`、`surfaceArc = 120`、`rotationalOffset = 0`），且 BoxCollider2D 勾选了 `Used By Effector` → 单向平台：只有顶部 ±60° 的碰撞法线算“表面”，从上方落下能站住；从下方、斜下方、左右侧面经过都不被阻挡，可直接穿过。原有 3 块实心地面不受影响
- Surface Arc 从 Unity 默认的 180 收到 120：180 会把从本地水平到本地垂直的碰撞都算作实体表面，导致跳起横向经过时被平台侧面挡住；收到 120 后左右侧面按单向碰撞处理，就得到泰拉瑞亚式“只从上方落脚”的平台
- 平台美术：`Assets/Graphics/Platforms/Platform_*.png`，由素材 `02_Tiles/Platform` 的 `platform_1`（左端石柱）+ `platform_2`、`platform_3`（中段）+ `platform_4`（右端石柱）横向拼成 128×16；SpriteRenderer 颜色设回白色显示素材原色（不再用红色方块贴图），顶面高度保持原值
- 碰撞体：`BoxCollider2D.size = 贴图 bounds 的 8×1`、`offset = 0`，随 Transform scale（宽÷8）缩放 → 世界宽度 = 原宽（Left_1 2.6、Left_2 2.6、Left_3 2.8、Left_4 2.4、Right_1 3.4、Right_2 3.0、Right_3 2.6、Right_4 2.5），**整块平台都能站人**，碰撞体顶面/左右边缘与贴图对齐
- 换贴图时曾把 Transform scale 从“宽”改成“宽÷8”，但 BoxCollider2D 仍是 1×1，导致碰撞体只有 0.30 ~ 0.425 宽、只有中间一小块能站；已把 8 个平台的碰撞体 size 改成与贴图一致的 8×1 修复
- 换成贴图后厚度（16 PPU，scale = 宽 ÷ 8）：`Left_1`/`Left_2` 0.325、`Left_3` 0.35、`Left_4` 0.30、`Right_1` 0.425、`Right_2` 0.375、`Right_3` 0.325、`Right_4` 0.3125
- 站在空中平台时按 `S` / `↓` + `Space`：`Player.TryDropThroughPlatform()` 向下射线确认脚下是带 `PlatformEffector2D` 的平台后，用 `Physics2D.IgnoreCollision` 只忽略这一块平台的碰撞（`dropThroughTimer = 0.35s`，期间强制 `isGrounded = false` 并给一个向下的初速度），等玩家碰撞体整个穿过平台后再恢复碰撞，落到下一层平台或地面；在实心地面上按住下+跳仍然是普通跳跃
- 出生点地面 `Ground_Left`（原 `Square`）：贴图 `Assets/Graphics/Ground/Ground_Left.png`（256×73，16 PPU），上排 `floor_tile_1/2/4/3/1/2/3/4` + 亮色 `Brick` 填深，底部又补了 9px 砖纹（`brick_15/16/13/14/7/8/1/2` 的顶部切片）用于对齐底边；位置 (−10.12, −6.4195)、`scaleY = 0.999657`、`BoxCollider2D` 16×4.5625 → x −18.12 ~ −2.12、顶面 −4.1391、底 −8.7000
- 其余两块地面也换成同风格图块：`Ground_Center`（原 `Square (1)`，中央高台）`Ground_Center.png`（96×96，3×3 格：顶排 `floor_tile_3/1/2`，下两排亮色 `Brick`），位置 (0.88, −5.6985)、`scaleY = 1.000487`、`BoxCollider2D` 6×6 → x −2.12 ~ 3.88、顶面 −2.6971、底 −8.7000；`Ground_Right`（原 `Square (3)`，右侧地面）`Ground_Right.png`（160×75，5×2 格：`floor_tile_4/1/3/2/4` + `brick_8/2/14/16/13`，底部补 11px 砖纹 `brick_15/13/16/1/8` 的顶部切片），位置 (8.88, −6.3573)、`scaleY = 0.999563`、`BoxCollider2D` 10×4.6875 → x 3.88 ~ 13.88、顶面 −4.0146、底 −8.7000
- 三块地面在 2 单位网格上无缝相接（−18.12 → −2.12 → 3.88 → 13.88），全部替换了原来的红色方块。**底边统一对齐到 y = −8.70**（`Ground_Left` / `Ground_Right` 向下补砖纹并微调 Y 缩放 ±0.05%，`Ground_Center` 的 scaleY 1.000487）；**顶面高度保持各自原值** −4.1391 / −2.6971 / −4.0146，中央高台仍比两侧高 1.44 / 1.32，顶面与碰撞体都跟随缩放保持原位

---

## 状态机（重点）

### 基础设施

```csharp
namespace FSM
{
    public interface IState
    {
        void Enter();
        void Update();
        void FixedUpdate();
        void Exit();
    }
}
```

```csharp
public class StateMachine
{
    public IState CurrentState { get; private set; }

    public void Initialize(IState startState) { CurrentState = startState; CurrentState.Enter(); }

    public void ChangeState(IState newState)
    {
        CurrentState?.Exit();
        CurrentState = newState;
        CurrentState.Enter();
    }

    public void Update() => CurrentState?.Update();
    public void FixedUpdate() => CurrentState?.FixedUpdate();
}
```

- 状态机本身**不继承 MonoBehaviour**，只是纯 C# 对象
- `Entity` 基类在 `Start()` 里创建 `new FSM.StateMachine()`，随后调用虚方法 `InitializeStateMachine()`；`Player` / `Enemy_Skeleton` override 它，用 `stateMachine.Initialize(...)` 注入初始状态（`PlayerIdleState` / `SkeletonPatrolState`）
- `Entity.Update()` 开头检测 `stateMachine == null`（Play 模式中脚本域重载会让非序列化的 `stateMachine` 字段丢失）：重新 `new FSM.StateMachine()` 并调用 `InitializeStateMachine()` 重建状态机（`Player` 还会重建 `damagedEnemies`），避免 `stateMachine.Update()` 抛 NullReferenceException 导致角色卡住不动
- 每个状态是独立类，切换时 `Exit → 赋值 → Enter`

### 玩家状态机

```
PlayerGroundedState（抽象基类，统一处理跳跃/冲刺/攻击输入）
├─ PlayerIdleState
└─ PlayerMoveState

PlayerDashState
PlayerAttackState
PlayerHurtState
PlayerDeadState
```

| 状态 | 进入 | 行为 | 退出 |
|---|---|---|---|
| Idle | 初始 / 松开方向键 | 水平速度归零 | 有输入 → Move |
| Move | 有方向输入 | `XInput * moveSpeed` | 无输入 → Idle |
| Dash | `LeftShift` 且冷却好 | 固定速度冲刺 0.25s，冷却 0.5s | 计时结束 → Move/Idle |
| Attack | `Mouse0` | 停下，播放攻击动画 | 动画末帧事件 → 连招判断 |
| Hurt | 受击且未死亡 | 播放 `PlayerHurt` 动画（`Player_Graphics_37–40`，4 帧 / 0.333s）+ 击退 + 0.34s 僵直 + 1s 无敌（红白闪烁） | 计时结束 → Move/Idle |
| Dead | 血量 ≤ 0 | 停止移动，禁用刚体与碰撞体，播放死亡动画 | 2s 后重新加载场景 |

连击由 `comboCounter` + 动画事件驱动：攻击片段末尾触发 `AnimationTrigger` → `Player.AttackOver()`，若期间按过鼠标（0.15s 输入缓冲）则接下一段，否则回 Idle。

### 敌人状态机

```
Enemy_Skeleton（持有 FSM.StateMachine）
├─ SkeletonPatrolState
├─ SkeletonChaseState
├─ SkeletonAttackState
├─ SkeletonHitState
└─ SkeletonDeadState
```

#### 流转图

```
               发现玩家
  ┌──────────────────────────────┐
  ▼                              │
Patrol ──发现玩家──▶ Chase ──距离 ≤ 1.2 且冷却好──▶ Attack
  ▲                    │                              │
  │                    └────────── 丢失玩家 ──────────┤
  │                                                   │
  └────────── 动画播完（AttackOver）且玩家已丢失 ◀────┘
                                   │
                                   └─ 玩家还在视野 → 回 Chase
```

#### 状态说明

| 状态 | 进入条件 | 行为 | 退出条件 |
|---|---|---|---|
| **Patrol** | 初始状态 / 丢失目标 | 按 `moveSpeed = 3.5` 朝当前朝向前进；脚下没地面或前方有墙就 `Flip()` | 发现玩家 → Chase |
| **Chase** | 发现玩家 | 玩家在攻击范围外时以 `moveSpeed × 1.5` 追击（保持朝向）；**进入 `attackRange` 后停下不动**（水平速度 0），冷却还没好也原地等，不会继续往前蹭 | 丢失玩家 → Patrol；距离 ≤ `attackRange` 且冷却结束 → Attack（连续攻击）；玩家离开范围 → 继续追击 |
| **Attack** | 在攻击范围内且冷却结束 | 水平速度归零，播放攻击动画（State Speed 1.25，第 7 帧命中、第 15 帧收招 → 实际 1.0 秒），**期间不响应玩家离开** | 1.25s 处事件 `AttackOver()`：玩家仍在 → Chase（在攻击范围内原地等待冷却），否则 → Patrol；并重置攻击冷却 `attackCooldown = 0.75s`，冷却完后继续下一刀 |
| **Hit** | 被玩家攻击命中且未死亡 | 取消当前攻击（不播受击动画）；命中瞬间整体白光 0.08s，被击退 + 0.25s 僵直；随后 0.4s 受击冷却（无敌），期间白光闪烁 | 僵直结束：发现玩家 → Chase，否则 → Patrol |
| **Dead** | 血量 ≤ 0 | 播放 Dead 动画（15 帧 / 1.25 秒）；进入时即关闭碰撞体与刚体，动画播完后销毁对象 | 无 |

- 连续攻击：`Attack` → `AttackOver()` 把冷却重置为 0.75s → `Chase` 中 `PlayerDistance <= attackRange` 时把水平速度设为 0 并原地等待 → `CanAttack` 变 true 后再次进入 `Attack`；只要玩家留在攻击范围且仍在视野内，骷髅会原地按「攻击 1.0s → 间隔 0.75s → 再攻击」的节奏连续出手，不再在两次攻击之间向玩家移动

#### 玩家检测

```csharp
playerHit = Physics2D.Raycast(transform.position, Vector2.right,
                              playerCheckDistance * facingDirection, whatIsPlayer);
```

- 只朝当前朝向发一条水平射线，长度 `playerCheckDistance = 4`
- `IsPlayerDetected` 直接把 `RaycastHit2D` 隐式转成 `bool`
- `PlayerDistance` 用于判断是否进入攻击距离
- 场景里 `whatIsPlayer = Player` 层（Layer 6），`whatIsGround = Ground` 层（Layer 3）

#### 攻击“不可打断”的处理

早期版本在 `SkeletonAttackState.Update()` 里判断“玩家离开视野就取消攻击”，会出现刚起手就被打断、动作只播一半的问题。现在的实现是：**攻击状态不检查玩家，只等动画事件**。

```csharp
public class SkeletonAttackState : FSM.IState
{
    public void Enter()
    {
        e.SetVelocity(0, e.RB.velocity.y);
        e.AttackCooldownTimer = e.AttackCooldown;
    }

    // 攻击期间不做任何打断判断：一旦进入，必定播完整段动作
    public void Update() { }

    public void FixedUpdate() { }
    public void Exit() { }
}
```

```csharp
public void AttackOver()   // 由动画末帧事件 AnimationTrigger 调用
{
    if (!(stateMachine.CurrentState is SkeletonAttackState))
        return;

    if (IsPlayerDetected)
        stateMachine.ChangeState(new SkeletonChaseState(this));
    else
        stateMachine.ChangeState(new SkeletonPatrolState(this));
}
```

因此行为是：**只要小怪进入攻击状态，即使玩家立刻跑出攻击范围/视野，也会把这刀挥完，再根据玩家是否还在视野内决定追击还是巡逻。**

#### 动画契约

Animator Controller：`Assets/Animate Animatioins/SkeletonAC.controller`

| 参数 | 类型 | 含义 |
|---|---|---|
| `isMoving` | Bool | 刚体水平速度绝对值 > 0.01 |
| `isAttacking` | Bool | 当前逻辑状态是 `SkeletonAttackState` |
| `isDead` | Bool | 当前逻辑状态是 `SkeletonDeadState` |
| `walkSpeed` | Float | Walk 状态的播放速度：`|rb.velocity.x| / moveSpeed`（巡逻 1×，追击 1.5×） |

| 状态 | 片段 | 帧数 | 时长 | 循环 |
|---|---|---|---|---|
| Idle | `SkeletonIdle.anim` | 11 | 0.917s | ✅ |
| Walk | `SkeletonWalk.anim` | 13 | 1.083s（播放速度随 `walkSpeed` 变化） | ✅ |
| Attack | `SkeletonAttack.anim` | 18 | 片段 1.500s，State Speed 1.25；命中帧 7（实际 0.467s），1.25s 事件收招（实际 1.0s） | ❌ |
| Dead | `SkeletonDead.anim` | 15 | 1.250s | ❌ |

过渡：

- `AnyState → Dead`（`isDead == true`，优先级最高）
- `AnyState → Attack`（`isAttacking == true`）
- `Idle ↔ Walk`（`isMoving`）
- `Attack → Idle`（`isAttacking == false` 立即退出，另有 Exit Time 兜底）

> `isAttacking` 只在 `AttackOver()` 切走状态后才变 false，所以动画不会被提前切断；攻击片段在 1.25s（第 15 帧，收招后段 2 帧不再等待）挂了 `AnimationTrigger` 事件，由挂在 Animator 同物体上的 `EnemyAnimEvents` 转发给 `Enemy_Skeleton.AttackOver()`。命中帧 `AttackHitTrigger` 在第 7 帧 0.583s（大挥砍弧线），按 State Speed 1.25 实际 0.467s。

---

## 攻击判定与受击 / 死亡

### 命中判定

双方都采用「动画事件 + OverlapCircle」：在攻击动画的命中帧放 `AttackHitTrigger` 事件，由 `PlayerAnimEvents` / `EnemyAnimEvents` 转发给 `Player.AttackHit()` / `Enemy_Skeleton.AttackHit()`，在攻击者朝向前方取判定圆心，用 `Physics2D.OverlapCircleAll` 找对方并调用 `TakeDamage(damage, attackerX)`。

| 攻击 | 命中帧时间 | 判定圆心（相对自身） | 半径 | 伤害 |
|---|---|---|---|---|
| PlayerAttack1 | 0.367s | 朝向 × 0.8，y + 0.1 | 0.9 | 1 |
| PlayerAttack2 | 0.117s | 同上 | 0.9 | 1 |
| PlayerAttack3 | 0.367s | 同上 | 0.9 | 1 |
| Skeleton Attack | 0.583s（第 7 帧；Speed 1.25 下实际 0.467s） | 朝向 × 0.7，y + 0.1 | 0.9 | 1 |

- 玩家每次挥砍用 `HashSet<Enemy_Skeleton>` 记录已命中目标，进入 `PlayerAttackState` 时清空，同一次攻击不会重复扣血
- 所有层都参与 `OverlapCircleAll`，再用 `GetComponentInParent<Player / Enemy_Skeleton>()` 过滤，不依赖额外 Layer 配置

### 血量与受击

| 项 | Player | Enemy_Skeleton |
|---|---|---|
| 最大生命 | 3 | 3 |
| 受击僵直 | 0.34s | 0.25s |
| 击退（x, y） | (6, 5) | (3, 2) |
| 无敌时间 | 1.0s（期间闪烁） | 0.4s（受击后冷却，期间白光闪烁） |
| 受击表现 | 播放 `PlayerHurt` 动画（`Player_Graphics_37–40`，即图中第 38–41 帧）+ 红白闪烁 + 击退 | 不播受击动画；取消当前攻击 + 击退 + 0.25s 僵直（动画回落到 Idle）；命中瞬间纯白闪光 0.08s，随后 0.4s 受击冷却以白光闪烁表示 |

- 骷髅受击冷却期间 `TakeDamage()` 直接返回，不会重复扣血或重置硬直
- 骷髅的纯白闪光由自定义 sprite shader `Assets/Resources/SpriteWhiteFlash.shader` 实现：`_FlashAmount = 1` 时把精灵 RGB 替换为纯白、保留 alpha；`Enemy_Skeleton.Start()` 用 `Resources.Load<Shader>("SpriteWhiteFlash")` 创建材质实例并替换 SpriteRenderer 的 sharedMaterial。`hitFlashDuration`（默认 0.08s）是命中瞬间的纯白闪光，之后才是 `invincibleDuration`（0.4s）的闪烁无敌帧
- 玩家无敌期间再次受击会被直接忽略
- 受击状态下不响应移动 / 跳跃 / 冲刺 / 攻击输入
- 玩家受击动画由 `PlayerAC` 的 `isHurt` 参数驱动：`AnyState → PlayerHurt`，`isHurt == false` 时 `PlayerHurt → Playeridol`；`AnyState → Jump/Fall` 额外要求 `isHurt == false`，避免击退腾空时受击动画被跳跃/下落动画覆盖
- 受击期间 `FlipController()` 不翻转朝向：角色朝左/朝右被击中时保持原朝向，`PlayerHurt` 动画按当前朝向镜像播放（不会因为击退反向而把角色翻过去）；另外 `PlayerHurtState.Exit()` 会把水平击退速度清零（`p.SetVelocity(0f, p.RB.velocity.y)`），否则硬直结束切回 Idle 的那一帧状态已经不是 `PlayerHurtState`，残留的 `rb.velocity.x` 仍会让 `FlipController()` 把角色翻向被击退的方向。受击结束后主动按反方向移动时仍会正常转身
- 攻击期间（`PlayerAttackState`）`FlipController()` 同样锁定朝向：骷髅处于无敌、恢复后继续朝玩家移动时，会把质量只有 1 的玩家顶动，速度反向不再导致攻击中的玩家自动转身（否则第三段的攻击判定会翻到背后）

### 死亡

| 项 | Player | Enemy_Skeleton |
|---|---|---|
| 死亡片段 | `PlayerDeath.anim`（`Player_Graphics_26–36`，11 帧 / 0.917s） | `SkeletonDead.anim`（15 帧 / 1.25s） |
| 处理 | `PlayerDeadState`：速度清零、`rb.simulated = false`、关闭碰撞体；2s 后重载当前场景 | `SkeletonDeadState`：进入时即停止刚体、关闭碰撞体（玩家可自由移动/攻击），死亡动画播完（1.25s）后 `Destroy` |
| Animator | `AnyState → PlayerDead`（`isDead == true`，AnyState 第一位） | `AnyState → Dead`（`isDead == true`，AnyState 第一位） |

> 玩家死亡时 `AnimatorControllers()` 会把 `isGrounded` 强制写为 `true`，避免 AnyState 的 `Jump/Fall` 过渡覆盖 `PlayerDead` 动画。敌人死亡后碰撞体被关闭，`OverlapCircle` 不再命中它。

> 敌人只在**死亡**时按方向展示死亡动画：`Enemy_Skeleton.TakeDamage()` 在血量 ≤ 0 时先调用 `FaceAttacker(attackerX)`，让敌人转向攻击者所在方向，`SkeletonDead.anim` 再通过根物体的 `Flip()` 旋转镜像播放（默认朝右、向后倒；朝左时镜像）。非致命受击不改变朝向。

---

## 碰撞与物理调整（重点）

### 刚体配置

| 对象 | Body Type | Mass | Gravity Scale | 其他 |
|---|---|---|---|---|
| Player | Dynamic | 1 | 3.5 | Linear Drag 1、冻结旋转、Interpolate、Continuous |
| Enemy_Skeleton | Dynamic | **1000** | 4 | Linear Drag 0、冻结旋转、Interpolate、Continuous |
| 地面方块 | Kinematic | 1 | 0 | 仅作为平台，Layer = Ground |

- 玩家和敌人都用 `CapsuleCollider2D`
- 玩家物理材质 `SlippyMat`（friction = 0），避免贴墙时被“粘住”
- 敌人**没有**挂物理材质

### 问题：玩家会把小怪推走

最初玩家和小怪质量都是 1，两者都是 Dynamic 刚体。玩家走路/冲刺撞上去时，接触冲量按质量均分，小怪会被顶开，严重时会被挤进墙里或地面里。

### 尝试 1：直接忽略碰撞（已放弃）

```csharp
// 旧方案：运行时不产生任何碰撞
Physics2D.IgnoreCollision(playerCollider, enemyCollider);
```

结果是“推不动了”，但玩家会**直接穿过小怪**。因为需求是“小怪要能挡住玩家”，这个方案不符合，已删除。

> 2D 物理没有“单侧碰撞”，无法做到“挡住但不被推动”的碰撞体组合，所以只能从质量或刚体类型入手。

### 最终方案：把敌人的质量调大

把小怪 `Rigidbody2D.mass` 设为 **1000**（玩家为 1）：

- 接触冲量按质量反比分配，约 99.9% 的位移落在玩家身上 → **玩家被挡住**
- 小怪每帧的位移量级约 `1e-4` 格，肉眼不可见 → **玩家推不动**
- 小怪自己的移动是脚本直接写 `rb.velocity`，与质量无关 → **巡逻/追击速度完全不变**
- 重力加速度与质量无关 → **落地、掉落行为不变**

这个值保存在场景里（`Enemy_Skeleton` 的 `Rigidbody2D → Mass`），要更“死沉”可以继续加到 5000 / 10000；如果发现小怪走动时把玩家顶得太厉害，可以降到 100~300。

### 为什么不用 Kinematic 刚体

Kinematic 刚体不受重力、也完全推不动，看似更彻底，但本项目的敌人：

- 出生位置比地面略高，需要靠重力自然落地
- 巡逻/追击依赖速度积分与地面射线

改成 Kinematic 就得手写重力、贴地吸附和落地检测，改动远大于“调质量”，因此没有采用。

### 地面 / 墙体检测

`Entity.CollisionChecks()` 每帧做地面与墙体检测。地面用「中心 + 左右脚边」三条向下射线（左右偏移 = 碰撞体半宽 × 0.9）：

```csharp
Vector2 origin = groundCheck.position;
float halfWidth = bodyCollider != null ? bodyCollider.bounds.extents.x * 0.9f : 0f;

isGrounded = Physics2D.Raycast(origin, Vector2.down, groundCheckDistance, whatIsGround)
          || Physics2D.Raycast(new Vector2(origin.x - halfWidth, origin.y), Vector2.down, groundCheckDistance, whatIsGround)
          || Physics2D.Raycast(new Vector2(origin.x + halfWidth, origin.y), Vector2.down, groundCheckDistance, whatIsGround);

isWallDetected = Physics2D.Raycast(wallCheck.position, Vector2.right,
                                   wallCheckDistance * facingDirection, whatIsGround);
```

- 之前只有中心一条射线：站在平台靠左/靠右的边缘时，胶囊体仍被平台托住，但中心射线可能已经落到平台外 → `isGrounded` 误变 false → AnyState 的 `Jump/Fall` 过渡把动画切走（并影响边缘处起跳/攻击输入）。改成只要中心或左右脚边任意一点踩着地面就算 `isGrounded`
- `bodyCollider` 从 `Player` 移到 `Entity` 基类，`Start()` 里统一 `GetComponent<Collider2D>()`，玩家/敌人共用
- 渲染顺序：玩家 SpriteRenderer `sortingOrder = 10`、骷髅 `5`、平台/地面 `0`（都在 Default Sorting Layer 内）。之前都为 0 时平台贴图（两端石柱）可能盖住站在边缘的玩家，现在角色始终绘制在平台/地面前面
- `groundCheck` / `wallCheck` 是角色下的空物体，位置由 Inspector 指定
- `Entity.Start()` 会校验 `wallCheck` 必须是自身或子物体，否则回退到 `transform`：之前玩家的 `wallCheck` 误填成了敌人的子物体，敌人死亡销毁后玩家会在 `Entity.CollisionChecks()` 抛 `MissingReferenceException`，卡住移动/攻击等后续动作
- 玩家和敌人共用这套逻辑，具体距离在各自组件上配置
- Scene 视图里可以直观看到两条检测线（`OnDrawGizmos`）；`Entity.OnDrawGizmos()` 与 `Enemy_Skeleton.OnDrawGizmos()` 开头都有 `if (Application.isPlaying) return;`，所以进入 Play 后会隐藏地面/墙体检测线和蓝色的骷髅侦察范围线（Game 视图开着 Gizmos 也不显示），只在编辑器的 Scene 视图保留辅助线

小怪的额外检测：

```csharp
playerHit = Physics2D.Raycast(transform.position, Vector2.right,
                              playerCheckDistance * facingDirection, whatIsPlayer);
```

- 蓝色 Gizmo 线 = 视野范围

### 碰撞体与精灵对齐

- 贴图按 **16 PPU** 导入，单帧 24×32 → 世界尺寸 1.5 × 2
- 敌人胶囊碰撞体约 0.99 × 1.62，精灵是它的子物体，`localPosition = (0.26, 0.11)`
- 如果出现“脚陷进地里”或“悬空”，优先调精灵子物体的 `localPosition`，或调 `CapsuleCollider2D` 的 `Offset / Size`

### 调参速查

| 需求 | 改哪里 |
|---|---|
| 小怪更难点动 | `Rigidbody2D.Mass` 1000 → 5000 |
| 小怪走动时别把玩家顶飞 | `Mass` 降到 100~300 |
| 攻击起手更远/更近 | `Enemy_Skeleton.attackRange`（默认 1.2） |
| 两次攻击之间的间隔 | `attackCooldown`（默认 0.75s）：每次攻击结束（`AttackOver`）时重置计时，所以收招后会有 0.75s 间隔 |
| 视野更远 | `playerCheckDistance`（默认 4） |
| 玩家血量 / 攻击力 | `Player.maxHealth`（3）/ `Player.attackDamage`（1） |
| 敌人血量 / 攻击力 | `Enemy_Skeleton.maxHealth`（3）/ `Enemy_Skeleton.attackDamage`（1） |
| 攻击判定圆心 / 半径 | `attackOffset` / `attackRadius` |
| 骷髅受击僵直 / 受击冷却 | `Enemy_Skeleton.hurtDuration`（0.25s）/ `invincibleDuration`（0.4s，白光闪烁） |
| 骷髅命中纯白闪光时长 | `Enemy_Skeleton.hitFlashDuration`（默认 0.08s） |

---

## 动画资源与切片

| 贴图 | 原始尺寸 | 帧数 | 单帧 |
|---|---|---|---|
| Skeleton Idle.png | 264 × 32 | 11 | 24 × 32 |
| Skeleton Walk.png | 286 × 33 | 13 | 22 × 33 |
| Skeleton Attack.png | 774 × 37 | 18 | 43 × 37 |
| Skeleton Dead.png | 495 × 32 | 15 | 33 × 32 |
| Player_Graphics.png（受击 37–40 / 死亡 26–36） | 414 × 748 | 99（其中 4 帧用于 PlayerHurt、11 帧用于 PlayerDeath） | 69 × 44 |

- 全部设为 `Sprite (2D and UI)`、`Multiple`、`Point` 过滤、不压缩
- 动画片段统一 12 fps，按帧序列写 `SpriteRenderer.m_Sprite` 的 PPtr 曲线
- `Attack` 片段 1.25s 处有一个 `AnimationTrigger` 动画事件（命中帧 0.583s 处是 `AttackHitTrigger`）
- `PlayerAttack1/2/3` 与 `SkeletonAttack` 的命中帧有 `AttackHitTrigger` 动画事件
