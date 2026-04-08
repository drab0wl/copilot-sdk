/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Microsoft Corporation. All rights reserved.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json;
using System.Text.Json.Serialization;
using Xunit;

namespace GitHub.Copilot.SDK.Test;

[JsonSerializable(typeof(McpOAuthResult))]
internal partial class McpOAuthTestJsonContext : JsonSerializerContext;

public class McpOAuthTests
{
    private static readonly JsonSerializerOptions s_jsonOptions = new(JsonSerializerDefaults.Web)
    {
        TypeInfoResolver = McpOAuthTestJsonContext.Default,
    };

    [Fact]
    public void McpOAuthResult_Serializes_Kind()
    {
        var result = new McpOAuthResult { Kind = "completed" };
        var json = JsonSerializer.Serialize(result, s_jsonOptions);
        Assert.Contains("\"kind\":\"completed\"", json);
    }

    [Fact]
    public void McpOAuthResult_Deserializes_Kind()
    {
        var json = """{"kind":"completed"}""";
        var result = JsonSerializer.Deserialize<McpOAuthResult>(json, s_jsonOptions)!;
        Assert.Equal("completed", result.Kind);
    }

    [Fact]
    public void McpOAuthResult_Default_Kind_Is_Empty()
    {
        var result = new McpOAuthResult();
        Assert.Equal(string.Empty, result.Kind);
    }

    [Fact]
    public void SessionConfig_OnMcpOAuthRequest_DefaultsToNull()
    {
        var config = new SessionConfig();
        Assert.Null(config.OnMcpOAuthRequest);
    }

    [Fact]
    public void SessionConfig_Clone_PreservesOnMcpOAuthRequest()
    {
        McpOAuthRequestHandler handler = (_, _) =>
            Task.FromResult(new McpOAuthResult { Kind = "completed" });

        var config = new SessionConfig
        {
            OnPermissionRequest = PermissionHandler.ApproveAll,
            OnMcpOAuthRequest = handler,
        };

        var clone = config.Clone();

        Assert.Same(handler, clone.OnMcpOAuthRequest);
    }

    [Fact]
    public void SessionConfig_Clone_PreservesNullOnMcpOAuthRequest()
    {
        var config = new SessionConfig();
        var clone = config.Clone();

        Assert.Null(clone.OnMcpOAuthRequest);
    }

    [Fact]
    public void ResumeSessionConfig_OnMcpOAuthRequest_DefaultsToNull()
    {
        var config = new ResumeSessionConfig();
        Assert.Null(config.OnMcpOAuthRequest);
    }

    [Fact]
    public void ResumeSessionConfig_Clone_PreservesOnMcpOAuthRequest()
    {
        McpOAuthRequestHandler handler = (_, _) =>
            Task.FromResult(new McpOAuthResult { Kind = "completed" });

        var config = new ResumeSessionConfig
        {
            OnPermissionRequest = PermissionHandler.ApproveAll,
            OnMcpOAuthRequest = handler,
        };

        var clone = config.Clone();

        Assert.Same(handler, clone.OnMcpOAuthRequest);
    }

    [Fact]
    public void ResumeSessionConfig_Clone_PreservesNullOnMcpOAuthRequest()
    {
        var config = new ResumeSessionConfig();
        var clone = config.Clone();

        Assert.Null(clone.OnMcpOAuthRequest);
    }

    [Fact]
    public async Task McpOAuthRequestHandler_Can_Be_Invoked()
    {
        var invoked = false;
        McpOAuthRequestHandler handler = (request, ct) =>
        {
            invoked = true;
            Assert.Equal("req-123", request.RequestId);
            Assert.Equal("my-server", request.ServerName);
            Assert.Equal("https://mcp.example.com", request.ServerUrl);
            return Task.FromResult(new McpOAuthResult { Kind = "completed" });
        };

        var oauthRequest = new McpOauthRequiredData
        {
            RequestId = "req-123",
            ServerName = "my-server",
            ServerUrl = "https://mcp.example.com",
        };

        var result = await handler(oauthRequest, CancellationToken.None);

        Assert.True(invoked);
        Assert.Equal("completed", result.Kind);
    }

    [Fact]
    public async Task McpOAuthRequestHandler_Receives_StaticClientConfig()
    {
        McpOAuthRequestHandler handler = (request, _) =>
        {
            Assert.NotNull(request.StaticClientConfig);
            Assert.Equal("client-id-123", request.StaticClientConfig!.ClientId);
            Assert.True(request.StaticClientConfig.PublicClient);
            return Task.FromResult(new McpOAuthResult { Kind = "completed" });
        };

        var oauthRequest = new McpOauthRequiredData
        {
            RequestId = "req-456",
            ServerName = "oauth-server",
            ServerUrl = "https://oauth.example.com",
            StaticClientConfig = new McpOauthRequiredDataStaticClientConfig
            {
                ClientId = "client-id-123",
                PublicClient = true,
            },
        };

        var result = await handler(oauthRequest, CancellationToken.None);
        Assert.Equal("completed", result.Kind);
    }

    [Fact]
    public async Task McpOAuthRequestHandler_Respects_CancellationToken()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        McpOAuthRequestHandler handler = (_, ct) =>
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(new McpOAuthResult { Kind = "completed" });
        };

        var oauthRequest = new McpOauthRequiredData
        {
            RequestId = "req-789",
            ServerName = "server",
            ServerUrl = "https://example.com",
        };

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => handler(oauthRequest, cts.Token));
    }
}
