using Atlas14.Classes;
using Xunit;

namespace Atlas14.Tests;

public class RefreshTimerTests {
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(123_456_789)]
    public void TheFirstCheckIsAlwaysDue(long now) => Assert.True(new RefreshTimer(1000).Due(now));

    [Fact]
    public void ThenOnlyAfterTheInterval() {
        var timer = new RefreshTimer(1000);
        timer.Due(5000);
        Assert.False(timer.Due(5000));
        Assert.False(timer.Due(6000));
        Assert.True(timer.Due(6001));
        Assert.False(timer.Due(6002));
    }
}

public class RetryBackoffTests {
    [Fact]
    public void WaitsLongerAfterEachFailureUpToTheLimit() {
        var retry = new RetryBackoff(2000, 7000);
        Assert.True(retry.Due(0));
        long now = 100;
        foreach (var wait in new[] { 2000, 4000, 7000, 7000 }) {
            retry.Fail(now);
            Assert.True(retry.Failing);
            Assert.False(retry.Due(now + wait - 1));
            Assert.True(retry.Due(now + wait));
            now += wait;
        }
        retry.Succeed();
        Assert.False(retry.Failing);
        Assert.True(retry.Due(now));
        retry.Fail(now);
        Assert.True(retry.Due(now + 2000));
    }
}
