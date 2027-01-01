using WarrantyLab.Core;

namespace WarrantyLab.Tests;

public class WarrantyEvaluatorTests
{
    private static readonly DateOnly Delivery = new(2025, 3, 15);
    private static readonly RepairItem Turbo = new("Turbo", PartCategory.Engine, 10_000m);
    private static readonly RepairItem BrakePad = new("Fren balatası", PartCategory.Wear, 3_000m);

    private readonly WarrantyEvaluator _sut = new();

    private static WarrantyClaim CreateClaim(
        DateOnly? failureDate = null,
        int mileage = 20_000,
        bool maintenance = true,
        params RepairItem[] items)
        => new(
            Delivery,
            failureDate ?? Delivery.AddYears(1),
            mileage,
            maintenance,
            items.Length == 0 ? [Turbo] : items);

    [Fact]
    public void Claim_Within_Warranty_Is_Approved()
    {
        var result = _sut.Evaluate(CreateClaim());

        Assert.True(result.IsApproved);
        Assert.Equal(10_000m, result.CoveredAmount);
    }

    [Fact]
    public void Old_And_High_Mileage_Vehicle_Is_Rejected()
    {
        var result = _sut.Evaluate(CreateClaim(Delivery.AddYears(3), 90_000));

        Assert.False(result.IsApproved);
    }

    [Fact]
    public void Overdue_Maintenance_Is_Rejected()
    {
        var result = _sut.Evaluate(CreateClaim(maintenance: false));

        Assert.False(result.IsApproved);
    }

    [Fact]
    public void Wear_Part_Is_Rejected()
    {
        var result = _sut.Evaluate(CreateClaim(items: BrakePad));

        Assert.False(result.IsApproved);
    }

    [Fact]
    public void High_Mileage_Claim_Has_Customer_Share()
    {
        var result = _sut.Evaluate(CreateClaim(mileage: 50_000));

        Assert.True(result.CustomerShare > 0);
    }

    [Fact]
    public void Expensive_Repair_Is_Approved()
    {
        var gearbox = new RepairItem("Şanzıman", PartCategory.Engine, 100_000m);

        var result = _sut.Evaluate(CreateClaim(mileage: 50_000, items: gearbox));

        Assert.True(result.IsApproved);
    }

    [Fact]
    public void Negative_Mileage_Throws()
        => Assert.Throws<ArgumentException>(() => _sut.Evaluate(CreateClaim(mileage: -1)));

    [Fact]
    public void Failure_Before_Delivery_Throws()
        => Assert.Throws<ArgumentException>(
            () => _sut.Evaluate(CreateClaim(Delivery.AddDays(-1))));
}