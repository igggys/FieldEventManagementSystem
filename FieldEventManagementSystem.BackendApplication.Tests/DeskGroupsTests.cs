using FieldEventManagementSystem.BackendApplication.ApplicationModel;

namespace FieldEventManagementSystem.BackendApplication.Tests
{
    public class DeskGroupsTests
    {
        [Fact]
        public void Staff_goes_to_managers_only()
        {
            Assert.Equal([DeskGroups.Managers], DeskGroups.Resolve(null));
        }

        [Fact]
        public void Free_event_goes_to_managers_and_operators()
        {
            Assert.Equal(
                [DeskGroups.Managers, DeskGroups.Operators],
                DeskGroups.Resolve(DeskNotify.Free));
        }

        [Fact]
        public void Assigned_event_goes_to_managers_and_the_technician()
        {
            var technician = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
            Assert.Equal(
                [DeskGroups.Managers, DeskGroups.Employee(technician)],
                DeskGroups.Resolve(DeskNotify.Technician(technician)));
        }

        [Fact]
        public void Transfer_includes_previous_technician()
        {
            var next = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
            var previous = Guid.Parse("11111111-2222-3333-4444-555555555555");
            Assert.Equal(
                [DeskGroups.Managers, DeskGroups.Employee(next), DeskGroups.Employee(previous)],
                DeskGroups.Resolve(DeskNotify.Technician(next, previous)));
        }

        [Fact]
        public void Assign_uses_operator_group_instead_of_duplicating_the_assignee()
        {
            var technician = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
            Assert.Equal(
                [DeskGroups.Managers, DeskGroups.Operators],
                DeskGroups.Resolve(DeskNotify.FreeAndTechnician(technician)));
        }
    }
}
