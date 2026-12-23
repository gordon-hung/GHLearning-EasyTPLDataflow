using GHLearning.TPLDataflowSample.Core.Facebook;
using GHLearning.TPLDataflowSample.Core.Line;
using GHLearning.TPLDataflowSample.Core.Telegram;
using GHLearning.TPLDataflowSample.Infrastructure;
using GHLearning.TPLDataflowSample.SharedKernel;

namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddInfrastructure(
		this IServiceCollection services)
		=> services
		.AddSingleton(TimeProvider.System)
		.AddSingleton<IPhoneUtensil, PhoneUtensil>()
		.AddTransient<IFacebookService, FacebookService>()
		.AddTransient<ILineService, LineService>()
		.AddTransient<ITelegramService, TelegramService>();
}
