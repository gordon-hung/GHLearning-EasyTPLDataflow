using System.Collections.Concurrent;
using GHLearning.TPLDataflowSample.Core.Facebook;
using GHLearning.TPLDataflowSample.Core.Line;
using GHLearning.TPLDataflowSample.Core.Telegram;
using GHLearning.TPLDataflowSample.SharedKernel;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace GHLearning.TPLDataflowSample.ApplicationTests;

/// <summary>
/// Runs the real pipelines against substitutes, so no message ever reaches Facebook, LINE or Telegram.
/// </summary>
public sealed class DataflowHandlerTests : IAsyncDisposable
{
	private const int BatchSize = 10;
	private static readonly TimeSpan _Timeout = TimeSpan.FromSeconds(20);

	private readonly ConcurrentQueue<DataflowMessage> _facebook = new();
	private readonly ConcurrentQueue<DataflowMessage> _line = new();
	private readonly ConcurrentQueue<DataflowMessage> _telegram = new();
	private readonly IFacebookService _facebookService = Substitute.For<IFacebookService>();
	private readonly ServiceProvider _services;

	public DataflowHandlerTests()
	{
		var lineService = Substitute.For<ILineService>();
		var telegramService = Substitute.For<ITelegramService>();
		var phoneUtensil = Substitute.For<IPhoneUtensil>();
		Record(_facebookService, _facebook);
		Record(lineService, _line);
		Record(telegramService, _telegram);
		phoneUtensil.HidePhoneNumber(Arg.Any<string>()).Returns(x => $"hidden:{x.Arg<string>()}");

		_services = new ServiceCollection()
			.AddLogging()
			.AddApplication()
			.AddSingleton(phoneUtensil)
			.AddSingleton(_facebookService)
			.AddSingleton(lineService)
			.AddSingleton(telegramService)
			.BuildServiceProvider();
	}

	public ValueTask DisposeAsync() => _services.DisposeAsync();

	[Theory]
	[InlineData(Dataflows.BroadcastBlock)]
	[InlineData(Dataflows.BatchBlock)]
	[InlineData(Dataflows.BatchTimerBlock)]
	[InlineData(Dataflows.BatchRXBlock)]
	public async Task Every_Channel_Receives_Messages_With_Hidden_Phone(Dataflows dataflow)
	{
		var sut = _services.GetRequiredKeyedService<IDataflowHandler>(dataflow);

		await PostUntilDeliveredAsync(sut, _facebook, _line, _telegram);

		foreach (var channel in new[] { _facebook, _line, _telegram })
		{
			Assert.All(channel, x => Assert.StartsWith("hidden:", x.Phone));
			Assert.Contains(new DataflowMessage("hidden:0", "message 0"), channel);
		}
	}

	[Theory]
	[InlineData(Dataflows.BroadcastBlock)]
	[InlineData(Dataflows.BatchBlock)]
	[InlineData(Dataflows.BatchTimerBlock)]
	[InlineData(Dataflows.BatchRXBlock)]
	public async Task Failing_Channel_Does_Not_Block_The_Others(Dataflows dataflow)
	{
		_facebookService.SendMessageAsync(Arg.Any<DataflowMessage>(), Arg.Any<CancellationToken>())
			.Returns(Task.FromException(new InvalidOperationException("facebook is down")));
		var sut = _services.GetRequiredKeyedService<IDataflowHandler>(dataflow);

		await PostUntilDeliveredAsync(sut, _line, _telegram);

		Assert.Empty(_facebook);
	}

	[Theory]
	[InlineData(Dataflows.BatchBlock)]
	[InlineData(Dataflows.BatchRXBlock)]
	public async Task Batch_Waits_For_Enough_Messages(Dataflows dataflow)
	{
		var sut = _services.GetRequiredKeyedService<IDataflowHandler>(dataflow);
		for (var i = 0; i < BatchSize - 1; i++)
		{
			await sut.HandlerAsync(new DataflowMessage($"{i}", $"message {i}"));
		}

		await Task.Delay(200);
		Assert.Empty(_line);

		await sut.HandlerAsync(new DataflowMessage("last", "last"));
		await WaitAsync(() => _line.Count == BatchSize);
	}

