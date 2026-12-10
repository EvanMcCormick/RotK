using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace RotK.Engine.Tests
{
    public class RngTests
    {
        [Fact]
        public void SameSeedSameSequence()
        {
            var a = new Rng(42); var b = new Rng(42);
            Assert.Equal(Enumerable.Range(0, 100).Select(_ => a.NextUInt64()), Enumerable.Range(0, 100).Select(_ => b.NextUInt64()));
        }

        [Fact]
        public void DieIsAlways1To6AndHitsAllFaces()
        {
            var rng = new Rng(7);
            var rolls = Enumerable.Range(0, 6000).Select(_ => rng.RollDie()).ToList();
            Assert.All(rolls, r => Assert.InRange(r, 1, 6));
            Assert.Equal(6, rolls.Distinct().Count());
        }

        [Fact]
        public void ShuffleIsPermutation()
        {
            var list = Enumerable.Range(0, 50).ToList();
            new Rng(3).Shuffle(list);
            Assert.Equal(Enumerable.Range(0, 50), list.OrderBy(x => x));
            Assert.NotEqual(Enumerable.Range(0, 50), list);
        }
    }
}
