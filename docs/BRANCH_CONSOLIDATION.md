# 分支整合紀錄

正式來源以此主線內容為準。遊戲內的更新來源仍是獨立的 `plugin-dist`，不與程式碼主線合併。

- 機工士離線決策、群體填充技與等級同步測試：納入 `codex/mch-offline-planner`、`codex/mch-filler-readiness` 和 `codex/mch-level-sync-preview` 的改動。
- 共用技能就緒驗證與各職業無效輸入：納入 `codex/usable-action-fallback` 和 `test/remaining-role-invalid-snapshots` 的改動與回歸。
- 吟遊詩人與舞者以現有較新的循環與回歸為準，已保留 `codex/ranged-maintenance` 的內容；不以早期唯讀分支覆寫。
- 法系、近戰、治療診斷皆已由較新的分支整合。機工士的即時量譜可複製到離線模擬，但不複製技能就緒資訊。
- 機工士資料匯入器保留等級零、無名稱資料的待人工審核旗標，不倒退至遇到無名稱就中止的舊版。
- 其餘重覆的工作流、架構文件與回歸測試保留主線中相同或更新的版本。
