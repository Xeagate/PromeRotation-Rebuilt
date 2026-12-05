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

<a id="independent-opener"></a>

## 在同一條時間軸內寫獨立起手

用同一份 JSON、同一個進戰零點。把開場事件放在 `events` 前段，使用 `opener-` 開頭的事件 ID 與「【起手】」標籤；後續事件用 `loop-` 與「【循環】」。這是**編排慣例**，不是新的執行指令或自動重播設定。v1 沒有原生 `opener` 區塊，也不需要把檔案匯入兩次。

[下載機工士獨立起手 JSON](../examples/timeline/xaiver-mch-timeline-independent-opener.json)。這份機工士範例將倒數操作與第幾個 GCD 分開寫。下列秒數是 **2.50 秒公冷的排版示例**，不是最佳爆發軸或固定施放時間。

| 何時 | 操作或提示 |
| --- | --- |
| 倒數剩 15.0 秒（−15.0 秒） | 檢查目標、資源與藥劑。 |
| 倒數剩 2.0 秒（−2.0 秒） | 示例：手動使用爆發藥；留出道具動作鎖，不寫進匯入 JSON。 |
| 進戰後第 1 個 GCD（+0.0 秒） | 空氣錨。 |
| 第 1 個 GCD 後的 oGCD（+0.8 秒） | 有合法窗口才插雙重將軍，否則跳過；不算下一個 GCD。 |
| 第 2 個 GCD（+2.5 秒） | 鑽頭。 |
| 第 3 個 GCD（+5.0 秒） | 迴轉飛鋸。 |
| 第 4 個 GCD（+7.5 秒） | 掘進機；只有確認變招已觸發且就緒才使用。 |
| +10.0 秒 | 顯示接回一般循環的提示；實際技能依當下狀態決定。 |

寫自己的軸時，`id` 可用 `opener-職業-gcd-01`、`opener-職業-gcd-02` 依序編號，`name` 寫明第幾個 GCD 與技能；插技可以寫成 `opener-職業-ogcd-01` 並標明插在哪個 GCD 後。一般等長公冷可用「第 1 個 GCD 的時間 +（序號 − 1）× 公冷秒數」先排提示；遇到短 GCD、詠唱或停手，逐格調整。實際使用一律看原生公冷與技能是否就緒。

```json
{
  "schemaVersion": 1,
  "title": "機工士：獨立起手與一般循環",
  "Meta": { "JobId": 31 },
  "durationSeconds": 12,
  "events": [
    { "id": "opener-mch-gcd-01", "name": "【起手｜第 1 個 GCD】空氣錨，先確認已進戰", "startSeconds": 0, "durationSeconds": 0.5, "category": "manual" },
    { "id": "opener-mch-ogcd-01", "name": "【起手｜第 1 個 GCD 後 oGCD】有合法窗口才插雙重將軍", "startSeconds": 0.8, "durationSeconds": 0.5, "category": "manual" },
    { "id": "opener-mch-gcd-02", "name": "【起手｜第 2 個 GCD】鑽頭，等原生公冷就緒", "startSeconds": 2.5, "durationSeconds": 0.5, "category": "manual" },
    { "id": "opener-mch-gcd-03", "name": "【起手｜第 3 個 GCD】迴轉飛鋸，等原生公冷就緒", "startSeconds": 5, "durationSeconds": 0.5, "category": "manual" },
    { "id": "opener-mch-gcd-04", "name": "【起手｜第 4 個 GCD】掘進機，確認變招已觸發", "startSeconds": 7.5, "durationSeconds": 0.5, "category": "manual" },
    { "id": "loop-mch-handoff", "name": "【循環】起手提示結束；按目前公冷、熱量與電量繼續", "startSeconds": 10, "durationSeconds": 0.5, "category": "manual" }
  ]
}
```

1. **倒數另寫在手動表。** 例如 -2 秒由玩家自行用藥。進戰前預讀也由玩家操作，不把負秒數混入 `events`。
2. **起手從 0 秒開始。** `startSeconds` 一律是距離進戰的絕對秒數，不是距離上一個事件的延遲。GCD 和 oGCD 都是 `manual`；+0.8 秒只是插技提示，公冷、動畫鎖或技能狀態不符就跳過。
3. **接回一般循環不歸零。** 這份範例在 +10 秒顯示銜接提示；其他副本或循環事件繼續沿同一個零點填。只想匯入起手時，刪除 `loop-mch-handoff` 即可，不必改起手秒數。複製到另一份軸時，請保持事件 ID 不重複，並保證每個事件結束時間不超過 `durationSeconds`。
4. **鎖定適用職業。** `Meta.JobId: 31` 只適用機工士；改寫給另一職業時，同時更新職業 ID 與技能提示。不要把這段貼進有 `Root` 或 `Anchors/Entries` 的不同匯入格式。請到 `/xaiver timeline` →「時間軸規劃」匯入，在脫戰時「預備下一場戰鬥」。
5. **不要用時間軸補打。** 死亡會停止這份提示軸，同場復活不補播起手；內建循環的同場續接獨立判斷。團滅後下一把要重新預備。這份檔案沒有施法、用藥或更改職業設定的節點。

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
