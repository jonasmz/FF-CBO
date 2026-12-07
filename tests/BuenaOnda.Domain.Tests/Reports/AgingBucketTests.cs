using BuenaOnda.Domain.Reports;

namespace BuenaOnda.Domain.Tests.Reports;

public class AgingBucketTests
{
    [Theory]
    [InlineData(-1, AgingBucket.Days0To7)]
    [InlineData(0, AgingBucket.Days0To7)]
    [InlineData(7, AgingBucket.Days0To7)]
    [InlineData(8, AgingBucket.Days8To30)]
    [InlineData(30, AgingBucket.Days8To30)]
    [InlineData(31, AgingBucket.Days31To60)]
    [InlineData(60, AgingBucket.Days31To60)]
    [InlineData(61, AgingBucket.Over60)]
    public void Days_fall_in_their_bucket(int days, AgingBucket expected) =>
        Assert.Equal(expected, AgingBuckets.For(days));
}
