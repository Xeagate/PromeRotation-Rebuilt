# Xaiver 指令登錄與卸載

Xaiver 只移除自己成功註冊，且卸載當時仍歸自己所有的指令。如果一開始註冊失敗，或該指令已被移除或換成其他處理器，就不移除它。此規則不依賴另一套插件。

`/xaiver` 與既有子指令保持不變。相關回歸位於[指令登錄測試](../../tests/RotationEngine.SmokeTests/XaiverCommandRegistrationTests.cs)，涵蓋註冊失敗、處理器替換及重複卸載；國際服載入及卸載仍須實機確認。
