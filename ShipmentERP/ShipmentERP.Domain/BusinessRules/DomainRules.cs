using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.BusinessRules;

public class DomainException : Exception
{
    public string Code { get; }
    public DomainException(string message, string code = "DOMAIN_RULE_VIOLATION") : base(message)
    {
        Code = code;
    }
}

public static class ShipmentLifecycleRules
{
    private static readonly Dictionary<ShipmentStatus, ShipmentStatus[]> AllowedTransitions = new()
    {
        [ShipmentStatus.Created] = [ShipmentStatus.WarehouseChecked, ShipmentStatus.CarrierAssigned, ShipmentStatus.Cancelled],
        [ShipmentStatus.WarehouseChecked] = [ShipmentStatus.CarrierAssigned, ShipmentStatus.Cancelled],
        [ShipmentStatus.CarrierAssigned] = [ShipmentStatus.Dispatched, ShipmentStatus.Delayed, ShipmentStatus.Cancelled],
        [ShipmentStatus.Dispatched] = [ShipmentStatus.InTransit, ShipmentStatus.Delayed, ShipmentStatus.Exception],
        [ShipmentStatus.InTransit] = [ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered, ShipmentStatus.Delayed, ShipmentStatus.Exception],
        [ShipmentStatus.OutForDelivery] = [ShipmentStatus.Delivered, ShipmentStatus.Delayed, ShipmentStatus.Exception],
        [ShipmentStatus.Delayed] = [ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered, ShipmentStatus.Exception],
        [ShipmentStatus.Exception] = [ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered, ShipmentStatus.Cancelled],
        [ShipmentStatus.Delivered] = [],
        [ShipmentStatus.Cancelled] = []
    };

    public static void ValidateTransition(ShipmentStatus current, ShipmentStatus next)
    {
        if (current == next) return;
        if (!AllowedTransitions.TryGetValue(current, out var allowed) || !allowed.Contains(next))
        {
            throw new DomainException(
                $"Invalid shipment status transition from '{current}' to '{next}'.",
                "INVALID_SHIPMENT_TRANSITION");
        }
    }
}
