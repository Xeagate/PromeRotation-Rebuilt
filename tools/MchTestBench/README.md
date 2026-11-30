# Xaiver MCH Test Bench

離線互動式測試台，直接呼叫 `RotationEngine` 中的 `XaiverMachinistPlanner`，不另寫一套 JavaScript 模擬邏輯。

## Requirements

- Downloaded package: Windows 10/11 x64 (no separate .NET runtime required)
- Run from source: .NET 10 SDK

## Download a ready-to-run Windows build

1. Open the repository's **Actions** tab.
2. Select **Build Xaiver MCH Test Bench**.
3. Select **Run workflow** on the default branch.
4. When the run succeeds, open that run's **Artifacts** section and download
   `Xaiver-MCH-TestBench-win-x64`.
5. Extract the ZIP and run `Xaiver.MCH.TestBench.exe`.

The package is self-contained for Windows x64 and does not require a separate
.NET runtime installation. The workflow runs the engine smoke tests before
publishing the package. The artifact is retained for 14 days.

## Run from source

在 repository 根目錄開啟 PowerShell 或命令提示字元：

```powershell
dotnet run --project tools/MchTestBench
```

## Modes

1. 單體一般循環
2. 3+ 目標 AoE
3. Overheat 持續階段
4. 自訂戰鬥狀態（Heat、Battery、GCD、Wildfire、爆發窗口、oGCD weave slots，以及 Hypercharge、Queen、Reassemble、Drill、Air Anchor、Chain Saw、Excavator、Full Metal Field、Combo、充能技能、Barrel Stabilizer 的就緒旗標）

測試台會輸出 GCD、兩個候選 oGCD、Reassemble 目標及決策原因。自訂模式可逐項設定技能是否就緒、充能是否已滿，以及 Hypercharged 狀態，方便測試優先權與條件分支。

預設模式使用合成測試狀態，不是即時角色狀態；要測試特定邏輯，請使用第 4 種自訂模式。

## Scope

This is a host-neutral semantic decision test bench. It does not connect to FFXIV, read game memory, resolve live action IDs, register an ACR, or submit actions. Its output is for policy inspection only; live action legality, unlocks, cooldowns, timing, and host permissions require a separately verified adapter.
