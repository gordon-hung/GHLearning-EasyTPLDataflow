# ghlearning-tpl-dataflow-sample

[![.NET](https://github.com/gordon-hung/ghlearning-tpl-dataflow-sample/actions/workflows/dotnet.yml/badge.svg)](https://github.com/gordon-hung/ghlearning-tpl-dataflow-sample/actions/workflows/dotnet.yml) [![codecov](https://codecov.io/github/gordon-hung/ghlearning-tpl-dataflow-sample/graph/badge.svg)](https://codecov.io/github/gordon-hung/ghlearning-tpl-dataflow-sample)

[English](README.md) | **繁體中文**

示範 **TPL 資料流程程式庫**（`System.Threading.Tasks.Dataflow`）與 **Rx.NET** 的 Web API，以通知情境將訊息分送到 Facebook、LINE 與 Telegram 服務。

工作平行程式庫（TPL）提供資料流程元件，協助讓啟用並行的應用程式更穩固，這些元件合稱為「TPL 資料流程程式庫」。此資料流程模型以同處理序內的訊息傳遞，支援粗粒度的資料流程與管線工作，推動以 actor 為基礎的程式設計。資料流程元件建置於 TPL 的型別與排程基礎結構之上，並整合 C#、Visual Basic 與 F# 的非同步程式設計支援。當多個作業必須非同步地互相溝通，或想在資料可用時立即處理時，這些元件就很實用。例如處理網路攝影機影像的應用程式，可以建立一條由多個區塊組成的管線，在每個畫面到達時立即進行光源修正或消除紅眼等處理。

## 端點

| 方法 | 路徑 | 處理器 |
|---|---|---|
| `POST` | `/api/TPLDataflow/Broadcast-Block` | `BroadcastBlockDataflowHandler` |
| `POST` | `/api/TPLDataflow/Batch-Block` | `BatchBlockDataflowHandler` |
| `POST` | `/api/TPLDataflow/Batch-Trigger-Block` | `BatchTimerBlockDataflowHandler`（由計時器觸發批次輸出） |
| `POST` | `/api/TPLDataflow/Batch-RX-Block` | `BatchRXBlockDataflowHandler`（以 Rx `Buffer` 批次處理） |

## 專案結構

| 專案 | 職責 |
|---|---|
| `GHLearning.TPLDataflowSample.SharedKernel` | `IDataflowHandler`、`DataflowMessage`、`ICommunicationService` |
| `GHLearning.TPLDataflowSample.Core` | `IFacebookService`、`ILineService`、`ITelegramService` |
| `GHLearning.TPLDataflowSample.Infrastructure` | 服務實作與 `PhoneUtensil` |
| `GHLearning.TPLDataflowSample.Application` | 資料流程處理器 |
| `GHLearning.TPLDataflowSample.WebApi` | `TPLDataflowController`、`Program.cs` |
| `test/*` | 應用層、基礎設施層與 Web API 測試 |

## 資料流程區塊

### BufferBlock&lt;T&gt;
一般用途的非同步傳訊結構：可由多個來源寫入、由多個目標讀取的先進先出（FIFO）佇列。目標接收訊息後，該訊息就會從佇列移除；因此雖然 `BufferBlock<T>` 可以有多個目標，但每則訊息只會有一個目標收到。當您要把多則訊息傳給另一個元件，而該元件必須收到每一則訊息時，就很適合使用。

### BroadcastBlock&lt;T&gt;
當您要把多則訊息傳給另一個元件，但該元件只需要最新的值時很有用；也適合將訊息廣播給多個元件。

### ActionBlock&lt;T&gt;
在收到資料時呼叫委派的目標區塊，可視為資料可用時非同步執行的委派。委派可以是 `Action<T>` 或 `Func<TInput, Task>`。使用 `Action<T>` 時，委派傳回即視為該項目處理完成；使用 `Func<TInput, Task>` 時，傳回的 `Task` 完成才算完成。兩者都能對每個項目進行同步或非同步處理。

### TransformBlock&lt;TInput, TOutput&gt;
與 `ActionBlock<TInput>` 類似，但同時是來源也是目標：委派會傳回 `TOutput`。委派可以是 `Func<TInput, TOutput>` 或 `Func<TInput, Task<TOutput>>`，完成規則與上述相同。

### BatchBlock&lt;T&gt;
將稱為批次的輸入資料集合併為輸出陣列。建立時指定每批大小；收到指定數量的項目後，會非同步散佈包含這些項目的陣列。若在不足一批時被設為完成，會散佈包含剩餘項目的最後一個陣列。

`BatchBlock<T>` 可在 **窮盡（greedy，預設）** 或 **非窮盡（non-greedy）** 模式下運作。窮盡模式會接受每則提供的訊息，並在收滿批次後散佈陣列；非窮盡模式會延後所有傳入訊息，直到來源提供的訊息足以形成一批。窮盡模式的處理負擔較小，效能通常較好；但需要以不可分割的方式協調多個來源的消耗時，可使用非窮盡模式。在建構函式的 `dataflowBlockOptions` 中將 `Greedy` 設為 `false` 即可。

### Rx（Reactive Extensions）
Rx 是處理非同步與事件導向程式設計的函式庫。它擴充 LINQ，讓開發者更容易處理非同步資料流與事件流，並實作觀察者模式，使事件與資料流能像集合一樣被查詢與組合。

## 快速開始

需求：[.NET 11 SDK](https://dotnet.microsoft.com/download)。

```bash
dotnet build
dotnet test
dotnet run --project src/GHLearning.TPLDataflowSample.WebApi
```

不需要外部服務：Facebook、LINE 與 Telegram 服務都換成替身。

## 資料來源

- [資料流程（工作平行程式庫）](https://learn.microsoft.com/zh-tw/dotnet/standard/parallel-programming/dataflow-task-parallel-library)
- [Rx.NET GitHub Repository](https://github.com/dotnet/reactive)

## 給 AI agent

儲存庫慣例與指令請見 [AGENTS.md](AGENTS.md)。
