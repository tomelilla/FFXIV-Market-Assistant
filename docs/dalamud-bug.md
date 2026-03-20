Q: 當目前我遇到啟用了 DALAMUD 就無法用外部程式 背景送 按鍵 雖然 程式名稱一樣 但是不是因為被 DALAMUD 控制了？所以無法送？


A: 這是個很好的問題，而且答案非常明確。讓我直接解釋：答案很明確，而且跟 Dalamud 本身無關。讓我解釋真正的原因：

---

## 🎯 根本原因：不是 Dalamud 擋掉你，是 FFXIV 本身的視窗行為

### 問題核心

當 FFXIV 在執行時，它的視窗接收外部按鍵的方式分兩種情況：

| 狀態 | `SendMessage` / `PostMessage` | 原因 |
|---|---|---|
| **沒有 Dalamud** | ✅ 通常有效 | 視窗訊息佇列正常接收 |
| **有 Dalamud** | ❌ 常常失效 | Dalamud Hook 了輸入處理函式 |

### 🔬 技術層面發生了什麼

Dalamud 的 Hook 機制會攔截函式的執行，讓你的程式碼在原本函式之前或之後執行。 問題在於：

Dalamud 載入後，**ImGui 的渲染層**會接管整個遊戲視窗的輸入處理。外部程式用 `SendMessage(WM_KEYDOWN)` 送進去的訊息，**在 ImGui 層就被吃掉了**，沒有繼續傳遞到遊戲邏輯。

簡單說：
```
你的程式 → SendMessage(WM_KEYDOWN) 
    → Windows 訊息佇列 
        → Dalamud/ImGui 輸入層 ← 在這裡被攔截
            ✗ 遊戲邏輯沒收到
```

---

## ✅ 正確的解法：改用 `SendInput`

`SendMessage` 走的是「視窗訊息」路徑，`SendInput` 走的是「系統輸入事件」路徑，完全繞過視窗訊息層：

```
SendInput → DirectInput / RawInput 層 → 遊戲直接收到
```

### 外部程式（C# 範例）

```csharp
[DllImport("user32.dll", SetLastError = true)]
static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

public static void SendKey(ushort vkCode) {
    var inputs = new INPUT[]
    {
        new INPUT {
            type = 1, // KEYBOARD
            U = new InputUnion {
                ki = new KEYBDINPUT {
                    wVk = vkCode,
                    dwFlags = 0 // KEYDOWN
                }
            }
        },
        new INPUT {
            type = 1,
            U = new InputUnion {
                ki = new KEYBDINPUT {
                    wVk = vkCode,
                    dwFlags = 2 // KEYUP
                }
            }
        }
    };
    SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
}
```

---

## ⚠️ 但還有一個陷阱：視窗焦點

`SendInput` 是模擬「使用者真實按鍵」，所以**遊戲視窗必須是前景視窗（有焦點）**才有效。

如果你需要背景送鍵（遊戲最小化或不在前景），那就進入了另一個層次——**直接呼叫遊戲內部函式**，也就是你備忘錄裡已經在做的 `FireCallback` 方向，這才是真正能在背景運作的正解。

### 總結選擇方向

```
需要「背景」操作遊戲？
    → 直接走 Dalamud Plugin 內部 (FireCallback, VTable)  ✅
    → SendInput 只在前景有效                             ⚠️
    → SendMessage / PostMessage 被 ImGui 攔截             ❌
```

你的備忘錄裡已經走在正確路上了——**從外部送鍵是死路，從內部插件呼叫才是正解**。


---

Q: 本來是想用DALAMUD 更強大可以操作 UI 但 這樣之前寫好的用ACT 的插件變得無法使用也很麻煩

A: 這是個很常見的兩難困境！讓我幫你理清楚：

---

## 🎯 核心問題：ACT 插件 vs Dalamud 插件的輸入路徑衝突

### 你的現狀

```
之前：外部程式 (ACT插件) → SendMessage → FFXIV ✅
現在：外部程式 (ACT插件) → SendMessage → Dalamud/ImGui 攔截 ❌
```

---

## 💡 解法方向：讓兩邊共存

### 方案一：Dalamud 插件開一個「IPC 橋接」給 ACT 用

這是最乾淨的做法。你的 Dalamud 插件暴露一個本地通訊介面（Named Pipe 或 TCP localhost），ACT 插件改成「發訊息給 Dalamud 插件」，由 Dalamud 插件在遊戲內部執行操作。

```
ACT插件 → Named Pipe / TCP localhost
              → Dalamud插件接收
                  → FireCallback / VTable 操作 UI ✅
```

架構概念：

```csharp
// Dalamud 插件端：開一個 listener
var listener = new NamedPipeServerStream("MarketAssistantBridge");
// 收到指令就呼叫對應的遊戲操作
```

```python
# ACT 插件端（或任何外部程式）
pipe = open(r'\\.\pipe\MarketAssistantBridge', 'r+b')
pipe.write(b'SET_PRICE:99999')
```

---

### 方案二：Dalamud 插件提供 Dalamud IPC

Dalamud 本身有內建的 IPC 系統，其他插件（包含 ACT 的 Dalamud 版）可以互相呼叫：

