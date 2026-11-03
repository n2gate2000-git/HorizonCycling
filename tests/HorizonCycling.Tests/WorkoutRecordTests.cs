using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using HorizonCyclingBridge.Telemetry;
using HorizonCyclingBridge.Workout;
using Xunit;

namespace HorizonCycling.Tests
{
    public class WorkoutRecordTests
    {
        private static WorkoutDefinition MakeDef()
        {
            return new WorkoutDefinition
            {
                Title = "Test Workout",
                TotalDurationSec = 40,
                Segments = new List<WorkoutSegment>
                {
                    new WorkoutSegment { SegmentIndex = 0, SegmentType = "Warmup", StartSec = 0, DurationSec = 20, TargetPowerLowPct = 0.5, TargetPowerHighPct = 0.5 },
                    new WorkoutSegment { SegmentIndex = 1, SegmentType = "Steady", StartSec = 20, DurationSec = 20, TargetPowerLowPct = 1.0, TargetPowerHighPct = 1.0 },
                    new WorkoutSegment { SegmentIndex = 2, SegmentType = "Cooldown", StartSec = 40, DurationSec = 20, TargetPowerLowPct = 0.4, TargetPowerHighPct = 0.4 }
                }
            };
        }

        private static TrackPoint Pt(int sec, double power, double? target, int? seg)
        {
            return new TrackPoint
            {
                Timestamp = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(sec),
                Power = power,
                WorkoutTargetPower = target,
                WorkoutSegmentIndex = seg
            };
        }

        [Fact]
        public void BuildWorkoutRecord_ShouldAggregateSegmentsAndCompliance()
        {
            var points = new List<TrackPoint>
            {
                Pt(0, 100, 100, 0),   // in target
                Pt(1, 104, 100, 0),   // +4% in target
                Pt(2, 106, 100, 0),   // +6% out
                Pt(3, 200, 200, 1),   // in
                Pt(4, 180, 200, 1),   // -10% out
                Pt(5, 150, null, null) // outside workout
            };
            var rec = SessionManager.BuildWorkoutRecord(MakeDef(), 200, true, points);

            Assert.NotNull(rec);
            Assert.Equal("Test Workout", rec!.Title);
            Assert.True(rec.Completed);
            Assert.Equal(4, rec.ActualDurationSec);
            Assert.Equal(60.0, rec.ComplianceTimeInTargetPct); // 3 / 5
            Assert.Equal(2, rec.Segments.Count); // 譛ｪ螳滓命繝悶Ο繝・け縺ｯ蜃ｺ蜉帙＠縺ｪ縺・            Assert.Equal(103, rec.Segments[0].AvgWatts);
            Assert.Equal(100, rec.Segments[0].TargetWatts);
            Assert.Equal(190, rec.Segments[1].AvgWatts);
        }

        [Fact]
        public void BuildWorkoutRecord_NoWorkoutPoints_ShouldReturnNull()
        {
            var points = new List<TrackPoint> { Pt(0, 100, null, null), Pt(1, 100, null, null) };
            Assert.Null(SessionManager.BuildWorkoutRecord(MakeDef(), 200, false, points));
            Assert.Null(SessionManager.BuildWorkoutRecord(null, 200, false, new List<TrackPoint> { Pt(0, 100, 100, 0) }));
        }

        [Fact]
        public void StopAndExport_WithWorkoutContext_ShouldWriteWorkoutAndPointFields()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "HC_WorkoutRec_" + Guid.NewGuid().ToString("N"));
            try
            {
                var session = new SessionManager();
                session.Start();
                session.BeginWorkoutRecord(MakeDef(), 200);
                session.SetWorkoutPointContext(150, 1);
                session.AddTrackPoint(35.0, 138.0, 0, 0, 100, 20, 0, 150, 80, 0, 0, 0);
                session.MarkWorkoutCompleted();

                var summary = session.StopAndExport(tempDir, 0.1, 0.0);

                Assert.NotNull(summary.Workout);
                using var doc = JsonDocument.Parse(File.ReadAllText(summary.SavedJsonPath));
                var root = doc.RootElement;
                Assert.Equal("Test Workout", root.GetProperty("workout").GetProperty("title").GetString());
                Assert.True(root.GetProperty("workout").GetProperty("completed").GetBoolean());
                var p0 = root.GetProperty("points")[0];
                Assert.Equal(150, p0.GetProperty("WorkoutTargetPower").GetDouble());
                Assert.Equal(1, p0.GetProperty("WorkoutSegmentIndex").GetInt32());

                var list = SessionHistoryManager.GetHistoryList(tempDir);
                Assert.Single(list);
                Assert.Equal("Test Workout", list[0].WorkoutTitle);
                Assert.True(list[0].WorkoutCompleted);
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        [Fact]
        public void StopAndExport_WithoutWorkout_ShouldNotWriteWorkoutFields()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "HC_NoWorkoutRec_" + Guid.NewGuid().ToString("N"));
            try
            {
                var session = new SessionManager();
                session.Start();
                session.AddTrackPoint(35.0, 138.0, 0, 0, 100, 20, 0, 150, 80, 0, 0, 0);

                var summary = session.StopAndExport(tempDir, 0.1, 0.0);

                Assert.Null(summary.Workout);
                string json = File.ReadAllText(summary.SavedJsonPath);
                Assert.DoesNotContain("\"workout\"", json);
                Assert.DoesNotContain("WorkoutTargetPower", json);

                var list = SessionHistoryManager.GetHistoryList(tempDir);
                Assert.Single(list);
                Assert.Equal("", list[0].WorkoutTitle);
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }
    }
}
