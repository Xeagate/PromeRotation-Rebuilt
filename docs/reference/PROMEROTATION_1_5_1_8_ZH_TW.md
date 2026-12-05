# PromeRotation 開發參考手冊

> 本文件依使用者提供的〈PromeRotation 開發參考手冊〉轉為繁體中文，所述版本為 **PromeRotation v1.5.1.8**。這是第三方 PR 參考資料，不是 XaiverRotation 的 API 或支援承諾，也不是新的上游官方文件。
>
> 若要在 XaiverRotation 中開發或匯入，請先看 [Xaiver × PromeRotation 整合指南](../PROMEROTATION_INTEGRATION_ZH_TW.md)。程式碼區塊是上游示意，不加入建置或執行；PR 的 API 拼字與外部成員（如 `BardSkill` 範例）沿用來源檔，請勿把繁簡轉換套在 API 名稱、資料鍵或列舉上。
>
> 上游資料：[PromeRotation-Docs](https://github.com/PromeRotation/PromeRotation-Docs) · [RotationTemplate](https://github.com/PromeRotation/RotationTemplate)。第三方內容的權利仍屬原作者。


> 適用於 PromeRotation v1.5.1.8  
> 整合自指令碼 API、宿主 API 總結、Helper 速查及 ACR 開發文件


## 目錄

- [一、概述](#pr-overview)
- [二、指令碼系統（IRunningScript）](#pr-scripting)
    - [2.1 快速開始](#pr-2-1)
    - [2.2 核心執行環境 IScriptContext](#pr-2-2)
    - [2.3 動作 API](#pr-2-3)
    - [2.4 條件 API](#pr-2-4)
    - [2.5 目標選擇器](#pr-2-5)
    - [2.6 移動系統](#pr-2-6)
- [三、宿主核心 API（ACR 開發基礎）](#pr-core)
    - [3.1 Core 靜態類別](#pr-3-1)
    - [3.2 GameData 靜態類別](#pr-3-2)
    - [3.3 PAction 與列舉](#pr-3-3)
    - [3.4 PromeSettings 全域設定](#pr-3-4)
    - [3.5 HackSettings 行為開關](#pr-3-5)
    - [3.6 介面契約](#pr-3-6)
    - [3.7 擴充方法](#pr-3-7)
    - [3.8 輔助類別（Helpers）總覽](#pr-3-8)
    - [3.9 管理器（Managers）](#pr-3-9)
    - [3.10 Timeline 節點系統](#pr-3-10)
    - [3.11 其他系統](#pr-3-11)
- [四、Helper API 速查表](#pr-helper-quick-reference)
- [五、ACR 開發指南](#pr-acr)
    - [5.1 載入規則與專案配置](#pr-5-1)
    - [5.2 實現 IRotation 入口](#pr-5-2)
    - [5.3 決策解析器 IDecisionResolver](#pr-5-3)
    - [5.4 GCD / oGCD 排程機制](#pr-5-4)
    - [5.5 QT 開關](#pr-5-5)
    - [5.6 Hotkey](#pr-5-6)
    - [5.7 Timeline 節點提供者 IJobNodeProvider](#pr-5-7)
    - [5.8 起手 IOpener](#pr-5-8)
    - [5.9 事件處理 IRotationEventHandler](#pr-5-9)
    - [5.10 除錯狀態](#pr-5-10)
    - [5.11 開發實務建議](#pr-5-11)
    - [5.12 開發步驟與疑難排解清單](#pr-5-12)
- [附錄：常用列舉參考](#pr-enums)


<a name="pr-overview"></a>

## 一、概述

PromeRotation（簡稱 PR）是一個 FFXIV 戰鬥外掛，提供兩套指令碼/自動化體系：

1. **指令碼系統**（基於 `IRunningScript`）——適合編寫一次性任務或簡單的自動化指令碼，使用 `IScriptContext` 上下文，提供動作、條件、目標選擇等能力。
2. **ACR 系統**（基於 `IRotation`）——用於開發完整的職業戰鬥迴圈（ACR），支援 GCD/oGCD 決策、起手、QT、Timeline 節點、Hotkey 等高階功能。

本文件整合了這兩套體系的 API 參考以及 ACR 開發的全流程指南，方便開發者快速上手。


<a name="pr-scripting"></a>

## 二、指令碼系統（IRunningScript）

指令碼系統適用於輕量級自動化任務，指令碼類實現 `IRunningScript` 介面，由 PR 框架載入並驅動。

<a name="pr-2-1"></a>

### 2.1 快速開始

```csharp
    using System;
    using System.Numerics;
    using PromeRotation.Core;
    using PromeRotation.Helpers;
    using PromeRotation.Scripting;
    using PromeRotation.Timeline.Actions;
    using PromeRotation.Timeline.Conditions;

        public class MyScript : IRunningScript
    {
        private bool _finished;

       public void OnStart(IScriptContext ctx)
       {
        _finished = false;
            ctx.Log("[指令碼] 開始執行");
        }

        public void OnUpdate(IScriptContext ctx, float deltaTime)
       {
            if (_finished) return;
        var me = ctx.GetMe();
        if (me == null) return;

        ctx.Log($"[指令碼] 玩家: {me.Name}, HP: {me.CurrentHp}/{me.MaxHp}");

        // 執行你的邏輯，完成後設定 _finished = true
        _finished = true;
    }

    public bool IsFinished(IScriptContext ctx) => _finished;

    public void OnStop(IScriptContext ctx)
    {
        ctx.Log("[指令碼] 執行結束");
    }
}
```

<a name="pr-2-2"></a>

### 2.2 核心執行環境 IScriptContext
IBattleChara? GetMe() —— 獲取本地玩家物件。

void Log(string message) —— 輸出普通記錄。

void LogError(string message) —— 輸出錯誤記錄。

<a name="pr-2-3"></a>

### 2.3 動作 API
所有動作類位於 PromeRotation.Timeline.Actions 名稱空間，實現 IAction 介面。

技能執行：

EnqueueSkillAction(actionId, type, target, highPriority) —— 將技能加入佇列。

ForceUseSkillAction(actionId, type, target) —— 強制立即使用技能。

EnqueueLocationAction(actionId, type, target, highPriority, x, y, z) —— 將地面目標技能加入佇列。

ForceUseLocationAction(actionId, type, target, x, y, z) —— 強制地面技能。

佇列控制：

ClearAllQueuesAction() —— 清空所有佇列。

目標控制：

SetTargetAction(targetType, targetId) —— 設定目標。

SetTargetSelectorModeAction(mode) —— 設定自動選目標模式。

角色控制：

HeadingControlAction(mode, angle) —— 面向控制。

ToggleAcrAction(mode) —— 切換 ACR 狀態。

其他：

UsePotionAction(mode) —— 使用爆發藥。

ExecuteCommandAction("/command") —— 執行遊戲命令。

CustomLogAction("message") —— 自定義記錄。

TriggerQtAction("QT名稱", true) —— 觸發 QT。

BatchTriggerQtAction(qtStateList) —— 批次觸發 QT。

GreenMoveToPositionAction(x, y, z, wait, ignoreY) —— 移動到位置。

TeleportToPositionAction(x, y, z) —— 傳送到位置。

組合動作：

```csharp
var actions = new List<IAction>
{
    new ClearAllQueuesAction(),
    new EnqueueSkillAction(100u, 0, 0, false),
    new CustomLogAction("組合完成")
};
```
<a name="pr-2-4"></a>

### 2.4 條件 API
條件類位於 PromeRotation.Timeline.Conditions，實現 ICondition。

HasBuffFriendlyCondition(buffId, targetType, negate) —— 檢查是否擁有 Buff。

BuffTimeFriendlyCondition(buffId, targetType, compare, threshold, immediate) —— 檢查 Buff 剩餘時間。

InCombatCondition() —— 是否戰鬥中。

CountdownCondition() —— 是否在倒計時中。

SkillCooldownCondition(actionId, compare, threshold, immediate) —— 技能冷卻。

CastStartCondition(actionId, immediate) —— 詠唱開始。

ActionEffectCondition(actionId, immediate) —— 動作效果。

ChatLogCondition(pattern, immediate) —— 聊天記錄匹配。

WeatherCondition(weatherId, negate) —— 天氣。

PlayerPositionCondition(mode, compare, value, x, y, z, range, ignoreY) —— 位置檢查。

TargetSelectableCondition(baseId, expectSelectable, immediate) —— 目標是否可選。

條件組合：

```csharp
var conditions = new List<ICondition>
{
    new InCombatCondition(),
    new HasBuffFriendlyCondition(775, targetType, false)
};
```
<a name="pr-2-5"></a>

### 2.5 目標選擇器
SelectorModeType 列舉（常用）：

Closest —— 最近目標

Manual —— 手動

其他：Farthest, LowestHp, HighestHp 等。

使用：

```csharp
var setMode = new SetTargetSelectorModeAction(SelectorModeType.Closest);
var setTarget = new SetTargetAction(default(TargetSelectionType), 0u);
```
<a name="pr-2-6"></a>

### 2.6 移動系統
GreenMovePoint 用於多點路徑：

```csharp
var point = new GreenMovePoint(
    position: new Vector3(100f, 0f, 100f),
    tolerance: 1f,
    speedMultiplier: 1f,
    ignoreY: false,
    maxCastWaitMs: 5000,
    waitForQueuedCast: true
);
```
<a name="pr-core"></a>

## 三、宿主核心 API（ACR 開發基礎）
此部分描述開發完整 ACR 所需的核心型別與介面。

<a name="pr-3-1"></a>

### 3.1 Core 靜態類別
static IBattleChara? Me —— 本地玩家，可能為 null。

static IBattleChara? Target —— 當前選中的目標。

static void SetTarget(IBattleChara? target) —— 設定目標。

<a name="pr-3-2"></a>

### 3.2 GameData 靜態類別
static bool WillMove { get; set; } —— 移動標誌（讀）。

static bool TpMove { get; set; } —— 瞬移標誌。

static bool IsInCombat() —— 是否戰鬥中。

static float GetCountdown() —— 倒計時剩餘秒數。

static uint Weather —— 當前天氣 ID。

static bool IsPlayerOccupied() —— 是否被佔用（不可操作）。

static uint GetBestPotionId() —— 最佳爆發藥 ID。

static float GetCurrentMeleeRange() —— 近戰攻擊距離（含 hack）。

static float GetCurrentAttackRange(float range) —— 校正後的技能距離。

static bool IsIn120() —— 是否處於 2 分鐘爆發視窗（含藥）。

static bool IsInPure120() —— 排除藥，僅團隊 buff。

<a name="pr-3-3"></a>

### 3.3 PAction 與列舉
PAction(actionId, type, target) 是技能執行的最小單元。

ActionId / Type / Target —— 只讀。

bool RequiresVerification —— 是否等待命中驗證（起手用）。

uint NetworkTid —— 指定網路目標 ID。

bool IsLocationAction / Vector3 Position —— 地面技能專用。

列舉：

ActionType：Gcd, OffGcd, Item, LimitBreak

ActionTargetType：Self, Target, TargetOfTarget, FocusTarget, MouseOver, LowestHealthPartyMember, PartyMember2…PartyMember8

<a name="pr-3-4"></a>

### 3.4 PromeSettings 全域設定
單例 PromeSettings.Instance：

HackSettings Hacks { get; } —— 行為開關。

AcrState EnableAcr { get; set; } —— ACR 總開關（Off / Hold / On）。

bool OpenerHasBeenExecuted { get; set; } —— 起手執行標誌（脫戰復位）。

SelectorModeType TargetSelectorMode { get; set; } —— 自動選目標模式。

Dictionary<string,bool> QuickToggles { get; } —— QT 字典。

void AddQt(string key, bool defaultValue) —— 註冊 QT。

bool GetQt(string key) / void SetQt(string key, bool value) —— 讀寫 QT。

void ClearQts() —— 清空 QT（載入新職業時呼叫）。

<a name="pr-3-5"></a>

### 3.5 HackSettings 行為開關
bool IncreaseAttackRange —— 擴大攻擊距離。

bool ShowGroundCircle / GroundCircleRainbow —— 地面圈顯示。

bool NoActionMoveEnabled —— 移動施法。

bool GcdWaitForNetworkPacket / OgcdWaitForNetworkPacket —— 等待網路回包。

bool EnableUalLogs / EnableAepLogs —— 除錯記錄。

bool DevMode —— 開發者模式。

bool ShowGreenMoveDebug / GreenMoveUseGameQueue —— 移動除錯。

SerializableVector2 FloatingIconPosition —— 懸浮圖示位置。

<a name="pr-3-6"></a>

### 3.6 介面契約
IRotation —— ACR 主入口
```csharp
public interface IRotation
{
    string RotationName { get; }
    uint JobId { get; }
    PAction? NextGcd();
    PAction? NextOffGcd();
    void UpdateDebugStatus();
    IOpener? GetOpener();
    IRotationEventHandler GetEventHandler();
    void DrawSettings();
    void DrawQTs();
}
```
需配合 [RotationMetadata(jobId, rotationName)] 特性。

IDecisionResolver —— 決策單元
```csharp
public interface IDecisionResolver
{
    CheckResult Check();      // 判斷條件是否滿足
    PAction GetAction();      // 返回技能
}
CheckResult(bool Success, string Message) —— 失敗原因寫在 Message 中。
```
IOpener —— 起手
```csharp
public interface IOpener
{
    string OpenerName { get; }
    List<PAction> InCombatSequence { get; }          // 進戰後固定序列
    void InitializeCountdown(CountDownHandler handler); // 倒計時預讀
}
CountDownHandler 提供 AddAction(int ms, PAction) 和 AddAction(int ms, Func<PAction>)。
```
IRotationEventHandler —— 事件回呼
```csharp
public interface IRotationEventHandler
{
    void OnUpdate();                 // 每影格
    void OnOutOfBattleUpdate();      // 脫戰每影格
    void OnBattleStarted();          // 進戰瞬間
    void OnBattleUpdate();           // 戰鬥中每影格
    void OnBattleEnded();            // 脫戰/團滅/通關
    void OnTerritoryChanged(ushort territoryId); // 切區
}
```
中繼資料（靜態屬性）
ACR 類別可暴露以下靜態屬性供框架透過反射讀取：

static IReadOnlyDictionary<string, bool> QtList —— QT 列表（名→預設值）。

static IReadOnlyDictionary<string, Type> Openers —— 起手模板（名→型別）。

static IJobNodeProvider? NodeProvider —— Timeline 職業節點提供者（可選）。

<a name="pr-3-7"></a>

### 3.7 擴充方法
BattleCharaExtensions（this IBattleChara）
bool HasStatus(uint statusId)

int GetStatusStackCount(uint statusId)

float GetStatusLeftTime(uint statusId)

float DistanceToMe()

Vector2 PositionXY()

bool IsPlayer()

bool IsEnemy()

bool CanUseAttackActionOn()

SkillExtensions（this uint actionId）
float GetActionCooldown()

uint GetAdjustedActionId()

float GetActionCharges()

float GetActionRecastTime()

float GetActionRecastTimeElapsed()

bool IsActionHighlighted()

<a name="pr-3-8"></a>

### 3.8 輔助類別（Helpers）總覽
所有 Helper 位於 PromeRotation.Helpers。

StatusHelper
HasStatus(IBattleChara c, uint id)

GetStatusStack(IBattleChara c, uint id)

GetStatusLeftTime(IBattleChara c, uint id)

TargetHelper
Positional GetTargetPositional() —— 身位。

bool HasPositionalRequirement(IBattleChara c)

Vector3 GetStancePoint(IBattleChara t, Positional s)

uint EnemyIn5m() / EnemyInRange(float range)

uint EnemyInRangeTarget(IBattleChara? t, float range)

IBattleChara? FindNpcByBaseId(uint baseId)

List<IBattleChara> FindNpcsByBaseId(uint baseId)

bool IsAllBossUntargetable()

PosHelper
bool IsWithinRange(Vector3 cur, Vector3 tgt, float range, bool ignoreY = true)

Vector3 ScreenToWorld()

PartyHelper
List<IBattleChara> GetParty()

List<IBattleChara> GetUIParty()

MathHelper
double θ(float x1, float y1, float x2, float y2) —— 方位角。

double θVector2(Vector2 a, Vector2 b)

double NormalizeAngle(double angle)

Vector3 Round(this Vector3 v, int dot)

ActionHelper
GCD：GetGcdTotal(), GetGcdElapsed(), GetGcdRemain(), GetGcdIsActive()

動畫鎖：GetAnimationLock(), SetAnimetionLock()

連擊：GetComboLeftTime(), GetLastComboID()

詠唱：GetCastTimeTotal(), GetCastTimeElapsed(), GetCastTimeRemain()

技能查詢：GetActionCooldown(uint id), GetActionCharges(uint id), GetActionRecastTime(uint id), GetActionRecastTimeElapsed(uint id), GetMaxCharges(uint id), GetAdjustedActionId(uint id), IsActionHighlighted(uint id)

地面技能：UseActionLocation(uint id, ulong targetId, Vector3 pos)

滑鼠位置：GetCursorPosition()

CastHelper
int GetActionCast100Ms(uint id) —— 詠唱時間（100ms 單位）。

double GetAdjustedRemainingCastMs()

bool ShouldWaitForCast(DateTime startUtc, int allowedDelayMs)

LimitBreakHelper
uint GetLimitBreakCharge() —— 充能段數（0=Lv1, 1=Lv2, 2=Lv3）。

uint GetLimitBreakActionId()

ItemHelper
uint GetItemCountInInventory(uint itemId, bool isHq)

IconHelper
IDalamudTextureWrap? GetGameIcon(uint iconId)

IDalamudTextureWrap? GetActionIcon(uint actionId)

IDalamudTextureWrap? GetStatusIcon(uint statusId)

IDalamudTextureWrap? GetJobIcon(uint jobId)

IDalamudTextureWrap? GetDamageTypeIcon(DamageIconType type)

IDalamudTextureWrap? GetIconFromPath(string path)

HintHelper
void ShowToast2(string text, float sec, HintType type) —— 螢幕提示。

JobGaugeHelper
每個職業一個靜態巢狀類，例如 JobGaugeHelper.WAR.BeastGauge，JobGaugeHelper.BRD.SoulVoiceGauge 等。具體欄位依職業不同。

HackHelper
void TeleportNormal(Vector3 position)

void TeleportToMouse()

Task TeleportWithReturn(Vector3 posA, Vector3 posB, int delayMs)

<a name="pr-3-9"></a>

### 3.9 管理器（Managers）
RotationManager（靜態）
List<SolverStatus> GcdSolverStatus / OffGcdSolverStatus —— 除錯狀態。

IRotation? GetCurrentRotation()

void LoadRotationForJob(uint jobId)

IReadOnlyDictionary<string,bool>? GetCurrentQtList()

IReadOnlyDictionary<string,Type>? GetOpenersByJob(int jobId)

內部驅動：Tick(IFramework)，Initialize() / Dispose()。

ActionQueueManager（靜態）
void Enqueue(PAction action, bool isHighPriority=false)

void Enqueue(List<PAction> actions, bool isHighPriority=false)

void EnqueueOffGcdList(List<PAction> actions, bool isHighPriority=false)

void ClearNormalQueues() / ClearAllQueues()

bool HasActionsInQueue() / HasHighPriorityAction()

bool HasActionsInGcdQueue() / HasActionsInOffGcdQueue()

CombatEventManager（靜態，事件訂閱）
事件：OnEvent, OnStartCast, OnActionEffect, OnActionEffectEntry, OnCreateObject, OnNpcYell, OnActorControl, OnActorControlAddStatus, OnActorControlRemoveStatus, OnActorControlTargetIcon, OnActorControlTether, OnActorControlCancelCast 等。

典型用法：

```csharp
CombatEventManager.OnActionEffect += e => {
    if (e.SourceId != Core.Me?.EntityId) return;
    // 處理自己施放的技能
};
```

<a name="pr-3-10"></a>

### 3.10 Timeline 節點系統
PromeRotation.Timeline 提供條件-動作節點編輯器。

註冊自定義節點：ActionFactory.Register(key, creator) / ConditionFactory.Register(key, creator)。

內建動作節點：TriggerQtAction, BatchTriggerQtAction, EnqueueSkillAction, ForceUseSkillAction, EnqueueLocationAction, ForceUseLocationAction, SetTargetAction, SetTargetSelectorModeAction, HeadingControlAction, GreenMoveToPositionAction, TeleportToPositionAction, ExecuteCommandAction, ClearAllQueuesAction, CustomLogAction。

內建條件節點：SkillCooldownCondition, HasBuffFriendlyCondition, BuffTimeFriendlyCondition, CountdownCondition, InCombatCondition, PlayerPositionCondition, CastStartCondition, ActionEffectCondition, TargetSelectableCondition, ChatLogCondition, WeatherCondition。

<a name="pr-3-11"></a>

### 3.11 其他系統
Network：Opcode 對映、封包 hook（PromeRotation.Network）。

NetworkVerifier：伺服器授權與完整性驗證。

GreenMoveSystem：移動與尋路（IGreenMoveSystem, GreenMoveManager, GreenMovePoint 等）。

TargetSelector：自動選目標服務（TargetSelectorService）。

Service：GcdWatchdogService, SpeedMultiplierService 等。

<a name="pr-helper-quick-reference"></a>

## 四、Helper API 速查表
```
用途	推薦 API
檢查 Buff	StatusHelper.HasStatus() / HasStatus() 擴充套件
Buff 層數	StatusHelper.GetStatusStack() / GetStatusStackCount()
Buff 剩餘時間	StatusHelper.GetStatusLeftTime() / GetStatusLeftTime()
判斷身位	TargetHelper.GetTargetPositional()
範圍內敵人數量	TargetHelper.EnemyInRange()
獲取小佇列表	PartyHelper.GetParty()
GCD 資訊	ActionHelper.GetGcdTotal() / GetGcdRemain()
技能冷卻	ActionHelper.GetActionCooldown() / GetActionCooldown() 擴充套件
技能充能	ActionHelper.GetActionCharges() / GetActionCharges() 擴充套件
詠唱剩餘	ActionHelper.GetCastTimeRemain()
使用位置技能	ActionHelper.UseActionLocation()
LB 充能	LimitBreakHelper.GetLimitBreakCharge()
最佳爆發藥	GameData.GetBestPotionId()
當前天氣	GameData.Weather
戰鬥狀態	GameData.IsInCombat()
本地玩家	Core.Me
當前目標	Core.Target
設定目標	Core.SetTarget()
職業圖示	IconHelper.GetJobIcon()
螢幕提示	HintHelper.ShowToast2()
```
<a name="pr-acr"></a>

## 五、ACR 開發指南
本節詳細說明如何從零開發一個外部 ACR。

<a name="pr-5-1"></a>

### 5.1 載入規則與專案配置
包目錄結構
PR 掃描 pluginConfigs/PromeRotation/ACR/ 下一層子目錄作為 ACR 包。主 DLL 優先命名為 {包目錄名}.dll，若目錄下只有一個 DLL 也可使用。推薦：

```text
ACR/
└── Bard/
    ├── Bard.dll
    └── (其他依賴)
```
專案配置（.csproj）

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-windows</TargetFramework>
    <OutputPath>...\pluginConfigs\PromeRotation\ACR\Bard</OutputPath>
    <AppendTargetFrameworkToOutputPath>false</AppendTargetFrameworkToOutputPath>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="Dalamud" HintPath="...\Dalamud.dll" Private="false" />
    <Reference Include="PromeRotation" HintPath="...\PromeRotation.dll" Private="false" />
    <!-- 其他必要引用（ECommons, Lumina 等） -->
  </ItemGroup>
</Project>
```
Private="false" 避免把宿主已有程式集複製進包。

輸出目錄直接指向 PR 的 ACR 包目錄。

<a name="pr-5-2"></a>

### 5.2 實現 IRotation 入口
```csharp
[RotationMetadata((uint)Job.BRD, "D120詩人")]
public class BardRotation : IRotation
{
    public string RotationName => "D120詩人";
    public uint JobId => (uint)Job.BRD;

    private readonly IRotationEventHandler _eventHandler = new BardEventHandler();
    private readonly List<IDecisionResolver> _gcdResolvers = new();
    private readonly List<IDecisionResolver> _offGcdResolvers = new();

    // 靜態中繼資料（暴露給框架）
    public static IReadOnlyDictionary<string, bool> QtList { get; } = new Dictionary<string, bool>();
    public static IReadOnlyDictionary<string, Type> Openers { get; } = new Dictionary<string, Type>();
    public static IJobNodeProvider? NodeProvider { get; } = null;

    public BardRotation()
    {
        // 註冊 resolver（按優先順序從高到低）
        _gcdResolvers.Add(new HeavyShotResolver());
        // ...
        // 註冊 QT
        foreach (var kv in QtList)
            PromeSettings.Instance.AddQt(kv.Key, kv.Value);
    }

    public PAction? NextGcd()
    {
        foreach (var r in _gcdResolvers)
        {
            var res = r.Check();
            if (res.Success) return r.GetAction();
        }
        return null;
    }

    public PAction? NextOffGcd() { /* 類似 */ }

    public void UpdateDebugStatus()
    {
        RotationManager.GcdSolverStatus.Clear();
        foreach (var r in _gcdResolvers)
        {
            var res = r.Check();
            RotationManager.GcdSolverStatus.Add(new SolverStatus
            {
                Name = r.GetType().Name,
                Success = res.Success,
                Message = res.Message
            });
        }
        // 同樣處理 OffGcd
    }

    public IOpener? GetOpener() { /* 從 Openers 選擇 */ }
    public IRotationEventHandler GetEventHandler() => _eventHandler;
    public void DrawSettings() { /* 配置 UI */ }
    public void DrawQTs() { /* QT UI（可選） */ }
}
```
<a name="pr-5-3"></a>

### 5.3 決策解析器 IDecisionResolver
每個 resolver 負責一個技能或一組判斷：

```csharp
public class HeavyShotResolver : IDecisionResolver
{
    public CheckResult Check()
    {
        var player = Core.Me;
        if (player == null) return new CheckResult(false, "無法取得玩家");
        var target = Core.Target;
        if (target == null) return new CheckResult(false, "無目標");
        if (!target.CanUseAttackActionOn()) return new CheckResult(false, "目標不可攻擊");
        if (target.DistanceToMe() > GameData.GetCurrentAttackRange(25))
            return new CheckResult(false, "超出射程");
        // 其他條件...
        return new CheckResult(true, "可用");
    }

    public PAction GetAction()
    {
        var adjustedId = BardSkill.强力射击.GetAdjustedActionId();
        return new PAction(adjustedId, ActionType.Gcd, ActionTargetType.Target);
    }
}
```
<a name="pr-5-4"></a>

### 5.4 GCD / oGCD 排程機制
NextGcd() 僅在 GCD 佇列為空、GCD 剩餘 ≤0.3s、無活動命令、動畫鎖為 0 時被呼叫。

NextOffGcd() 僅在 oGCD 佇列為空、GCD 剩餘 >0.6s、無活動命令、動畫鎖為 0 時被呼叫。

起手佇列執行期間常規迴圈暫停。

兩次決策間隔至少 100ms（內部限流）。

<a name="pr-5-5"></a>

### 5.5 QT 開關
定義：

```csharp
public static class BardQT
{
    public const string 啟用起手 = "啟用起手";
}

public static IReadOnlyDictionary<string, bool> QtList { get; } = new()
{
    { BardQT.啟用起手, true }
};
```
讀取/寫入：

```csharp
if (PromeSettings.Instance.GetQt(BardQT.啟用起手)) { /* ... */ }
PromeSettings.Instance.SetQt(BardQT.啟用起手, false);
```
<a name="pr-5-6"></a>

### 5.6 Hotkey
在建構函式中註冊：

```csharp
HotkeyUI.AddHotkey(new ActionHotkey(
    new PAction(SkillId, ActionType.OffGcd, ActionTargetType.Target)));

HotkeyUI.AddHotkey(new DelegateHotkey("退避ST",
    new ExecuteLogic(() =>
    {
        ActionQueueManager.Enqueue(
            new PAction(SkillId, ActionType.OffGcd, ActionTargetType.PartyMember2),
            true);
    })));
```
<a name="pr-5-7"></a>

### 5.7 Timeline 節點提供者 IJobNodeProvider
可選能力，用於暴露職業專屬 Timeline 節點。

```csharp
public sealed class BardNodeProvider : IJobNodeProvider
{
    public void RegisterNodes()
    {
        // 註冊自定義條件和動作型別（通常透過靜態建構函式觸發）
        RuntimeHelpers.RunClassConstructor(typeof(MyCondition).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(MyAction).TypeHandle);
    }

    public IReadOnlyList<(string, string, Func<ICondition>)> GetConditionDescriptors()
        => new[] { ("條件顯示名", "描述", () => new MyCondition()) };

    public IReadOnlyList<(string, string, Func<IAction>)> GetActionDescriptors()
        => new[] { ("動作顯示名", "描述", () => new MyAction()) };
}
```
然後在 ACR 類別上暴露 public static IJobNodeProvider? NodeProvider => new BardNodeProvider();

<a name="pr-5-8"></a>

### 5.8 起手 IOpener
```csharp
public class SimpleOpener : IOpener
{
    public string OpenerName => "標準起手";
    public List<PAction> InCombatSequence => new()
    {
        new PAction(BardSkill.猛者, ActionType.OffGcd, ActionTargetType.Self),
        new PAction(BardSkill.战斗之声, ActionType.OffGcd, ActionTargetType.Self),
        // ...
    };

    public void InitializeCountdown(CountDownHandler handler)
    {
        handler.AddAction(3000, new PAction(BardSkill.爆发药, ActionType.Item, ActionTargetType.Self));
        handler.AddAction(2000, () => BuildPrePullAction());
    }

    private PAction BuildPrePullAction() { /* 實時決策 */ }
}
```
在 ACR 的靜態 Openers 字典中註冊。

關鍵標誌：PromeSettings.Instance.OpenerHasBeenExecuted 在戰鬥開始時設為 true，在 OnBattleEnded / OnTerritoryChanged 中重置為 false。

<a name="pr-5-9"></a>

### 5.9 事件處理 IRotationEventHandler
```csharp
public class BardEventHandler : IRotationEventHandler
{
    public void OnUpdate() { }
    public void OnOutOfBattleUpdate() { }
    public void OnBattleStarted() { /* 初始化戰鬥資料 */ }
    public void OnBattleUpdate() { /* 更新快取 */ }
    public void OnBattleEnded()
    {
        BardBattleData.Instance.Reset();
        PromeSettings.Instance.OpenerHasBeenExecuted = false;
    }
    public void OnTerritoryChanged(ushort territoryId)
    {
        BardBattleData.Instance.Reset();
        PromeSettings.Instance.OpenerHasBeenExecuted = false;
    }
}
```
<a name="pr-5-10"></a>

### 5.10 除錯狀態
在 UpdateDebugStatus() 中填充 RotationManager.GcdSolverStatus 和 OffGcdSolverStatus，UI 會顯示每個 resolver 的成敗及原因。

<a name="pr-5-11"></a>

### 5.11 開發實務建議
拆分 Resolver：每個技能或判斷點獨立，註冊順序即優先順序。

日常與高難分離：將拉怪、減傷、盾姿等能力放在 Daily/ 目錄，用設定開關控制。

集中管理減傷：建立減傷排程器，避免多個 resolver 衝突。

使用設定檔案：複雜職業額外儲存 JSON 配置，DrawSettings() 繪製完整設定頁。

一次性 QT：實現“強制一次”模式，執行後自動關閉。

目標選擇輔助：集中處理敵人搜尋、冷卻和目標繫結。

除錯頁：在 DrawSettings() 中增加除錯分頁，顯示實時狀態和輕量測試入口。

<a name="pr-5-12"></a>

### 5.12 開發步驟與疑難排解清單
開發步驟：

新建類別庫專案，配置輸出路徑和引用。

定義技能 ID、Buff ID、QT 常量。

實現 IRotation 主類，新增 [RotationMetadata]。

按優先順序實現 GCD 和 oGCD resolver。

實現起手（可選）並註冊到 Openers。

實現事件處理器。

註冊 QT 並實現 UI（DrawQTs）。

新增 Hotkey（可選）。

如需 Timeline 節點，實現 IJobNodeProvider。

編譯，將 DLL 放入 ACR 包目錄，重新整理 PR 載入。

疑難排解清單：

載入失敗：檢查目錄結構、DLL 命名、型別是否 public、是否有無參建構函式、RotationMetadata 是否正確、靜態屬性型別是否匹配。

QT 不顯示：檢查靜態屬性名是否為 QtList，建構函式中是否呼叫了 AddQt。

起手不生效：檢查 Openers 字典，OpenerHasBeenExecuted 狀態，戰鬥結束時是否重置。

技能不執行：確認 ACR 狀態為 On，檢查 GameData.IsPlayerOccupied()，起手是否完成，Check() 是否返回成功，技能 ID 是否正確。

Hotkey 不響應：確認在建構函式中註冊，職業切換後重新註冊。

<a name="pr-enums"></a>

## 附錄：常用列舉參考
ActionType
Gcd, OffGcd, Item, LimitBreak

ActionTargetType
Self, Target, TargetOfTarget, FocusTarget, MouseOver, LowestHealthPartyMember, PartyMember2…PartyMember8

SelectorModeType
None, Closest, Farthest, LowestHp, HighestHp, LowestHpIn3R, HighestHpIn3R, LowestHpIn6R, HighestHpIn6R

AcrState
Off, Hold, On

Positional
None, Front, Flank, Rear

HintType
Info, Warning

DamageIconType
PhysicalDamage (60011), MagicDamage (60012), RealDamage (60013)

> 原文件標示更新日期：2026-06-19
