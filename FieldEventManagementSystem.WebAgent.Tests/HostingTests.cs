using FieldEventManagementSystem.Options;

namespace FieldEventManagementSystem.WebAgent.Tests
{
    public class HostingTests
    {
        [Theory]
        [InlineData("Test")]
        [InlineData("test")]
        [InlineData("TEST")]
        public void Create_accepts_test_mode(string mode)
        {
            var hosting = Hosting.Create(mode);

            Assert.True(hosting.IsTest);
            Assert.False(hosting.IsProduction);
        }

        [Theory]
        [InlineData("Production")]
        [InlineData("production")]
        public void Create_accepts_production_mode(string mode)
        {
            var hosting = Hosting.Create(mode);

            Assert.True(hosting.IsProduction);
            Assert.False(hosting.IsTest);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public void Create_requires_mode(string? mode)
        {
            var exception = Assert.Throws<InvalidOperationException>(() => Hosting.Create(mode));
            Assert.Contains("Hosting:Mode is not configured", exception.Message);
        }

        [Fact]
        public void Create_rejects_unknown_mode()
        {
            var exception = Assert.Throws<InvalidOperationException>(() => Hosting.Create("Staging"));
            Assert.Contains("must be 'Test' or 'Production'", exception.Message);
        }
    }
}
