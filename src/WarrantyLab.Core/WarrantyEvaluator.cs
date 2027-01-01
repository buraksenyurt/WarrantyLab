namespace WarrantyLab.Core;

public class WarrantyEvaluator
{
    private const int WarrantyYears = 2;
    private const int MaxMileage = 60_000;
    private const int FullCoverageMileage = 40_000;
    private const decimal CustomerShareRate = 0.20m;
    private const decimal MaxCustomerShare = 5_000m;

    public WarrantyResult Evaluate(WarrantyClaim claim)
    {
        if (claim.Mileage < 0)
            throw new ArgumentException("Kilometre negatif olamaz.");

        if (claim.FailureDate < claim.DeliveryDate)
            throw new ArgumentException("Arıza tarihi teslim tarihinden önce olamaz.");

        var warrantyEnd = claim.DeliveryDate.AddYears(WarrantyYears);
        if (claim.FailureDate > warrantyEnd || claim.Mileage > MaxMileage)
            return Reject(RejectionReason.OutOfWarranty);

        if (!claim.IsMaintenanceUpToDate)
            return Reject(RejectionReason.MaintenanceOverdue);

        var coveredItems = claim.Items
            .Where(item => item.Category != PartCategory.Wear)
            .ToList();

        if (coveredItems.Count == 0)
            return Reject(RejectionReason.NoCoveredItem);

        var total = coveredItems.Sum(item => item.Price);
        var customerShare = CalculateCustomerShare(claim.Mileage, total);

        return new WarrantyResult(true, RejectionReason.None, total - customerShare, customerShare);
    }

    private static decimal CalculateCustomerShare(int mileage, decimal total)
    {
        if (mileage <= FullCoverageMileage)
            return 0m;

        var share = total * CustomerShareRate;
        if (share > MaxCustomerShare)
            share = MaxCustomerShare;

        return share;
    }

    private static WarrantyResult Reject(RejectionReason reason)
        => new(false, reason, 0m, 0m);
}