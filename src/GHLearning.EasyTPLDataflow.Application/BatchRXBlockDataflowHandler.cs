using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Threading.Tasks.Dataflow;
using GHLearning.EasyTPLDataflow.Core.Facebook;
using GHLearning.EasyTPLDataflow.Core.Line;
using GHLearning.EasyTPLDataflow.Core.Telegram;
using GHLearning.EasyTPLDataflow.SharedKernel;
using Microsoft.Extensions.Logging;

namespace GHLearning.EasyTPLDataflow.Application;

internal class BatchRXBlockDataflowHandler(
	ILogger<BatchRXBlockDataflowHandler> logger,
	IPhoneUtensil phoneUtensil,
	IFacebookService facebookService,
	ILineService lineService,
	ITelegramService telegramService) : IDataflowHandler, IDisposable, IAsyncDisposable
{
	private readonly SemaphoreSlim _semaphoreSlim = new(1, 1);
	private readonly CancellationTokenSource _cancellationTokenSource = new();
	private Subject<DataflowMessage?>? _messageSubject;
	private bool _disposedValue;

	public async Task HandlerAsync(DataflowMessage message, CancellationToken cancellationToken = default)
	{
		if (_messageSubject is null)
		{
			await PrepareAsync(cancellationToken).ConfigureAwait(false);
		}

		_messageSubject?.OnNext(message);
	}

	public ValueTask DisposeAsync()
	{
		Dispose(true);
		GC.SuppressFinalize(this);

		return ValueTask.CompletedTask;
	}

	public void Dispose()
	{
		// 請勿變更此程式碼。請將清除程式碼放入 'Dispose(bool disposing)' 方法
		Dispose(disposing: true);
		GC.SuppressFinalize(this);
	}

	protected virtual void Dispose(bool disposing)
	{
		if (!_disposedValue)
		{
			if (disposing)
			{
				_messageSubject?.OnCompleted();
				_cancellationTokenSource.Cancel();
			}

			_cancellationTokenSource.Dispose();
			_disposedValue = true;
		}
	}

	private async Task PrepareAsync(CancellationToken cancellationToken = default)
	{
		using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _cancellationTokenSource.Token);

		await _semaphoreSlim.WaitAsync(cts.Token).ConfigureAwait(false);

		try
		{
			if (_messageSubject is not null)
				return;

			var linkOptions = new DataflowLinkOptions()
			{
				PropagateCompletion = true
			};

			async Task SendMessageAsync(ICommunicationService service, DataflowMessage[] messages, CancellationToken cancellationToken)
			{
				try
				{
					foreach (var message in messages)
					{
						await service.SendMessageAsync(message, cancellationToken).ConfigureAwait(false);
					}
				}
				catch (Exception ex)
				{
					logger.LogError(ex, "發送訊息時發生錯誤");
				}
			}

			// 建立ActionBlock
			ActionBlock<DataflowMessage[]> CreateActionBlock(Func<DataflowMessage[], Task> action)
			{
				return new ActionBlock<DataflowMessage[]>(action);
			}

			var facebookActionBlock = CreateActionBlock((DataflowMessage[] msg) => SendMessageAsync(facebookService, msg, cancellationToken));
			var lineActionBlock = CreateActionBlock((DataflowMessage[] msg) => SendMessageAsync(lineService, msg, cancellationToken));
			var telegramActionBlock = CreateActionBlock((DataflowMessage[] msg) => SendMessageAsync(telegramService, msg, cancellationToken));

			// BroadcastBlock來直接連接
			var broadcastMessageBlock = new BroadcastBlock<DataflowMessage[]>(msg => msg);
			broadcastMessageBlock.LinkTo(facebookActionBlock, linkOptions);
			broadcastMessageBlock.LinkTo(lineActionBlock, linkOptions);
			broadcastMessageBlock.LinkTo(telegramActionBlock, linkOptions);

			// 號碼隱藏處理
			var hidePhoneNumberBlock = new TransformBlock<DataflowMessage[]?, DataflowMessage[]>(msgs =>
			{
				ArgumentNullException.ThrowIfNull(msgs);

				var transform = new List<DataflowMessage>();
				foreach (var msg in msgs)
				{
					var phone = phoneUtensil.HidePhoneNumber(msg.Phone);
					transform.Add(new DataflowMessage(Phone: phone, Message: msg.Message));
				}

				return [.. transform];
			});

			hidePhoneNumberBlock.LinkTo(broadcastMessageBlock, linkOptions);

			_messageSubject = new Subject<DataflowMessage?>();
			_messageSubject
			   .Buffer(TimeSpan.FromSeconds(30), 10)  // 每 30 秒或累積 10 條訊息，就進行批次處理
			   .Where(batch => batch.Any())  // 只處理有訊息的批次
			   .Do(batch => hidePhoneNumberBlock.Post(item: [.. batch!]))
			   .Subscribe();
		}
		finally
		{
			_semaphoreSlim.Release();
		}
	}
}
