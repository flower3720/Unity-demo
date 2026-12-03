# 2D 横版动作游戏 Demo

基于 **Unity 2022.3 LTS** 开发的 2D 横版动作游戏原型：玩家可移动、跳跃、冲刺与三段连击；场景中的骷髅敌人由**手写有限状态机（FSM）**驱动，发现玩家后追击，进入攻击范围后挥砍。

## 演示

**玩家动作** —— 移动 / 跳跃 / 冲刺 / 三段连击

![玩家动作演示](docs/player-demo.gif)

**小怪 AI** —— 巡逻 → 发现玩家 → 追击 → 进入攻击范围挥砍

![小怪 AI 演示](docs/demo.gif)

> 均为实际运行画面录制。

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
│  └─ Material/SlippyMat.physicsMaterial2D
├─ Packages/manifest.json
└─ ProjectSettings/
```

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
- `Entity` 基类在 `Start()` 里创建 `new FSM.StateMachine()`，玩家/敌人各自持有一个实例
- `Player` / `Enemy_Skeleton` 在 `Start()` 里用 `stateMachine.Initialize(...)` 注入初始状态
- 每个状态是独立类，切换时 `Exit → 赋值 → Enter`

### 玩家状态机

```
PlayerGroundedState（抽象基类，统一处理跳跃/冲刺/攻击输入）
├─ PlayerIdleState
└─ PlayerMoveState

PlayerDashState
PlayerAttackState
```

| 状态 | 进入 | 行为 | 退出 |
|---|---|---|---|
| Idle | 初始 / 松开方向键 | 水平速度归零 | 有输入 → Move |
| Move | 有方向输入 | `XInput * moveSpeed` | 无输入 → Idle |
| Dash | `LeftShift` 且冷却好 | 固定速度冲刺 0.25s，冷却 0.5s | 计时结束 → Move/Idle |
| Attack | `Mouse0` | 停下，播放攻击动画 | 动画末帧事件 → 连招判断 |

连击由 `comboCounter` + 动画事件驱动：攻击片段末尾触发 `AnimationTrigger` → `Player.AttackOver()`，若期间按过鼠标（0.15s 输入缓冲）则接下一段，否则回 Idle。

### 敌人状态机

```
Enemy_Skeleton（持有 FSM.StateMachine）
├─ SkeletonPatrolState
├─ SkeletonChaseState
└─ SkeletonAttackState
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
| **Chase** | 发现玩家 | 以 `moveSpeed × 1.5` 追击（保持朝向） | 丢失玩家 → Patrol；距离 ≤ `attackRange` 且冷却结束 → Attack |
| **Attack** | 在攻击范围内且冷却结束 | 水平速度归零，播放攻击动画（18 帧 / 1.5 秒），**期间不响应玩家离开** | 动画末帧事件 `AttackOver()`：玩家仍在 → Chase，否则 → Patrol |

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

| 状态 | 片段 | 帧数 | 时长 | 循环 |
|---|---|---|---|---|
| Idle | `SkeletonIdle.anim` | 11 | 0.917s | ✅ |
| Walk | `SkeletonWalk.anim` | 13 | 1.083s | ✅ |
| Attack | `SkeletonAttack.anim` | 18 | 1.500s | ❌ |

过渡：

- `AnyState → Attack`（`isAttacking == true`）
- `Idle ↔ Walk`（`isMoving`）
- `Attack → Idle`（`isAttacking == false` 立即退出，另有 Exit Time 兜底）

> `isAttacking` 只在 `AttackOver()` 切走状态后才变 false，所以动画不会被提前切断；攻击片段末帧（1.417s）挂了 `AnimationTrigger` 事件，由挂在 Animator 同物体上的 `EnemyAnimEvents` 转发给 `Enemy_Skeleton.AttackOver()`。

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

`Entity.CollisionChecks()` 每帧做两条射线：

```csharp
isGrounded = Physics2D.Raycast(groundCheck.position, Vector2.down,
                               groundCheckDistance, whatIsGround);
isWallDetected = Physics2D.Raycast(wallCheck.position, Vector2.right,
                                   wallCheckDistance * facingDirection, whatIsGround);
```

- `groundCheck` / `wallCheck` 是角色下的空物体，位置由 Inspector 指定
- 玩家和敌人共用这套逻辑，具体距离在各自组件上配置
- Scene 视图里可以直观看到两条检测线（`OnDrawGizmos`）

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
| 两次攻击之间的间隔 | `attackCooldown`（默认 1；大于 1.5 才会出现停顿） |
| 视野更远 | `playerCheckDistance`（默认 4） |

---

## 动画资源与切片

| 贴图 | 原始尺寸 | 帧数 | 单帧 |
|---|---|---|---|
| Skeleton Idle.png | 264 × 32 | 11 | 24 × 32 |
| Skeleton Walk.png | 286 × 33 | 13 | 22 × 33 |
| Skeleton Attack.png | 774 × 37 | 18 | 43 × 37 |

- 全部设为 `Sprite (2D and UI)`、`Multiple`、`Point` 过滤、不压缩
- 动画片段统一 12 fps，按帧序列写 `SpriteRenderer.m_Sprite` 的 PPtr 曲线
- `Attack` 片段末尾（1.417s）有一个 `AnimationTrigger` 动画事件

> `Assets/Graphics` 里还留着 `Skeleton Hit / Dead / React` 三张贴图，本轮没有使用（对应的动画片段已删除）。

---

## 已知限制 / TODO

- 玩家没有生命值，敌人攻击**不造成伤害**（`onAttackHit` 之类的伤害链路本轮未实现）
- 敌人没有受击 / 死亡状态（对应片段已删除）
- 敌人攻击动画期间不会转向；如果玩家绕到背后，小怪会继续挥砍到动作结束
- 玩家的 `wallCheck` 引用的是敌人子物体的 WallCheck（`wallCheckDistance = 0`，当前无影响），后续可以修正
- 状态对象每次切换都 `new`，可后续改为复用/池化
- 无 UI、音效、多关卡、存档

### 后续扩展建议

- **加伤害**：玩家攻击时用 `Physics2D.OverlapCircle` 找敌人，调用敌人的 `TakeDamage`；敌人攻击同理（不要再改 `IgnoreCollision`，用 Overlap 查询不受影响）
- **加受击/死亡**：恢复 `SkeletonHitState / SkeletonDeadState` 与对应片段即可，状态机接口已经支持
- **多敌人**：每个敌人各自持有 StateMachine 和 Animator，互不干扰

---

## Git 说明

- `.gitignore` 已排除 `Library/`、`Temp/`、`Logs/`、`obj/`、`UserSettings/`、`*.csproj`、`*.sln` 等生成物
- **`Assets/` 下所有 `.meta` 必须一起提交**，否则 Unity 会重新分配 GUID，场景和动画引用会丢失
- 不要忽略 `Assets/`、`Packages/`、`ProjectSettings/`
- 建议提交前关闭 Unity，避免提交到一半的临时文件

```powershell
git add .
git commit -m "docs: add README"
git push
```
