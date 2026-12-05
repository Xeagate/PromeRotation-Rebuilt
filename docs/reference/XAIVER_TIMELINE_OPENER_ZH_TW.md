# XaiverRotation 時間軸起手寫法

這一頁示範如何寫**玩家操作與技能提示**，不是固定最佳爆發軸。Xaiver 現在以觀測到的 PvE 進戰為時間零點；倒數用藥、倒數時的預讀或其他按鍵要由玩家手動操作。附的 JSON 只在進戰後播放戰鬥提示，不使用道具、不施放技能，也不等同內建機工士起手。

## 先寫倒數表，再寫可匯入的進戰軸

| 相對時間 | 機工士範例 | 黑魔法師範例 |
| --- | --- | --- |
| −15 秒 | 由團隊開始倒數，玩家檢查目標、資源與預定藥劑。 | 同步倒數，先確認要不要預讀、預讀哪一招。 |
| −2 秒（示範） | 玩家手動使用爆發藥；依隊伍起手安排調整，不是插件代按。 | 爆發藥依隊伍與原生施法時間調整，須在開始詠唱前留出道具動作鎖，不照搬機工士的秒數。 |
| −原生詠唱秒數 | 機工士沒有本例要示範的傷害預讀，等開怪再按。 | 例如原生顯示火炎 III 要 3.20 秒，倒數剩約 3.20 秒是**教學上的**手動預讀點。依團隊開怪與客戶端延遲調整，勿提早命中。 |
| 0 秒 | 確認已進戰，第一個 GCD 提示空氣錨。 | 確認預讀及火冰狀態；下一個 GCD 以原生冷卻為準，不在 0 秒再強按一招。 |
| +0.8 秒（提示） | 例：只有合法窗口才插雙重將軍。 | 例：有合法窗口才考慮黑魔紋；仍在詠唱或動畫鎖未清就跳過。 |
| +2.5 秒（提示） | 例：鑽頭；如果 GCD 尚未轉好，以遊戲讀值為準。 | 重新看 GCD、火冰、魔力和目標，依職業循環選合法技能。 |

倒數表的負秒數是「離進戰還有多久」：15 秒倒數的 −2 秒是在按倒數後第 13 秒。寫在紙本時是人工倒數表；在下方的新版分段 JSON 裡用正數 `secondsRemaining` 記錄。**不要把負數放進 `startSeconds`**，那不是 Xaiver 的進戰時間軸格式。藥水不是攻擊 GCD，也不是可免費塞進窗口的普通 oGCD；有自己的道具就緒與動作鎖，這兩個範例都由玩家操作。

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

