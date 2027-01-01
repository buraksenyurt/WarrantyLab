namespace WarrantyLab.Core;

public enum PartCategory { Engine, Electronics, Wear }

public enum RejectionReason { None, OutOfWarranty, MaintenanceOverdue, NoCoveredItem }

public record RepairItem(string Name, PartCategory Category, decimal Price);

public record WarrantyClaim(
    DateOnly DeliveryDate,
    DateOnly FailureDate,
    int Mileage,
    bool IsMaintenanceUpToDate,
    IReadOnlyList<RepairItem> Items);

public record WarrantyResult(
    bool IsApproved,
    RejectionReason Reason,
    decimal CoveredAmount,
    decimal CustomerShare);