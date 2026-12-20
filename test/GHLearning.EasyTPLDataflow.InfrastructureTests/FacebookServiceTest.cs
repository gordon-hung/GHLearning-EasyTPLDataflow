using GHLearning.EasyTPLDataflow.Infrastructure;
using GHLearning.EasyTPLDataflow.SharedKernel;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace GHLearning.EasyTPLDataflow.InfrastructureTests;
public class FacebookServiceTest
{
	[Fact]
	public async Task SendMessageAsync()
	{
		var fakeLogger = NullLogger<FacebookService>.Instance;
		var fakeTimeProvider = Substitute.For<TimeProvider>();

		var sut = new FacebookService(fakeLogger, fakeTimeProvider);

		var cancellationTokenSource = new CancellationTokenSource();

		await sut.SendMessageAsync(
			message: new DataflowMessage(
				Phone: "0912345678",
				Message: "Hello, World!"),
			cancellationToken: cancellationTokenSource.Token);
	}
}
