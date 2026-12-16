using System.Net;
using EventRegistration.API.Tests.Infrastructure;
using FluentAssertions;

namespace EventRegistration.API.Tests.EndToEndTests;

public class RateLimitingTests
{
    [Fact]
    public async Task GlobalLimiter_SharesLimitAcrossRoutesAndSeparatesConnectionIps()
    {
        await using var factory = new EventRegistrationApiFactory()
            .WithWebHostBuilder(builder => builder.UseSetting("https_port", "443"));
        using var client = factory.CreateClient();
        var firstIp = IPAddress.Parse("192.0.2.1");

        for (var i = 0; i < 100; i++)
        {
            var context = await factory.Server.SendAsync(request =>
            {
                request.Request.Scheme = "https";
                request.Request.Path = i % 2 == 0 ? "/api/events" : "/api/events/1/ticket-types";
                request.Connection.RemoteIpAddress = firstIp;
            });

            context.Response.StatusCode.Should().Be((int)HttpStatusCode.OK);
        }

        var rejected = await factory.Server.SendAsync(request =>
        {
            request.Request.Scheme = "https";
            request.Request.Path = "/api/events";
            request.Request.Headers["X-Forwarded-For"] = "192.0.2.2";
            request.Connection.RemoteIpAddress = IPAddress.Parse("::ffff:192.0.2.1");
        });
        rejected.Response.StatusCode.Should().Be((int)HttpStatusCode.TooManyRequests);

        var redirectRequest = await factory.Server.SendAsync(request =>
        {
            request.Request.Scheme = "http";
            request.Request.Path = "/api/events";
            request.Connection.RemoteIpAddress = firstIp;
        });
        redirectRequest.Response.StatusCode.Should().Be((int)HttpStatusCode.TooManyRequests);

        var otherClient = await factory.Server.SendAsync(request =>
        {
            request.Request.Scheme = "https";
            request.Request.Path = "/api/events";
            request.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.2");
        });
        otherClient.Response.StatusCode.Should().Be((int)HttpStatusCode.OK);
    }
}
