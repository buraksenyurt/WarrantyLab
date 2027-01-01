using WarrantyLab.Core;

namespace WarrantyLab.Tests;

public class WarrantyEvaluatorTests
{
    private static readonly DateOnly Delivery = new(2025, 3, 15);
    private static readonly RepairItem Turbo = new("Turbo", PartCategory.Engine, 10_000m);
    // Yeni bir parça daha ekledik
    private static readonly RepairItem Sensor = new("Oksijen sensörü", PartCategory.Electronics, 4_000m);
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

    // 1. Sınır değerler: son gün ve son kilometre garantiye dahildir
    [Theory]
    [InlineData(0, 20_000, true)]
    [InlineData(1, 20_000, false)]
    [InlineData(-30, 60_000, true)]
    [InlineData(-30, 60_001, false)]
    public void Warranty_Limits_Are_Inclusive(int daysAfterEnd, int mileage, bool expected)
    {
        var failureDate = Delivery.AddYears(2).AddDays(daysAfterEnd);

        var result = _sut.Evaluate(CreateClaim(failureDate, mileage));

        Assert.Equal(expected, result.IsApproved);
    }

    // 2. Ret nedeni ve tutarlar da sözleşmenin parçasıdır
    [Fact]
    public void Rejection_Carries_Correct_Reason()
    {
        var expired = _sut.Evaluate(CreateClaim(Delivery.AddYears(3)));
        var overdue = _sut.Evaluate(CreateClaim(maintenance: false));
        var wearOnly = _sut.Evaluate(CreateClaim(items: BrakePad));

        Assert.Equal(new WarrantyResult(false, RejectionReason.OutOfWarranty, 0m, 0m), expired);
        Assert.Equal(new WarrantyResult(false, RejectionReason.MaintenanceOverdue, 0m, 0m), overdue);
        Assert.Equal(new WarrantyResult(false, RejectionReason.NoCoveredItem, 0m, 0m), wearOnly);
    }

    // 3. Birden fazla kalem: toplam alınmalı, aşınan parça hariç tutulmalı
    [Fact]
    public void Only_Covered_Items_Are_Summed()
    {
        var result = _sut.Evaluate(CreateClaim(items: [Turbo, Sensor, BrakePad]));

        Assert.Equal(14_000m, result.CoveredAmount);
        Assert.Equal(0m, result.CustomerShare);
    }

    // 4. Katkı payı: eşik, oran ve üst sınır kesin tutarla doğrulanır
    [Theory]
    [InlineData(40_000, 10_000, 0)]
    [InlineData(40_001, 10_000, 2_000)]
    [InlineData(50_000, 100_000, 5_000)]
    public void Customer_Share_Is_Calculated_Exactly(int mileage, int price, int expectedShare)
    {
        var item = new RepairItem("Şanzıman", PartCategory.Engine, price);

        var result = _sut.Evaluate(CreateClaim(mileage: mileage, items: item));

        Assert.Equal(expectedShare, result.CustomerShare);
        Assert.Equal(price - expectedShare, result.CoveredAmount);
    }

    // 5. Doğrulama kurallarının sınırları: 0 km ve teslim günü geçerlidir
    [Fact]
    public void Failure_On_Delivery_Day_With_Zero_Mileage_Is_Valid()
    {
        var result = _sut.Evaluate(CreateClaim(Delivery, mileage: 0));

        Assert.True(result.IsApproved);
    }

    // 6. Artık yıl: 29 Şubat'ta teslim edilen aracın garantisi 28 Şubat'ta biter
    [Theory]
    [InlineData(2026, 2, 28, true)]
    [InlineData(2026, 3, 1, false)]
    public void Leap_Day_Delivery_Warranty_Ends_On_February_28(int year, int month, int day, bool expected)
    {
        var claim = new WarrantyClaim(
            new DateOnly(2024, 2, 29), new DateOnly(year, month, day), 20_000, true, [Turbo]);

        var result = _sut.Evaluate(claim);

        Assert.Equal(expected, result.IsApproved);
    }
}