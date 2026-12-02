using FieldEventManagementSystem.BackendApplication.ApplicationModel;
using FieldEventManagementSystem.BackendApplication.ServiceModel;
using FieldEventManagementSystem.DomainModel;
using NSubstitute;

namespace FieldEventManagementSystem.BackendApplication.Tests
{
    public class EmployeesServiceTests
    {
        [Fact]
        public async Task Create_stores_field_operator()
        {
            using var harness = new BackendHarness();
            harness.AddManager();
            var service = harness.EmployeesService();

            var created = await service.CreateAsync(new CreateEmployeeRequest
            {
                Name = "New operator",
                Email = "new.operator@field.test",
                PhoneNumber = "+10000000009",
                EmployeeType = EmployeeType.FieldOperator,
                Password = "pass"
            }, CancellationToken.None);

            Assert.Equal("new.operator@field.test", created.Email);
            Assert.Equal(EmployeeType.FieldOperator, created.EmployeeType);
            Assert.True(created.IsActive);
            await harness.Desk.Received().PublishAsync("staff", null);
        }

        [Fact]
        public async Task Create_rejects_duplicate_email()
        {
            using var harness = new BackendHarness();
            harness.AddOperator("taken@field.test");
            var service = harness.EmployeesService();

            var error = await Assert.ThrowsAsync<DeskException>(() => service.CreateAsync(new CreateEmployeeRequest
            {
                Name = "Duplicate",
                Email = "taken@field.test",
                PhoneNumber = "+1",
                EmployeeType = EmployeeType.FieldOperator,
                Password = "pass"
            }, CancellationToken.None));

            Assert.Equal(409, error.StatusCode);
        }

        [Fact]
        public async Task Update_rejects_deactivating_last_manager()
        {
            using var harness = new BackendHarness();
            var manager = harness.AddManager();
            var service = harness.EmployeesService();

            var error = await Assert.ThrowsAsync<DeskException>(() => service.UpdateAsync(manager.Id, new UpdateEmployeeRequest
            {
                Name = manager.Name,
                Email = manager.Email,
                PhoneNumber = manager.PhoneNumber,
                EmployeeType = EmployeeType.Manager,
                IsActive = false
            }, CancellationToken.None));

            Assert.Equal(409, error.StatusCode);
        }

        [Fact]
        public async Task Update_syncs_groups_when_role_changes()
        {
            using var harness = new BackendHarness();
            harness.AddManager();
            var employee = harness.AddOperator();
            var service = harness.EmployeesService();

            await service.UpdateAsync(employee.Id, new UpdateEmployeeRequest
            {
                Name = employee.Name,
                Email = employee.Email,
                PhoneNumber = employee.PhoneNumber,
                EmployeeType = EmployeeType.Manager,
                IsActive = true
            }, CancellationToken.None);

            await harness.Membership.Received(1).SyncAsync(
                employee.Id,
                EmployeeType.FieldOperator,
                EmployeeType.Manager,
                true);
        }

        [Fact]
        public async Task Update_syncs_groups_when_deactivated()
        {
            using var harness = new BackendHarness();
            harness.AddManager();
            var employee = harness.AddOperator();
            var service = harness.EmployeesService();

            await service.UpdateAsync(employee.Id, new UpdateEmployeeRequest
            {
                Name = employee.Name,
                Email = employee.Email,
                PhoneNumber = employee.PhoneNumber,
                EmployeeType = EmployeeType.FieldOperator,
                IsActive = false
            }, CancellationToken.None);

            await harness.Membership.Received(1).SyncAsync(
                employee.Id,
                EmployeeType.FieldOperator,
                EmployeeType.FieldOperator,
                false);
        }
    }
}
