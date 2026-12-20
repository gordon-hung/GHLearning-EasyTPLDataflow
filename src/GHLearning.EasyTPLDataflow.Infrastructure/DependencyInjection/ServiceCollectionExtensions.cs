using GHLearning.EasyTPLDataflow.Core.Facebook;
using GHLearning.EasyTPLDataflow.Core.Line;
using GHLearning.EasyTPLDataflow.Core.Telegram;
using GHLearning.EasyTPLDataflow.Infrastructure;
using GHLearning.EasyTPLDataflow.SharedKernel;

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