```csharp
// 暴露 IPC
var provider = pluginInterface.GetIpcProvider<int, bool>("MarketAssistant.SetPrice");
provider.RegisterFunc((price) => { SetRetainerPrice(price); return true; });
```

---

### 方案三：最省事——ACT 插件改用 PostThreadMessage

不走視窗訊息，改找遊戲的**主執行緒 ID** 直接送，有機會繞過 ImGui 的視窗層攔截。但這個方法不穩定，不建議長期依賴。

---

## 🏆 我的建議

你已經有 Dalamud 插件在開發了，**方案一（Named Pipe 橋接）是最值得投資的**：

| | 穩定性 | 開發量 | 背景可用 |
|---|---|---|---|
| Named Pipe 橋接 | ✅ 高 | 中等 | ✅ |
| Dalamud IPC | ✅ 高 | 中等 | ✅ |
| PostThreadMessage | ❌ 不穩 | 低 | ⚠️ |
| SendInput | ⚠️ 中 | 低 | ❌ 需前景 |

你 ACT 插件是用什麼語言寫的？C#、JS 還是其他？這樣我可以直接給你對應的橋接程式碼。

---

Q: 用 WAILS 寫的

A: Wails 是 Go 語言框架，這樣更清楚了！Named Pipe 橋接非常適合這個組合：

---

## 🏗️ 架構圖

```
Wails App (Go)                    Dalamud Plugin (C#)
┌─────────────────┐               ┌─────────────────────┐
│  你的 ACT UI    │               │  Market Assistant   │
│                 │  Named Pipe   │                     │
│  Go 送指令  ────┼───────────────┼──→ 接收並執行       │
│                 │  localhost    │   FireCallback()    │
└─────────────────┘               │   SetPrice()        │
                                  └─────────────────────┘
```

---

## 📦 Dalamud 插件端（C#）開 Pipe Server

```csharp
// Plugin.cs 裡加一個背景監聽
private CancellationTokenSource _pipeCts = new();

public void StartPipeBridge() {
    Task.Run(async () => {
        while (!_pipeCts.Token.IsCancellationRequested) {
            using var pipe = new NamedPipeServerStream(
                "MarketAssistantBridge",
                PipeDirection.InOut,
                1,
                PipeTransmissionMode.Message
            );

            await pipe.WaitForConnectionAsync(_pipeCts.Token);

            using var reader = new StreamReader(pipe);
            var message = await reader.ReadLineAsync();

            // 解析指令
            HandleCommand(message);
        }
    }, _pipeCts.Token);
}

private void HandleCommand(string? message) {
    if (message == null) return;
    
    var parts = message.Split(':');
    switch (parts[0]) {
        case "SET_PRICE":
            if (int.TryParse(parts[1], out var price)) {
                // 在遊戲主執行緒執行（重要！）
                Service.Framework.RunOnFrameworkThread(() => {
                    SetRetainerPrice(price);
                });
            }
            break;
        case "QUERY_PRICE":
            Service.Framework.RunOnFrameworkThread(() => {
                FireSearchCallback();
            });
            break;
    }
}

// 記得 Dispose 時關掉
public void Dispose() {
    _pipeCts.Cancel();
    // ...
}
```

---

## 📦 Wails / Go 端送指令

```go
package bridge

import (
    "bufio"
    "fmt"
    "time"
    "gopkg.in/natefinish/npipe.v2" // Windows Named Pipe 套件
)

func SendCommand(command string) error {
    // 連線到 Dalamud 插件的 Pipe
    conn, err := npipe.DialTimeout(`\\.\pipe\MarketAssistantBridge`, 5*time.Second)
    if err != nil {
        return fmt.Errorf("無法連線到 Dalamud 插件: %w", err)
    }
    defer conn.Close()

    // 送出指令
    writer := bufio.NewWriter(conn)
    fmt.Fprintln(writer, command)
    return writer.Flush()
}

// 使用範例
func SetPrice(price int) error {
    return SendCommand(fmt.Sprintf("SET_PRICE:%d", price))
}

func QueryMarketPrice() error {
    return SendCommand("QUERY_PRICE")
}
```

然後在 Wails 的 App struct 裡暴露給前端：

```go
// app.go
func (a *App) SetRetainerPrice(price int) string {
    err := bridge.SetPrice(price)
    if err != nil {
        return "ERROR:" + err.Error()
    }
    return "OK"
}
```

前端 JS 就直接呼叫：

```javascript
import { SetRetainerPrice } from '../wailsjs/go/main/App'

await SetRetainerPrice(99999)
```

---

## 📦 安裝 Go 的 Named Pipe 套件

```bash
go get gopkg.in/natefinish/npipe.v2
```

---

## ⚠️ 兩個注意事項

**1. Framework.RunOnFrameworkThread 是必須的**
所有操作遊戲 UI 的程式碼都必須在遊戲主執行緒執行，否則會崩潰。

**2. Pipe 每次連線用完即關**
上面的架構是「每次指令開一條新連線」，簡單穩定。如果你需要雙向溝通（例如 Dalamud 回傳行情數據給 Wails），可以升級成雙向 Pipe 或改用 TCP localhost，要的話我可以再補上。

要雙向回傳資料的版本嗎？

---