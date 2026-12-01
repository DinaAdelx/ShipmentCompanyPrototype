using Microsoft.Extensions.Logging;
using ShipmentERP.Application.Common;

namespace ShipmentERP.Infrastructure.ExternalIntegrations;

/// <summary>
/// Simulated FedEx carrier adapter implementing ICarrierApiAdapter.
/// In production, replace with HttpClient calls to FedEx Ship & Track REST APIs using OAuth2 client credentials.
/// </summary>
public class SimulatedFedExAdapter : ICarrierApiAdapter
{
    private readonly ILogger<SimulatedFedExAdapter> _logger;
    public SimulatedFedExAdapter(ILogger<SimulatedFedExAdapter> logger) => _logger = logger;

    public string ProviderCode => "FEDEX";
    public string ProviderName => "FedEx Freight (Simulated)";

    public Task<CarrierBookingResult> BookShipmentAsync(CarrierBookingRequest request, CancellationToken ct = default)
    {
        var extRef = $"FDX-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        _logger.LogInformation("[SimulatedFedEx] Booked {Tracking} -> {ExtRef} ({Origin} to {Dest}, {Weight}kg)",
            request.TrackingNumber, extRef, request.OriginCity, request.DestinationCity, request.WeightKg);

        return Task.FromResult(new CarrierBookingResult(
            true,
            ProviderName,
            extRef,
            "Estimated 2-3 business days via FedEx Priority Freight"));
    }

    public Task<CarrierTrackingUpdate> GetTrackingAsync(string externalReference, CancellationToken ct = default)
    {
        return Task.FromResult(new CarrierTrackingUpdate(
            externalReference,
            "InTransit",
            "Memphis Regional Hub, TN",
            DateTime.UtcNow));
    }
}

/// <summary>
/// Simulated DHL carrier adapter proving pluggable provider architecture (ERP-15).
/// </summary>
public class SimulatedDhlAdapter : ICarrierApiAdapter
{
    private readonly ILogger<SimulatedDhlAdapter> _logger;
    public SimulatedDhlAdapter(ILogger<SimulatedDhlAdapter> logger) => _logger = logger;

    public string ProviderCode => "DHL";
    public string ProviderName => "DHL Global Forwarding (Simulated)";

    public Task<CarrierBookingResult> BookShipmentAsync(CarrierBookingRequest request, CancellationToken ct = default)
    {
        var extRef = $"DHL-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        _logger.LogInformation("[SimulatedDHL] Booked {Tracking} -> {ExtRef}", request.TrackingNumber, extRef);

        return Task.FromResult(new CarrierBookingResult(
            true,
            ProviderName,
            extRef,
            "Estimated 1-2 business days via DHL Express Cargo"));
    }

    public Task<CarrierTrackingUpdate> GetTrackingAsync(string externalReference, CancellationToken ct = default)
    {
        return Task.FromResult(new CarrierTrackingUpdate(
            externalReference,
            "InTransit",
            "Frankfurt Gateway Hub, DE",
            DateTime.UtcNow));
    }
}

/// <summary>
/// Simulated Email Notification adapter. In production, swap with SendGrid / Amazon SES / SMTP client.
/// </summary>
public class SimulatedEmailAdapter : IEmailNotificationAdapter
{
    private readonly ILogger<SimulatedEmailAdapter> _logger;
    public SimulatedEmailAdapter(ILogger<SimulatedEmailAdapter> logger) => _logger = logger;

    public Task<bool> SendEmailAsync(string toEmail, string subject, string body, CancellationToken ct = default)
    {
        _logger.LogInformation("[SimulatedEmail] To: {To} | Subject: {Subject} | Body: {Body}", toEmail, subject, body);
        return Task.FromResult(true);
    }
}

/// <summary>
/// Simulated Payment Gateway adapter. In production, swap with Stripe / Adyen SDK.
/// </summary>
public class SimulatedPaymentGatewayAdapter : IPaymentGatewayAdapter
{
    private readonly ILogger<SimulatedPaymentGatewayAdapter> _logger;
    public SimulatedPaymentGatewayAdapter(ILogger<SimulatedPaymentGatewayAdapter> logger) => _logger = logger;

    public Task<PaymentGatewayResult> ChargeAsync(PaymentGatewayRequest request, CancellationToken ct = default)
    {
        var txId = $"PAY-{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
        _logger.LogInformation("[SimulatedPaymentGateway] Charged {Amount} {Currency} for {Invoice} -> {TxId}",
            request.Amount, request.Currency, request.InvoiceNumber, txId);

        return Task.FromResult(new PaymentGatewayResult(true, txId, "Payment authorized by simulated gateway"));
    }
}
