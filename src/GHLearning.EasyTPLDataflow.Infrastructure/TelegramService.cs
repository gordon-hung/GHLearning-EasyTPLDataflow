using GHLearning.EasyTPLDataflow.Core.Telegram;
using GHLearning.EasyTPLDataflow.SharedKernel;
using Microsoft.Extensions.Logging;

namespace GHLearning.EasyTPLDataflow.Infrastructure;

internal class TelegramService(
	ILogger<TelegramService> logger,
	TimeProvider timeProvider) : ITelegramService
{
	public Task SendMessageAsync(DataflowMessage message, CancellationToken cancellationToken = default)
	{
		logger.LogInformation("{logInformation}", new
		{
			LogAt = timeProvider.GetUtcNow(),
			Message = message
		});

		return Task.CompletedTask;
	}
}
