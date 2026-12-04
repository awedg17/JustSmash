using System;
using System.Threading.Tasks;

namespace JustSmash
{
    internal enum CalendarRunState { Idle, Running, Stopping, Stopped, AwaitingDecision, SaveFailed, Completed }

    // One slot-bound day at a time. Only Tick on the host thread may publish a new date.
    internal sealed class CareerTimeAdvance
    {
        internal CalendarRunState State { get; private set; }
        internal string JobId { get; private set; }
        internal string SlotId { get; private set; }
        internal int Revision { get; private set; }
        internal int CommittedDay { get; private set; }
        internal int Target { get; private set; }
        internal string PendingAction { get; private set; }
        internal Exception LastError { get; private set; }
        internal bool Busy => State == CalendarRunState.Running || State == CalendarRunState.Stopping;
        internal bool HasTarget(Career c) => c != null && c.v2Id == SlotId && c.revision == Revision && Target > c.day;
#if UNITY_EDITOR
        // Test seam at the physical save boundary. Never delays a production build.
        internal static Action<int> BeforeCommit = null;
#endif
        sealed class Day
        {
            internal Career candidate;
            internal Exception error;
            internal volatile string phase = "Prepare";
        }
        Day transaction;
        Task step;
        Action<Career> write;
        double nextTick;
        internal string DayPhaseCursor => transaction?.phase ?? "Idle";

        internal void Start(Career current, int target, double now)
        {
            if (Busy || State == CalendarRunState.SaveFailed || step != null) throw new InvalidOperationException("Selesaikan simulasi aktif.");
            if (current?.v2Id == null || target <= current.day || current.PendingMatchId != null || !string.IsNullOrEmpty(current.pendingDeadlineId))
                throw new InvalidOperationException("Selesaikan agenda saat ini.");
            write = CareerStore.CaptureDayWriter(current.v2Id);
            JobId = Guid.NewGuid().ToString("N"); SlotId = current.v2Id; Revision = current.revision;
            CommittedDay = current.day; Target = target; PendingAction = null; LastError = null;
            transaction = null; nextTick = now + .25; State = CalendarRunState.Running;
        }
        internal void RequestStop()
        {
            if (State == CalendarRunState.Running) State = step == null ? CalendarRunState.Stopped : CalendarRunState.Stopping;
        }
        internal void Retry(Career current, double now)
        {
            if (State != CalendarRunState.SaveFailed || !HasTarget(current)) return;
            LastError = null; nextTick = now; State = CalendarRunState.Running;
        }
        internal void Tick(Career current, double now, Action<Career> publish)
        {
            if (step != null)
            {
                if (!step.IsCompleted) return;
                // The task stores its failure along with the exact candidate (including its draw and RNG).
                step.GetAwaiter().GetResult(); step = null;
                if (current == null || current.v2Id != SlotId || current.revision != Revision) { transaction = null; State = CalendarRunState.Stopped; return; }
                if (transaction.error != null) { LastError = transaction.error; State = CalendarRunState.SaveFailed; return; }
                var saved = transaction.candidate; transaction = null;
                CommittedDay = saved.day; Revision = saved.revision;
                PendingAction = !string.IsNullOrEmpty(saved.pendingDeadlineId) ? saved.pendingDeadlineId : saved.PendingMatchId;
                publish(saved);
                State = PendingAction != null ? CalendarRunState.AwaitingDecision : State == CalendarRunState.Stopping ? CalendarRunState.Stopped :
                    saved.day >= Target ? CalendarRunState.Completed : CalendarRunState.Running;
                nextTick = now + .25; return;
            }
            if (State != CalendarRunState.Running || now < nextTick) return;
            if (!HasTarget(current)) { State = CalendarRunState.Stopped; return; }
            Day day = transaction ??= new Day(); string id = SlotId; var commit = write;
#if UNITY_EDITOR
            var hook = BeforeCommit;
#endif
            step = Task.Run(() =>
            {
                try
                {
                    day.error = null;
                    day.candidate ??= CareerStore.NextDayCandidate(id, current);
                    day.phase = "Commit";
#if UNITY_EDITOR
                    hook?.Invoke(day.candidate.day);
#endif
                    commit(day.candidate); day.phase = "Committed";
                }
                catch (Exception e) { day.error = e; day.phase = "Failed"; }
            });
        }
    }
}
