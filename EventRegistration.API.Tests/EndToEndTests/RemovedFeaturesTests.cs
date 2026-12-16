using EventRegistration.API.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using System.Net;

namespace EventRegistration.API.Tests.EndToEndTests;

public class RemovedFeaturesTests : IClassFixture<EventRegistrationApiFactory>
{
    private readonly EventRegistrationApiFactory _factory;

    public RemovedFeaturesTests(EventRegistrationApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task WeatherForecast_ShouldReturnNotFound()
    {
        using var factory = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.AddRateLimiter(_ => { })));
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/weatherforecast");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
