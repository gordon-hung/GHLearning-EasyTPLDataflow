using System.Net;
using System.Net.Http.Json;
using GHLearning.TPLDataflowSample.SharedKernel;
using GHLearning.TPLDataflowSample.WebApi.Controllers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace GHLearning.TPLDataflowSample.WebApiTests;

public sealed class WebApiTests
{
	private readonly DataflowMessage _message = new("0912345678", "hello");

	[Theory]
	[InlineData("Broadcast-Block", Dataflows.BroadcastBlock)]
	[InlineData("Batch-Block", Dataflows.BatchBlock)]
	[InlineData("Batch-Trigger-Block", Dataflows.BatchTimerBlock)]
	[InlineData("Batch-RX-Block", Dataflows.BatchRXBlock)]
	public async Task Endpoint_Passes_Message_To_Matching_Dataflow(string path, Dataflows dataflow)
	{
		var handlers = Enum.GetValues<Dataflows>().ToDictionary(x => x, _ => Substitute.For<IDataflowHandler>());
		using var factory = new WebApplicationFactory<TPLDataflowController>().WithWebHostBuilder(builder => builder
			.ConfigureTestServices(services =>
			{
				foreach (var (key, handler) in handlers)
				{
					services.AddKeyedSingleton(key, handler);
				}
			}));
		using var client = factory.CreateClient();

		using var response = await client.PostAsJsonAsync($"/api/TPLDataflow/{path}", _message);

		response.EnsureSuccessStatusCode();
		foreach (var (key, handler) in handlers)
		{
			await handler.Received(key == dataflow ? 1 : 0).HandlerAsync(_message, Arg.Any<CancellationToken>());
		}
	}

	[Fact]
	public async Task Real_Pipeline_Accepts_Message()
	{
		// The Facebook, LINE and Telegram services of this sample only write logs.
		using var factory = new WebApplicationFactory<TPLDataflowController>();
		using var client = factory.CreateClient();

		using var response = await client.PostAsJsonAsync("/api/TPLDataflow/Broadcast-Block", _message);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
	}

	[Theory]
	[InlineData("Development", "/live", HttpStatusCode.OK)]
	[InlineData("Development", "/healthz", HttpStatusCode.OK)]
	[InlineData("Development", "/api/info", HttpStatusCode.OK)]
	[InlineData("Development", "/openapi/v1.json", HttpStatusCode.OK)]
	[InlineData("Production", "/openapi/v1.json", HttpStatusCode.NotFound)]
	public async Task Endpoint_Responds(string environment, string path, HttpStatusCode expected)
	{
		await using var factory = new WebApplicationFactory<TPLDataflowController>().WithWebHostBuilder(builder => builder.UseEnvironment(environment));
		using var client = factory.CreateClient();

		using var response = await client.GetAsync(path);

		Assert.Equal(expected, response.StatusCode);
	}
}
