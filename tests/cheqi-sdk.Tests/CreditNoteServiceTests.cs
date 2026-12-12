using System.Security.Cryptography;
using Cheqi.Sdk.CreditNote;
using Cheqi.Sdk.Models.Generated;
using Cheqi.Sdk.Tests.TestSupport;
using Xunit;

namespace Cheqi.Sdk.Tests;

public sealed class CreditNoteServiceTests
{
    [Fact]
    public async Task AlreadyEncryptedCreditNoteCanBeSubmittedWithoutRematching()
    {
        using var harness = new SdkHarness();
        harness.Enqueue(202, SdkHarness.Submitted);
        var envelope = new EncryptedCreditNoteEnvelope("match-original", "parent-1", new());
        var result = await harness.Sdk.CreditNoteService.SubmitEncryptedCreditNoteAsync(envelope,
            Http.RequestOptions.WithAccessToken("explicit-token"));
        Assert.Equal("receipt-1", result.CheqiReceiptId);
        var request = Assert.Single(harness.Requests);
        Assert.Equal("/credit-note/encrypted", request.Path);
        Assert.Equal("Bearer explicit-token", request.Authorization);
        Assert.Equal("parent-1", SdkHarness.Read<EncryptedCreditNoteEnvelope>(request.Body).ParentCheqiReceiptId);
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DefinitiveCreditNoteUsesSeparateEndpointAndParentReference(bool asString)
    {
        using var rsa = RSA.Create(2048);
        using var harness = new SdkHarness();
        var match = System.Text.Json.Nodes.JsonNode.Parse(SdkHarness.Match(rsa: rsa))!;
        match["supplierParty"] = new System.Text.Json.Nodes.JsonObject { ["companyName"] = "Seller" };
        harness.Enqueue(200, match.ToJsonString());
        harness.Enqueue(202, SdkHarness.Submitted);
        object payload = asString ? "{\"totalAmount\":-12.1}" : new { totalAmount = -12.1m };
        var result = await harness.Sdk.CreditNoteService.IssueCreditNoteAsync(SdkHarness.Identification(), "parent-1", payload);
        Assert.True(result.IsAccepted);
        Assert.Equal("parent-1", result.ParentCheqiReceiptId);
        Assert.Equal("/credit-note/encrypted", harness.Requests[1].Path);
        var envelope = SdkHarness.Read<EncryptedCreditNoteEnvelope>(harness.Requests[1].Body);
        Assert.Equal("parent-1", envelope.ParentCheqiReceiptId);
        Assert.All(envelope.DeviceDeliveries, device =>
        {
            using var json = System.Text.Json.JsonDocument.Parse(SdkHarness.Decrypt(device, rsa));
            Assert.Equal(-12.1m, json.RootElement.GetProperty("totalAmount").GetDecimal());
            Assert.Equal("Seller", json.RootElement.GetProperty("supplierParty").GetProperty("companyName").GetString());
        });
        Assert.DoesNotContain("totalAmount", harness.Requests[1].Body);
    }

    [Fact]
    public async Task CreditNoteWithoutDevicesIsRejected()
    {
        using var harness = new SdkHarness();
        harness.Enqueue(200, SdkHarness.Match("DOWNLOAD_FALLBACK"));
        await Assert.ThrowsAsync<ArgumentException>(() => harness.Sdk.CreditNoteService.IssueCreditNoteAsync(SdkHarness.Identification(), "parent", new { totalAmount = -1m }));
        Assert.Single(harness.Requests);
    }
}
