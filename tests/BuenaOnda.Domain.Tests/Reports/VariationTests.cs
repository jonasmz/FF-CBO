using BuenaOnda.Domain.Reports;

namespace BuenaOnda.Domain.Tests.Reports;

public class VariationTests
{
    [Fact]
    public void Previous_zero_has_no_percent()
    {
        var variation = new Variation(50m, 0m);

        Assert.Equal(50m, variation.Delta);
        Assert.Null(variation.DeltaPercent);
        Assert.Null(new Variation(0m, 0m).DeltaPercent);
    }

    [Fact]
    public void Drop_is_negative_and_rounds_to_one_decimal()
    {
        Assert.Equal(-50m, new Variation(50m, 100m).DeltaPercent);
        Assert.Equal(33.3m, new Variation(4m, 3m).DeltaPercent);
        Assert.Equal(0.1m, new Variation(1000.5m, 1000m).DeltaPercent);
        Assert.Equal(-100m, new Variation(0m, 8m).DeltaPercent);
    }

    [Fact]
    public void Negative_previous_keeps_the_direction_of_the_change()
    {
        var variation = new Variation(-5m, -10m);

        Assert.Equal(5m, variation.Delta);
        Assert.Equal(50m, variation.DeltaPercent);
    }
}
