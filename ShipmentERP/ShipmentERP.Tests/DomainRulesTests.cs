using FluentAssertions;
using ShipmentERP.Domain.BusinessRules;
using ShipmentERP.Domain.Entities;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.ValueObjects;

namespace ShipmentERP.Tests;

public class DomainRulesTests
{
    [Fact]
    public void ShipmentLifecycleRules_ValidTransition_UpdatesStatusAndHistory()
    {
        var shipment = new Shipment { TrackingNumber = "SHP-TEST-1", Status = ShipmentStatus.Created };
        shipment.TransitionTo(ShipmentStatus.WarehouseChecked, "Newark, NJ", "Checked", "ops");
        shipment.TransitionTo(ShipmentStatus.CarrierAssigned, "Newark, NJ", "Assigned", "ops");
        shipment.TransitionTo(ShipmentStatus.Dispatched, "Newark, NJ", "Dispatched", "ops");

        shipment.Status.Should().Be(ShipmentStatus.Dispatched);
        shipment.DispatchedAt.Should().NotBeNull();
        shipment.TrackingHistory.Should().HaveCount(3);
    }

    [Fact]
    public void ShipmentLifecycleRules_InvalidTransition_ThrowsDomainException()
    {
        var shipment = new Shipment { TrackingNumber = "SHP-TEST-2", Status = ShipmentStatus.Created };
        var act = () => shipment.TransitionTo(ShipmentStatus.Delivered, "LA", "Jump", "ops");

        act.Should().Throw<DomainException>()
            .Which.Code.Should().Be("INVALID_SHIPMENT_TRANSITION");
    }

    [Fact]
    public void Money_AddSameCurrency_ReturnsSum()
    {
        var total = new Money(100m, "USD").Add(new Money(50.5m, "USD"));
        total.Amount.Should().Be(150.5m);
    }

    [Fact]
    public void Money_AddDifferentCurrency_ThrowsInvalidOperation()
    {
        var act = () => new Money(100m, "USD").Add(new Money(50m, "EUR"));
        act.Should().Throw<InvalidOperationException>();
    }
}
