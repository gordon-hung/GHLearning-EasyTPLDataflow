using GHLearning.TPLDataflowSample.Core.Line;
using GHLearning.TPLDataflowSample.SharedKernel;
using Microsoft.Extensions.Logging;

namespace GHLearning.TPLDataflowSample.Infrastructure;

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
