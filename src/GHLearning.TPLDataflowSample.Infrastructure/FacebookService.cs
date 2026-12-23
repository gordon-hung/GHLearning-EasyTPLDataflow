using GHLearning.TPLDataflowSample.Core.Facebook;
using GHLearning.TPLDataflowSample.SharedKernel;
using Microsoft.Extensions.Logging;

namespace GHLearning.TPLDataflowSample.Infrastructure;

internal class FacebookService(
	ILogger<FacebookService> logger,
	TimeProvider timeProvider) : IFacebookService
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
