using GHLearning.EasyTPLDataflow.Core.Line;
using GHLearning.EasyTPLDataflow.SharedKernel;
using Microsoft.Extensions.Logging;

namespace GHLearning.EasyTPLDataflow.Infrastructure;

internal class LineService(
	ILogger<LineService> logger,
	TimeProvider timeProvider) : ILineService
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
