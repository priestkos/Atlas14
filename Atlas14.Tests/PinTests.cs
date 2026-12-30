using System.Numerics;
using Atlas14.Pins;
using Xunit;

namespace Atlas14.Tests;

public class CharacterHashTests {
    // Expected values computed outside .NET: Python hashlib.sha256(("Atlas14:" + str(id)).encode()).hexdigest()[:16].upper()
    [Theory]
    [InlineData(1UL, "BDD79BDC8F479CE6")]
    [InlineData(18014398509481984UL, "2F2BBE76622F8230")]
    public void AtlasOwnFormula(ulong contentId, string expected) => Assert.Equal(expected, CharacterHash.Of(contentId));
    [Fact] public void ZeroIsNotLoggedIn() => Assert.Null(CharacterHash.Of(0));
}
