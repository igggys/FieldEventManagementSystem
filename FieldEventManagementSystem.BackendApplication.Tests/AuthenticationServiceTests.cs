using FieldEventManagementSystem.BackendApplication.ApplicationModel;
using FieldEventManagementSystem.BackendApplication.ServiceModel;

namespace FieldEventManagementSystem.BackendApplication.Tests
{
    public class AuthenticationServiceTests
    {
        [Fact]
        public async Task ChangePassword_accepts_current_secret()
        {
            using var harness = new BackendHarness();
            var employee = harness.AddOperator("op@field.test");
            var service = harness.AuthenticationService();

            await service.ChangePasswordAsync(employee.Id, new ChangeOwnPasswordRequest
            {
                CurrentPassword = "secret",
                NewPassword = "next-secret"
            }, CancellationToken.None);

            Assert.True(harness.Hasher.VerifyPassword(employee, "next-secret"));
        }

        [Fact]
        public async Task ChangePassword_rejects_wrong_current_secret()
        {
            using var harness = new BackendHarness();
            var employee = harness.AddOperator("op@field.test");
            var service = harness.AuthenticationService();

            var error = await Assert.ThrowsAsync<DeskException>(() => service.ChangePasswordAsync(employee.Id, new ChangeOwnPasswordRequest
            {
                CurrentPassword = "wrong",
                NewPassword = "next-secret"
            }, CancellationToken.None));

            Assert.Equal(400, error.StatusCode);
            Assert.True(harness.Hasher.VerifyPassword(employee, "secret"));
        }
    }
}
