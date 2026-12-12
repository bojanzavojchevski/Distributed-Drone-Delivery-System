namespace ControlService.Domain.Enums;

public enum DeliveryStatus
{
    Pending,
    Assigned,
    PickedUp,
    InTransit,
    Delivered,
    AtTransferPoint,
    RecoveryRequired,
    Failed,
}
