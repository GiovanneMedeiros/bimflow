using System.Text.Json;
using BimFlow.Core.Bridge;
using BimFlow.Core.Models;

namespace BimFlow.Core.Tests;

public class BridgeAndCategoryTests
{
    [Theory]
    [InlineData("portas", "OST_Doors")]
    [InlineData("Porta", "OST_Doors")]
    [InlineData("doors", "OST_Doors")]
    [InlineData("  FUNDAÇÕES ", "OST_StructuralFoundation")]
    [InlineData("cômodos", "OST_Rooms")]
    [InlineData("ost_walls", "OST_walls")]
    public void Resolves_category_aliases(string input, string expected)
    {
        Assert.True(CategoryAliases.TryResolve(input, out var key));
        Assert.Equal(expected, key);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("helicópteros")]
    public void Unknown_categories_are_not_resolved(string? input)
    {
        Assert.False(CategoryAliases.TryResolve(input, out _));
    }

    [Fact]
    public void Request_roundtrip_preserves_arguments()
    {
        var args = JsonSerializer.SerializeToElement(new { category = "portas", dry_run = false, ids = new[] { 1L, 2L } });
        var line = BridgeProtocol.Serialize(new BridgeRequest("1", "tok", BridgeCommands.CountElements, args));

        var parsed = BridgeProtocol.ParseRequest(line);

        Assert.Equal(BridgeCommands.CountElements, parsed.Command);
        Assert.Equal("portas", BridgeProtocol.GetString(parsed.Args, "category"));
        Assert.False(BridgeProtocol.GetBool(parsed.Args, "dry_run", defaultValue: true));
        Assert.Equal(new long[] { 1, 2 }, BridgeProtocol.GetLongArray(parsed.Args, "ids"));
    }

    [Fact]
    public void Missing_arguments_fall_back_to_defaults()
    {
        var parsed = BridgeProtocol.ParseRequest("""{"id":"1","token":"t","command":"ping"}""");

        Assert.Null(BridgeProtocol.GetString(parsed.Args, "category"));
        Assert.True(BridgeProtocol.GetBool(parsed.Args, "dry_run", defaultValue: true));
        Assert.Empty(BridgeProtocol.GetLongArray(parsed.Args, "ids"));
    }

    [Theory]
    [InlineData("isso não é json")]
    [InlineData("""{"token":"t","command":"ping"}""")]
    [InlineData("""{"id":"1","token":"t"}""")]
    [InlineData("null")]
    public void Malformed_requests_are_rejected(string line)
    {
        Assert.Throws<BridgeProtocolException>(() => BridgeProtocol.ParseRequest(line));
    }

    [Fact]
    public void Wrong_argument_type_is_rejected()
    {
        var parsed = BridgeProtocol.ParseRequest("""{"id":"1","token":"t","command":"x","args":{"dry_run":"sim"}}""");
        Assert.Throws<BridgeProtocolException>(() => BridgeProtocol.GetBool(parsed.Args, "dry_run", true));
    }

    [Fact]
    public void Response_roundtrip()
    {
        var line = BridgeProtocol.Serialize(BridgeResponse.Success("9", new { total = 12 }));
        var parsed = BridgeProtocol.ParseResponse(line);

        Assert.True(parsed.Ok);
        Assert.Equal(12, parsed.Result!.Value.GetProperty("total").GetInt32());

        var failure = BridgeProtocol.ParseResponse(BridgeProtocol.Serialize(BridgeResponse.Failure("9", "falhou")));
        Assert.False(failure.Ok);
        Assert.Equal("falhou", failure.Error);
    }

    [Fact]
    public void Token_check()
    {
        var token = BridgeProtocol.NewToken();

        Assert.Equal(64, token.Length);
        Assert.True(BridgeProtocol.TokenMatches(token, token));
        var tampered = token[..^1] + (token[^1] == '0' ? '1' : '0');
        Assert.False(BridgeProtocol.TokenMatches(token, tampered));
        Assert.False(BridgeProtocol.TokenMatches(token, null));
        Assert.False(BridgeProtocol.TokenMatches(token, ""));
    }

    [Fact]
    public void Write_commands_are_a_subset_of_all_commands()
    {
        Assert.True(BridgeCommands.Writes.IsSubsetOf(BridgeCommands.All));
    }
}
