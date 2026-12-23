# ghlearning-tpl-dataflow-sample

[![.NET](https://github.com/gordon-hung/ghlearning-tpl-dataflow-sample/actions/workflows/dotnet.yml/badge.svg)](https://github.com/gordon-hung/ghlearning-tpl-dataflow-sample/actions/workflows/dotnet.yml) [![codecov](https://codecov.io/github/gordon-hung/ghlearning-tpl-dataflow-sample/graph/badge.svg)](https://codecov.io/github/gordon-hung/ghlearning-tpl-dataflow-sample)

**English** | [繁體中文](README.zh-TW.md)

A Web API that demonstrates the **TPL Dataflow** library (`System.Threading.Tasks.Dataflow`) and **Rx.NET**, using a notification scenario that fans messages out to Facebook, LINE and Telegram services.

The Task Parallel Library (TPL) provides dataflow components that make concurrency-enabled applications more robust. Together they are called the TPL Dataflow Library. The dataflow model promotes actor-based programming with in-process message passing for coarse-grained dataflow and pipelining tasks. The components build on the TPL's types and scheduling infrastructure and integrate with async support in C#, Visual Basic and F#. They are useful when several operations must communicate asynchronously, or when you want to process data as it becomes available - for example, an application that processes frames from a web camera can build a pipeline of blocks that enhance each frame as soon as it arrives.

## Endpoints

| Method | Path | Handler |
|---|---|---|
| `POST` | `/api/TPLDataflow/Broadcast-Block` | `BroadcastBlockDataflowHandler` |
| `POST` | `/api/TPLDataflow/Batch-Block` | `BatchBlockDataflowHandler` |
| `POST` | `/api/TPLDataflow/Batch-Trigger-Block` | `BatchTimerBlockDataflowHandler` (batch flushed by a timer) |
| `POST` | `/api/TPLDataflow/Batch-RX-Block` | `BatchRXBlockDataflowHandler` (batching with Rx `Buffer`) |

## Project structure

| Project | Responsibility |
|---|---|
| `GHLearning.TPLDataflowSample.SharedKernel` | `IDataflowHandler`, `DataflowMessage`, `ICommunicationService` |
| `GHLearning.TPLDataflowSample.Core` | `IFacebookService`, `ILineService`, `ITelegramService` |
| `GHLearning.TPLDataflowSample.Infrastructure` | Service implementations and `PhoneUtensil` |
| `GHLearning.TPLDataflowSample.Application` | The dataflow handlers |
| `GHLearning.TPLDataflowSample.WebApi` | `TPLDataflowController`, `Program.cs` |
| `test/*` | Application, infrastructure and Web API tests |

## Dataflow blocks

### BufferBlock&lt;T&gt;
A general-purpose asynchronous messaging structure: a first-in, first-out (FIFO) queue that can be written to by multiple sources and read from by multiple targets. When a target receives a message it is removed from the queue, so although a `BufferBlock<T>` can have multiple targets, only one target receives each message. Use it to pass multiple messages to another component that must receive every message.

### BroadcastBlock&lt;T&gt;
Useful when you pass multiple messages to another component but that component only needs the most recent value. It is also useful for broadcasting a message to multiple components.

### ActionBlock&lt;T&gt;
A target block that calls a delegate when it receives data - think of it as a delegate that runs asynchronously when data becomes available. The delegate can be `Action<T>` or `Func<TInput, Task>`. With `Action<T>`, processing of each item is complete when the delegate returns; with `Func<TInput, Task>`, it is complete when the returned `Task` completes. Both allow synchronous and asynchronous processing of each item.

### TransformBlock&lt;TInput, TOutput&gt;
Like `ActionBlock<TInput>`, but acts as both a source and a target: the delegate returns a `TOutput`. It can be `Func<TInput, TOutput>` or `Func<TInput, Task<TOutput>>`, with the same completion rules as above.

### BatchBlock&lt;T&gt;
Combines sets of input data, called batches, into arrays of output data. You specify the batch size when you create it; once it has received that many items it asynchronously propagates an array containing them. If it is completed without enough items for a full batch, it propagates a final array with the remaining items.

`BatchBlock<T>` runs in **greedy** (default) or **non-greedy** mode. In greedy mode it accepts every offered message and propagates an array after receiving the batch size. In non-greedy mode it postpones incoming messages until enough sources have offered messages to form a batch. Greedy mode usually performs better because it has less processing overhead; use non-greedy mode when you must coordinate consumption from multiple sources atomically. Set `Greedy` to `false` in the `dataflowBlockOptions` of the constructor to use non-greedy mode.

### Rx (Reactive Extensions)
Rx is a library for asynchronous and event-based programming. It extends LINQ so that asynchronous data streams and event streams can be handled more easily, implementing the observer pattern so events and data streams can be queried and composed like collections.

## Getting started

Prerequisite: [.NET 11 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet build
dotnet test
dotnet run --project src/GHLearning.TPLDataflowSample.WebApi
```

No external service is needed: the Facebook, LINE and Telegram services are replaced with substitutes.

## Sources

- [Dataflow (Task Parallel Library)](https://learn.microsoft.com/dotnet/standard/parallel-programming/dataflow-task-parallel-library)
- [Rx.NET on GitHub](https://github.com/dotnet/reactive)

## For AI agents

See [AGENTS.md](AGENTS.md) for repository conventions and commands.
