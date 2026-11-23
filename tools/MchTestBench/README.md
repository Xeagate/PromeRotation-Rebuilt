# Xaiver MCH Test Bench

離線互動式測試台，直接呼叫 `RotationEngine` 中的 `XaiverMachinistPlanner`，不另寫一套 JavaScript 模擬邏輯。

## Requirements

- Windows 10/11
- .NET 10 SDK

## Run

在 repository 根目錄開啟 PowerShell 或命令提示字元：

```powershell
dotnet run --project tools/MchTestBench
```

## Modes

1. 單體一般循環
2. 3+ 目標 AoE
3. Overheat 持續階段
4. 自訂戰鬥狀態（Heat、Battery、GCD、Wildfire、爆發窗口、oGCD weave slots）

測試台會輸出 GCD、兩個候選 oGCD、Reassemble 目標及決策原因。

## Scope

This is a host-neutral semantic decision test bench. It does not connect to FFXIV, read game memory, resolve live action IDs, register an ACR, or submit actions. Its output is for policy inspection only; live action legality, unlocks, cooldowns, timing, and host permissions require a separately verified adapter.