用同一份 JSON、同一個進戰零點。把開場事件放在 `events` 前段，使用 `opener-` 開頭的事件 ID 與「【起手】」標籤；後續事件用 `loop-` 與「【循環】」。這是**編排慣例**，不是新的執行指令或自動重播設定。舊式平面 JSON 不使用 `opener`，也不需要把檔案匯入兩次。新版也支援下方的[分段起手寫法](#sectioned-opener)。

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

<a id="mch-15-gcd-opener"></a>

## 完整範例：機工士第 1～15 個 GCD

[下載機工士 15 格起手 JSON](../examples/timeline/xaiver-mch-level100-opener-15-gcd.json)。在 `/xaiver timeline` →「時間軸規劃」載入檔案或從剪貼簿貼上，脫戰時選「預備下一場戰鬥」。此例限定機工士（`Meta.JobId: 31`）；技能順序以等級 100、單體、普通公冷 2.50 秒、無停手為前提。

這是把 [The Balance 的替代版開場](https://www.thebalanceffxiv.com/jobs/ranged/machinist/openers/) 改寫成 Xaiver 提示的範例：第 2 發鑽頭放在超荷後；第 12～15 格示範接一般連段。以下插技秒數是本範例的提示點，不是攻略提供的精確施放時刻。

### 倒數表（手動，不匯入）

| 倒數剩餘 | 操作 |
| --- | --- |
| 約 4.00 秒 | 手動整備，確認效果仍能覆蓋第一發空氣錨。 |
| 約 2.00 秒 | 只有隊伍安排開場藥才手動喝藥，並留出道具動作鎖。 |
| 0.00 秒 | 進戰後開始第 1 個 GCD；0 秒不是第 0 個 GCD。 |

### 進戰軸（秒數皆從進戰起算）

| GCD | 起點（秒） | 技能 | 同格的 oGCD（秒） |
| ---: | ---: | --- | --- |
| 1 | 0.00 | 空氣錨 | 0.70 槍管加熱（Barrel Stabilizer） → 1.40 雙重將軍 |
| 2 | 2.50 | 鑽頭 | 3.20 將死 → 3.90 雙重將軍 |
| 3 | 5.00 | 迴轉飛鋸 | 5.70 將死 → 6.40 整備 |
| 4 | 7.50 | 掘進機 | 8.20 自走人偶后式（60 電） → 9.15 野火（晚插） |
| 5 | 10.00 | 全金屬爆發（Full Metal Field） | 10.70 超荷 |
| 6 | 12.50 | 烈焰彈 1 | 13.15 雙重將軍 |
| 7 | 14.00 | 烈焰彈 2 | 14.65 將死 |
| 8 | 15.50 | 烈焰彈 3 | 16.15 雙重將軍 |
| 9 | 17.00 | 烈焰彈 4 | 17.65 將死 |
| 10 | 18.50 | 烈焰彈 5 | 19.15 雙重將軍 |
| 11 | 20.00 | 鑽頭（第 2 發） | 20.70 將死（有充能才插） |
| 12 | 22.50 | 熱分裂彈（Heated Split Shot） | 無固定插技 |
| 13 | 25.00 | 熱獨頭彈（Heated Slug Shot） | 無固定插技 |
| 14 | 27.50 | 熱狙擊彈（Heated Clean Shot） | 無固定插技 |
| 15 | 30.00 | 熱分裂彈（Heated Split Shot） | 無固定插技 |

- **短公冷單插**：第 6～10 格為 1.50 秒的烈焰彈，每格最多一插，所以第 11 格是 20.00 秒，不是用 `(11 − 1) × 2.50` 算出的 25.00 秒。[官方機工士技能表](https://na.finalfantasyxiv.com/jobguide/machinist/)。
- **野火與電量**：示範在第 4 格先以 60 電召喚后式，再晚插野火，之後接全金屬爆發與五發烈焰彈。若未累積到預期電量、插技沒有充能、動畫鎖未清，或會因此拖到下一個 GCD，就以遊戲即時狀態為準，不補按逾時的提示。
- **怎麼改自己的軸**：例如 `gcd04` 是掘進機，`gcd04-w1` 是第一插，`gcd04-w2` 是第二插。改用其他公冷時，逐格加上上一招的實際公冷來重排 `startSeconds`。不要把插技編成新的 GCD；若不插第二招就刪掉對應事件。檔案仍只顯示提示，不代按技能或用藥。

<a id="sectioned-opener"></a>

## 分段起手寫法（v0.1.82.0 起）

要改「第幾個 GCD 放哪招」，建議用分段格式，不必逐筆重算絕對秒數。[下載完整機工士 15 格分段 JSON](../examples/timeline/xaiver-mch-level100-sectioned-opener.json)，用遊戲內的「時間軸規劃」匯入。原本的平面 `events` 格式仍支援；網頁編輯器可繼續使用平面檔案。

- `countdown`：起手前手動清單，用正數 `secondsRemaining` 寫「倒數剩幾秒」。匯入後在「倒數手動清單」查看，不與遊戲倒數同步，不執行任何技能。
- `opener`：一列一個 GCD，第一列固定從進戰 0 秒；`gcdSeconds` 是這一格到下一格的秒數。普通公冷例為 2.50 秒，超荷烈焰彈例為 1.50 秒。
- `weaves`：`offsetSeconds` 從**這一格**的起點算，必須大於 0、早於下一格，並由小到大排列。短公冷（低於 2.05 秒）最多一筆，其餘最多兩筆。秒數是提示，不代表原生技能就緒。
- `events` 可省略，或接一般循環與副本提示；其 `startSeconds` 仍從**進戰 0 秒**起算。例如完整範例在 +32.50 秒銜接，而不是再從 0 秒播一遍。

可直接匯入的最小示例：

```json
{
  "schemaVersion": 1,
  "title": "機工士：前兩格",
  "Meta": { "JobId": 31 },
  "durationSeconds": 5,
  "countdown": [
    { "secondsRemaining": 4, "name": "手動整備" },
    { "secondsRemaining": 2, "name": "只有安排開場藥才手動用藥" }
  ],
  "opener": [
    {
      "gcd": "空氣錨", "gcdSeconds": 2.5,
      "weaves": [
        { "name": "槍管加熱", "offsetSeconds": 0.7 },
        { "name": "雙重將軍", "offsetSeconds": 1.4 }
      ]
    },
    { "gcd": "鑽頭", "gcdSeconds": 2.5 }
  ]
}
```

匯入軸與內建機工士起手分開。上面未開啟自動旗標的範例只顯示文字；不執行用藥、出招、改選敵或載入腳本。同場復活不補播，團滅後要為下一場重新預備。

<a id="automated-opener"></a>

## 自動起手：技能 ID 與道具 ID（v0.1.83.0 起）

[下載機工士 15 格自動起手 JSON](../examples/timeline/xaiver-mch-level100-auto-opener.json)。從「時間軸規劃」載入，脫戰時按一次「預備下一場自動起手」。有遊戲原生倒數時執行符合條件的倒數動作；觀測到 PvE 進戰後才接第 1 個 GCD，不會自行提早用瞬發攻擊開怪。一場只跑一次；接完由既有循環接手。舊的提示檔不會因更新而開始自動使用技能。

- 自動檔必須有 `"executeOpener": true`、`Meta.JobId` 和 `opener`。所有主技能、插技與倒數項目都要填數字 ID，名稱可用繁體中文。
- 倒數道具用 `itemId`（用原始 ID，HQ 另加 `"hq": true`）；示範品項是 `49235`，背包沒有就跳過、不亂換物品。需要不用開場藥時，直接刪除該倒數列。
- 倒數自身能力用 `actionId`；預讀另加 `"precast": true`，以實際詠唱長度核對倒數，瞬發或不合時機的預讀不提早打出。範例格式：`{"secondsRemaining":3.2,"name":"火炎 III","actionId":152,"precast":true}`（須在黑魔法師檔案內設定）。
- 戰鬥中以 `actionId` 指定技能，`self: true` 指定自身。預設跟目前選定的敵人，不替你切換目標；不支援指定隊友或地面位置。插技也要填當格的 `offsetSeconds`。
- 動作需通過原生生命狀態、職業、目標、動畫鎖、技能冷卻等限制。過期不補打，某格主技能未成功就不插該格的能力；倒數取消、單人死亡或切換環境不會重播起手。v0.1.84.0 起，若收到原生團滅事件且原本已啟用自動起手，會清掉上一把；同角色、職業與區域在 45 秒內確認復活、退戰且舊倒數已結束，就自動預備下一把，不必再按一次。按停止、關閉所有控制視窗或更換檔案會取消。
- 日文或英文介面不需改技能名稱：技能與物品按數字 ID 查核，倒數讀原生數值；藥品分類固定查英文資料表，不讀客戶端顯示文字。兩種語言的國際服實際出招仍待驗收。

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