	[Theory]
	[InlineData(Dataflows.BatchBlock)]
	[InlineData(Dataflows.BatchTimerBlock)]
	[InlineData(Dataflows.BatchRXBlock)]
	public async Task Dispose_Flushes_Incomplete_Batch(Dataflows dataflow)
	{
		var sut = _services.GetRequiredKeyedService<IDataflowHandler>(dataflow);
		await sut.HandlerAsync(new DataflowMessage("1", "only one"));

		((IDisposable)sut).Dispose();

		await WaitAsync(() => _line.Count == 1);
	}

	[Theory]
	[InlineData(Dataflows.BroadcastBlock)]
	[InlineData(Dataflows.BatchBlock)]
	[InlineData(Dataflows.BatchTimerBlock)]
	[InlineData(Dataflows.BatchRXBlock)]
	public async Task Dispose_Before_First_Message_Can_Be_Repeated(Dataflows dataflow)
	{
		var sut = _services.GetRequiredKeyedService<IDataflowHandler>(dataflow);

		((IDisposable)sut).Dispose();
		await ((IAsyncDisposable)sut).DisposeAsync();
	}

	[Theory]
	[InlineData(Dataflows.BroadcastBlock)]
	[InlineData(Dataflows.BatchBlock)]
	[InlineData(Dataflows.BatchTimerBlock)]
	[InlineData(Dataflows.BatchRXBlock)]
	public async Task Cancelled_First_Request_Does_Not_Cancel_Delivery(Dataflows dataflow)
	{
		var tokens = new ConcurrentQueue<CancellationToken>();
		_facebookService.SendMessageAsync(Arg.Any<DataflowMessage>(), Arg.Any<CancellationToken>())
			.Returns(x =>
			{
				tokens.Enqueue(x.Arg<CancellationToken>());
				return Task.CompletedTask;
			});
		var sut = _services.GetRequiredKeyedService<IDataflowHandler>(dataflow);
		using var firstRequest = new CancellationTokenSource();
		await sut.HandlerAsync(new DataflowMessage("first", "first"), firstRequest.Token);
		await firstRequest.CancelAsync();

		await PostUntilDeliveredAsync(sut, _line);
		await WaitAsync(() => !tokens.IsEmpty);

		Assert.All(tokens, x => Assert.False(x.IsCancellationRequested));
	}

	private static void Record(ICommunicationService service, ConcurrentQueue<DataflowMessage> channel)
		=> service.SendMessageAsync(Arg.Any<DataflowMessage>(), Arg.Any<CancellationToken>())
			.Returns(x =>
			{
				channel.Enqueue(x.Arg<DataflowMessage>());
				return Task.CompletedTask;
			});

	private static async Task PostUntilDeliveredAsync(IDataflowHandler sut, params ConcurrentQueue<DataflowMessage>[] channels)
	{
		// BroadcastBlock only keeps the newest message, so each one is delivered before the next is posted.
		for (var i = 0; i < BatchSize; i++)
		{
			await sut.HandlerAsync(new DataflowMessage($"{i}", $"message {i}")).ConfigureAwait(true);
			await Task.Delay(20).ConfigureAwait(true);
		}

		((IDisposable)sut).Dispose();
		await WaitAsync(() => channels.All(x => x.Any(m => m.Message == "message 0"))).ConfigureAwait(true);
	}

	private static async Task WaitAsync(Func<bool> condition)
	{
		using var cts = new CancellationTokenSource(_Timeout);
		while (!condition())
		{
			await Task.Delay(20, cts.Token).ConfigureAwait(true);
		}
	}
}
