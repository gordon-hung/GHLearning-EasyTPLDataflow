using GHLearning.EasyTPLDataflow.Infrastructure;
using GHLearning.EasyTPLDataflow.SharedKernel;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace GHLearning.EasyTPLDataflow.InfrastructureTests;
public class LineServiceTest
{
	[Fact]
	public async Task SendMessageAsync()
	{
		var fakeLogger = NullLogger<LineService>.Instance;
		var fakeTimeProvider = Substitute.For<TimeProvider>();

		var sut = new LineService(fakeLogger, fakeTimeProvider);

		var cancellationTokenSource = new CancellationTokenSource();

		await sut.SendMessageAsync(
			message: new DataflowMessage(
				Phone: "0912345678",
				Message: "Hello, World!"),
			cancellationToken: cancellationTokenSource.Token);
	}
}
