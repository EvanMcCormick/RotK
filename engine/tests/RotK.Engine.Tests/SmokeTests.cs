using Xunit;

namespace RotK.Engine.Tests
{
    public class SmokeTests
    {
        [Fact]
        public void EngineAssemblyIsReferenced() => Assert.Equal("RotK.Engine", typeof(RotK.Engine.EngineInfo).Assembly.GetName().Name);
    }
}
