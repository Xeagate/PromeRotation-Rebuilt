# XaiverRotation 時間軸起手寫法

這一頁示範如何寫**玩家操作與技能提示**，不是固定最佳爆發軸。Xaiver 現在以觀測到的 PvE 進戰為時間零點；倒數用藥、倒數時的預讀或其他按鍵要由玩家手動操作。附的 JSON 只播放進戰後提示，不使用道具、不施放技能，也不等同內建機工士起手。

## 先寫倒數表，再寫可匯入的進戰軸

| 相對時間 | 機工士範例 | 黑魔法師範例 |
| --- | --- | --- |
| −15 秒 | 由團隊開始倒數，玩家檢查目標、資源與預定藥劑。 | 同步倒數，先確認要不要預讀、預讀哪一招。 |
| −2 秒（示範） | 玩家手動使用爆發藥；依隊伍起手安排調整，不是插件代按。 | 爆發藥依隊伍與原生施法時間調整，須在開始詠唱前留出道具動作鎖，不照搬機工士的秒數。 |
| −原生詠唱秒數 | 機工士沒有本例要示範的傷害預讀，等開怪再按。 | 例如原生顯示火炎 III 要 3.20 秒，倒數剩約 3.20 秒是**教學上的**手動預讀點。依團隊開怪與客戶端延遲調整，勿提早命中。 |
| 0 秒 | 確認已進戰，第一個 GCD 提示空氣錨。 | 確認預讀及火冰狀態；下一個 GCD 以原生冷卻為準，不在 0 秒再強按一招。 |
| +0.8 秒（提示） | 例：只有合法窗口才插雙重將軍。 | 例：有合法窗口才考慮黑魔紋；仍在詠唱或動畫鎖未清就跳過。 |
| +2.5 秒（提示） | 例：鑽頭；如果 GCD 尚未轉好，以遊戲讀值為準。 | 重新看 GCD、火冰、魔力和目標，依職業循環選合法技能。 |

負秒數是「離進戰還有多久」：15 秒倒數的 −2 秒是在按倒數後第 13 秒。它們只屬於人工倒數表；**不要把負數放進 `startSeconds`**，那不是 Xaiver 的進戰時間軸格式。藥水不是攻擊 GCD，也不是可免費塞進窗口的普通 oGCD；有自己的道具就緒與動作鎖，這兩個範例都由玩家操作。

## JSON 怎麼寫

直接下載：

- [機工士：GCD／oGCD 教學提示](../examples/timeline/xaiver-mch-opener-cues.json)
- [黑魔法師：手動預讀後的提示](../examples/timeline/xaiver-blm-opener-cues.json)

兩份都是 Xaiver v1 JSON。在 `/xaiver timeline` →「時間軸規劃」匯入，脫戰時「預備下一場戰鬥」。請手動選用跟目前職業相符的範例；v1 不會從提示文字判斷職業。

```json
{
  "schemaVersion": 1,
  "title": "機工士起手示意",
  "durationSeconds": 8,
  "events": [
    { "id": "gcd-1", "name": "GCD：空氣錨", "startSeconds": 0, "durationSeconds": 0.5, "category": "manual" },
    { "id": "ogcd-1", "name": "oGCD：有合法窗口才插技", "startSeconds": 0.8, "durationSeconds": 0.5, "category": "manual" }
  ]
}
```

- `startSeconds` 決定提示相對進戰的時間；`durationSeconds` 是事件長度，不是動畫鎖或 GCD。事件結束不得超出規劃長度。
- `name` 裡的 GCD／oGCD 是給玩家看的。兩種都用 `category: "manual"`，它不會把提示轉成技能。玩家常寫的「0GCD」在這裡是 **oGCD**（off-GCD）。
- 要寫可用於內建職業循環的邏輯，**GCD 等原生公冷可用，oGCD 用當下的剩餘 GCD、動畫鎖和短週期判斷**。不要照固定的「+0.8 秒」送出能力。

## C#：檢查插技窗口

在現行 [Xaiver 插技預算](../../src/RotationEngine/XaiverWeaveBudget.cs) 中，短週期最多一次，其他週期最多兩次。如下只評估窗口，不提交技能：

```csharp
bool canHintFirstWeave = XaiverWeaveBudget.CanWeave(
    used: 0,
    gcdRemaining: 1.45f,
    shortGcd: false,
    animationLock: 0f);
```

真實路徑還要檢查技能開關、變招、充能、原生可用狀態與目標；若下一個 GCD 即將可用，就讓它先進行。若狀態與時間表不一致，**以即時狀態為準，跳過該提示**。可執行的[離線範例](../examples/RotationAndOpener)會驗證範例匯入、提示時間以及插技窗口。

[專案開發手冊](XAIVER_DEVELOPER_MANUAL_ZH_TW.md#xaiver-timeline) · [遊戲內時間軸使用規則](../XAIVER_TIMELINE_RUNTIME.md)
