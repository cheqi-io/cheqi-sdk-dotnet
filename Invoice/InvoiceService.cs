using Cheqi.Sdk.Http;
using Cheqi.Sdk.Models.Generated;

namespace Cheqi.Sdk.Invoice;

/// <summary>
/// Tells buyers when their invoice was paid. Issue the invoice itself with <c>ReceiptService.IssueReceiptAsync</c>,
/// using the buyer's <c>InvoiceGrantId</c> and an amount due above zero.
/// </summary>
public sealed class InvoiceService
{
    private readonly ICheqiApiClient _api;

    public InvoiceService(ICheqiApiClient apiClient)
        => _api = apiClient ?? throw new ArgumentNullException(nameof(apiClient));

    /// <summary>Confirms that you received the full payment on <paramref name="paidAt"/>. Safe to repeat.</summary>
    public Task ConfirmPaymentAsync(string cheqiReceiptId, DateOnly paidAt, RequestOptions? options = null, CancellationToken cancellationToken = default)
        => _api.ConfirmInvoicePaymentAsync(cheqiReceiptId, new ConfirmInvoicePaymentRequest(paidAt), options, cancellationToken);

    /// <summary>Withdraws a confirmation after a reversal or a mistake. Safe to repeat.</summary>
    public Task WithdrawPaymentAsync(string cheqiReceiptId, RequestOptions? options = null, CancellationToken cancellationToken = default)
        => _api.WithdrawInvoicePaymentAsync(cheqiReceiptId, options, cancellationToken);
}
