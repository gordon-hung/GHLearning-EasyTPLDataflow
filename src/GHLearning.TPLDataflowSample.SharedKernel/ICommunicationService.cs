namespace GHLearning.TPLDataflowSample.SharedKernel;

public interface ICommunicationService
{
	Task SendMessageAsync(DataflowMessage message, CancellationToken cancellationToken = default);
}
