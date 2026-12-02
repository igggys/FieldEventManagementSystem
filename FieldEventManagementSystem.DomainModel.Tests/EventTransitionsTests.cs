using FieldEventManagementSystem.DomainModel;
using FieldEventManagementSystem.DomainModel.Implementation;

namespace FieldEventManagementSystem.DomainModel.Tests
{
    public class EventTransitionsTests
    {
        private static readonly EventStatus[] All =
            Enum.GetValues<EventStatus>();

        private static readonly HashSet<(EventStatus From, EventStatus To)> Allowed =
        [
            (EventStatus.Received, EventStatus.Assigned),
            (EventStatus.Received, EventStatus.Closed),
            (EventStatus.Received, EventStatus.Cancelled),
            (EventStatus.Assigned, EventStatus.InProgress),
            (EventStatus.Assigned, EventStatus.Closed),
            (EventStatus.Assigned, EventStatus.Cancelled),
            (EventStatus.InProgress, EventStatus.AwaitingInfo),
            (EventStatus.InProgress, EventStatus.Closed),
            (EventStatus.InProgress, EventStatus.Cancelled),
            (EventStatus.AwaitingInfo, EventStatus.InProgress),
            (EventStatus.AwaitingInfo, EventStatus.Closed),
            (EventStatus.AwaitingInfo, EventStatus.Cancelled)
        ];

        private static readonly HashSet<(EventStatus From, EventStatus To)> OperatorAllowed =
        [
            (EventStatus.Assigned, EventStatus.InProgress),
            (EventStatus.InProgress, EventStatus.AwaitingInfo),
            (EventStatus.AwaitingInfo, EventStatus.InProgress)
        ];

        public static IEnumerable<object[]> AllPairs()
        {
            foreach (var from in All)
            {
                foreach (var to in All)
                    yield return [from, to];
            }
        }

        [Fact]
        public void Required_states_exist()
        {
            Assert.Equal(EventStatus.Received, (EventStatus)1);
            Assert.Equal(EventStatus.Assigned, (EventStatus)2);
            Assert.Equal(EventStatus.InProgress, (EventStatus)3);
            Assert.Equal(EventStatus.AwaitingInfo, (EventStatus)4);
            Assert.Equal(EventStatus.Closed, (EventStatus)5);
            Assert.Equal(EventStatus.Cancelled, (EventStatus)6);
        }

        [Theory]
        [MemberData(nameof(AllPairs))]
        public void CanMove_allows_only_defined_edges(EventStatus from, EventStatus to)
        {
            Assert.Equal(Allowed.Contains((from, to)), EventTransitions.CanMove(from, to));
        }

        [Theory]
        [MemberData(nameof(AllPairs))]
        public void OperatorCanMove_is_the_field_subset(EventStatus from, EventStatus to)
        {
            Assert.Equal(OperatorAllowed.Contains((from, to)), EventTransitions.OperatorCanMove(from, to));
        }

        [Theory]
        [InlineData(EventStatus.Closed)]
        [InlineData(EventStatus.Cancelled)]
        public void Terminal_states_have_no_exit(EventStatus status)
        {
            Assert.True(EventTransitions.IsTerminal(status));
            Assert.Empty(EventTransitions.Next(status));
            foreach (var to in All)
                Assert.False(EventTransitions.CanMove(status, to));
        }

        [Theory]
        [InlineData(EventStatus.Received)]
        [InlineData(EventStatus.Assigned)]
        [InlineData(EventStatus.InProgress)]
        [InlineData(EventStatus.AwaitingInfo)]
        public void Active_states_are_not_terminal(EventStatus status)
        {
            Assert.False(EventTransitions.IsTerminal(status));
            Assert.NotEmpty(EventTransitions.Next(status));
        }

        [Fact]
        public void Cannot_skip_from_received_to_in_progress()
        {
            Assert.False(EventTransitions.CanMove(EventStatus.Received, EventStatus.InProgress));
            Assert.False(EventTransitions.CanMove(EventStatus.Received, EventStatus.AwaitingInfo));
            Assert.False(EventTransitions.OperatorCanMove(EventStatus.Received, EventStatus.Assigned));
        }

        [Fact]
        public void Cannot_go_backwards_to_received()
        {
            foreach (var from in All)
                Assert.False(EventTransitions.CanMove(from, EventStatus.Received));
        }

        [Fact]
        public void Operator_cannot_close_or_cancel()
        {
            foreach (var from in All)
            {
                Assert.False(EventTransitions.OperatorCanMove(from, EventStatus.Closed));
                Assert.False(EventTransitions.OperatorCanMove(from, EventStatus.Cancelled));
            }
        }

        [Fact]
        public void Next_matches_can_move()
        {
            foreach (var from in All)
            {
                var next = EventTransitions.Next(from);
                foreach (var to in All)
                    Assert.Equal(next.Contains(to), EventTransitions.CanMove(from, to));
            }
        }
    }
}
