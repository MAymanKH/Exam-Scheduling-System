namespace ExamSchedulingSystem.Scheduling.Services
{
    /// <summary>
    /// Which saved schedule is on screen. The Timetable page sets it when it shows a schedule in its grid,
    /// and the chart and the Conflicts page read it, so all three always show the same ScheduleID.
    /// null means no schedule has been shown yet (readers then fall back to the latest saved one).
    /// </summary>
    public static class ScheduleContext
    {
        private static int _currentScheduleId;   // 0 = none (identity values start at 1)

        public static int? CurrentScheduleId
        {
            get
            {
                int id = Volatile.Read(ref _currentScheduleId);
                return id == 0 ? null : id;
            }
            set => Volatile.Write(ref _currentScheduleId, value ?? 0);
        }
    }
}
