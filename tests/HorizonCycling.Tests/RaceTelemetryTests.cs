using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using HorizonCyclingBridge.Core;
using HorizonCyclingBridge.Telemetry;
using Xunit;

namespace HorizonCycling.Tests
{
    public class RaceTelemetryTests
    {
        private static ForzaDataPacket CreateHorizonPacket(
            bool isRaceOn,
            float posX = 100f,
            float posY = 50f,
            float posZ = 200f,
            float speedMs = 10f,
            float distanceTraveled = 0f,
            float bestLap = 0f,
            float lastLap = 0f,
            float currentLap = 0f,
            float currentRaceTime = 0f,
            ushort lapNumber = 0,
            byte racePosition = 0,
            uint timestampMs = 1000)
        {
            byte[] bytes = new byte[324];
            BitConverter.GetBytes(isRaceOn ? 1 : 0).CopyTo(bytes, 0);
            BitConverter.GetBytes(timestampMs).CopyTo(bytes, 4);
            BitConverter.GetBytes(posX).CopyTo(bytes, 244);
            BitConverter.GetBytes(posY).CopyTo(bytes, 248);
            BitConverter.GetBytes(posZ).CopyTo(bytes, 252);
            BitConverter.GetBytes(speedMs).CopyTo(bytes, 256);
            BitConverter.GetBytes(distanceTraveled).CopyTo(bytes, 292);
            BitConverter.GetBytes(bestLap).CopyTo(bytes, 296);
            BitConverter.GetBytes(lastLap).CopyTo(bytes, 300);
            BitConverter.GetBytes(currentLap).CopyTo(bytes, 304);
            BitConverter.GetBytes(currentRaceTime).CopyTo(bytes, 308);
            BitConverter.GetBytes(lapNumber).CopyTo(bytes, 312);
            bytes[314] = racePosition;
            return ForzaDataPacket.Parse(bytes);
        }

        [Fact]
        public void ForzaDataPacket_Parse_Horizon324AndMotorsport311_ShouldExtractRaceAndLapFields()
        {
            // Horizon 324 bytes format
            var fhPacket = CreateHorizonPacket(
                isRaceOn: true,
                distanceTraveled: 1234.5f,
                bestLap: 62.5f,
                lastLap: 64.2f,
                currentLap: 18.7f,
                currentRaceTime: 145.4f,
                lapNumber: 2,
                racePosition: 3);

            Assert.Equal(62.5f, fhPacket.BestLap);
            Assert.Equal(64.2f, fhPacket.LastLap);
            Assert.Equal(18.7f, fhPacket.CurrentLap);
            Assert.Equal(145.4f, fhPacket.CurrentRaceTime);
            Assert.Equal((ushort)2, fhPacket.LapNumber);
            Assert.Equal((byte)3, fhPacket.RacePosition);
            Assert.True(fhPacket.HasRaceTelemetry);

            // Horizon freeroam (IsRaceOn = true, CurrentRaceTime/CurrentLap advance in FH6, but RacePosition = 0)
            var freeroamPacket = CreateHorizonPacket(
                isRaceOn: true,
                distanceTraveled: 0f,
                currentLap: 120.5f,
                currentRaceTime: 120.5f,
                racePosition: 0);
            Assert.False(freeroamPacket.HasRaceTelemetry);

            // Motorsport 311 bytes format
            byte[] fmBytes = new byte[311];
            BitConverter.GetBytes(1).CopyTo(fmBytes, 0);
            BitConverter.GetBytes(500f).CopyTo(fmBytes, 232);
            BitConverter.GetBytes(100f).CopyTo(fmBytes, 236);
            BitConverter.GetBytes(-300f).CopyTo(fmBytes, 240);
            BitConverter.GetBytes(20f).CopyTo(fmBytes, 244);
            BitConverter.GetBytes(2500.0f).CopyTo(fmBytes, 280);
            BitConverter.GetBytes(55.1f).CopyTo(fmBytes, 284);
            BitConverter.GetBytes(56.3f).CopyTo(fmBytes, 288);
            BitConverter.GetBytes(12.4f).CopyTo(fmBytes, 292);
            BitConverter.GetBytes(123.8f).CopyTo(fmBytes, 296);
            BitConverter.GetBytes((ushort)1).CopyTo(fmBytes, 300);
            fmBytes[302] = 5;

            var fmPacket = ForzaDataPacket.Parse(fmBytes);
            Assert.Equal(55.1f, fmPacket.BestLap);
            Assert.Equal(56.3f, fmPacket.LastLap);
            Assert.Equal(12.4f, fmPacket.CurrentLap);
            Assert.Equal(123.8f, fmPacket.CurrentRaceTime);
            Assert.Equal((ushort)1, fmPacket.LapNumber);
            Assert.Equal((byte)5, fmPacket.RacePosition);
            Assert.True(fmPacket.HasRaceTelemetry);
        }

        [Fact]
        public void BridgeService_RaceDetection_ShouldTrackFreeroamPauseAndMultipleRaces()
        {
            using var bridge = new BridgeService(new AppConfig());
            var t0 = new DateTime(2026, 12, 27, 3, 0, 0, DateTimeKind.Utc);

            // 1. Freeroam (in FH6, CurrentRaceTime advances even during freeroam, RacePosition stays 0)
            var freeroam1 = CreateHorizonPacket(isRaceOn: true, currentLap: 29.8f, currentRaceTime: 29.8f, racePosition: 0);
            bridge.HandlePacketReceived(freeroam1);
            var snap = bridge.GetCurrentSnapshot();
            Assert.False(snap.IsInRace);
            Assert.Equal(0, snap.RaceSegmentIndex);

            var freeroam2 = CreateHorizonPacket(isRaceOn: true, currentLap: 75.0f, currentRaceTime: 75.0f, racePosition: 0);
            bridge.UpdateRaceStateForPacket(freeroam2, true, t0.AddSeconds(0.5));
            snap = bridge.GetCurrentSnapshot();
            Assert.False(snap.IsInRace);
            Assert.Equal(0, snap.RaceSegmentIndex);

            // 2. Race #1 start
            var race1Start = CreateHorizonPacket(isRaceOn: true, distanceTraveled: 100f, currentLap: 5.0f, currentRaceTime: 5.0f, lapNumber: 0, racePosition: 6);
            bridge.UpdateRaceStateForPacket(race1Start, true, t0.AddSeconds(1));
            snap = bridge.GetCurrentSnapshot();
            Assert.True(snap.IsInRace);
            Assert.Equal(1, snap.RaceSegmentIndex);
            Assert.Equal(6, snap.RacePosition);
            Assert.Equal(5.0, snap.CurrentRaceTimeSec);

            // 3. Pause/Menu during Race #1 (isPositionValid=false) preserves race segment #1
            var pausePkt = CreateHorizonPacket(isRaceOn: false, posX: 0f, posY: 0f, posZ: 0f);
            bridge.UpdateRaceStateForPacket(pausePkt, false, t0.AddSeconds(2));

            // 4. Resume Race #1 -> still segment #1, time advanced
            var race1Resume = CreateHorizonPacket(isRaceOn: true, distanceTraveled: 600f, currentLap: 32.0f, currentRaceTime: 32.0f, lapNumber: 1, racePosition: 2);
            bridge.UpdateRaceStateForPacket(race1Resume, true, t0.AddSeconds(3));
            snap = bridge.GetCurrentSnapshot();
            Assert.True(snap.IsInRace);
            Assert.Equal(1, snap.RaceSegmentIndex);
            Assert.Equal(2, snap.RacePosition);
            Assert.Equal(1, snap.LapNumber);

            // 5. Return to Freeroam (RacePosition=0 even with non-zero CurrentRaceTime) -> Race #1 ends
            var freeroamReturn = CreateHorizonPacket(isRaceOn: true, currentLap: 10.0f, currentRaceTime: 10.0f, racePosition: 0);
            bridge.UpdateRaceStateForPacket(freeroamReturn, true, t0.AddSeconds(4));
            snap = bridge.GetCurrentSnapshot();
            Assert.False(snap.IsInRace);
            Assert.Equal(0, snap.RaceSegmentIndex);

            // 6. Race #2 start
            var race2 = CreateHorizonPacket(isRaceOn: true, distanceTraveled: 50f, currentLap: 20.0f, currentRaceTime: 20.0f, lapNumber: 0, racePosition: 4);
            bridge.UpdateRaceStateForPacket(race2, true, t0.AddSeconds(5));
            snap = bridge.GetCurrentSnapshot();
            Assert.True(snap.IsInRace);
            Assert.Equal(2, snap.RaceSegmentIndex);

            // 7. Immediate restart (CurrentRaceTime drops from >15s to <3s) -> Race #3
            var race3Restart = CreateHorizonPacket(isRaceOn: true, distanceTraveled: 10f, currentLap: 1.2f, currentRaceTime: 1.2f, lapNumber: 0, racePosition: 8);
            bridge.UpdateRaceStateForPacket(race3Restart, true, t0.AddSeconds(6));
            snap = bridge.GetCurrentSnapshot();
            Assert.True(snap.IsInRace);
            Assert.Equal(3, snap.RaceSegmentIndex);
            Assert.Equal(8, snap.RacePosition);
        }

        [Fact]
        public void BridgeService_RaceDetection_FreeroamWithAdvancingRaceTime_ShouldNotBeInRace()
        {
            using var bridge = new BridgeService(new AppConfig());
            var t0 = new DateTime(2026, 12, 27, 4, 0, 0, DateTimeKind.Utc);

            // Initialize telemetry active + valid position using a freeroam packet
            var freeroam0 = CreateHorizonPacket(isRaceOn: true, currentRaceTime: 10.0f, currentLap: 10.0f, racePosition: 0);
            bridge.HandlePacketReceived(freeroam0);
            Assert.False(bridge.GetCurrentSnapshot().IsInRace);

            // Repeatedly advance CurrentRaceTime / CurrentLap while RacePosition stays 0 (normal FH6 freeroam)
            for (int i = 1; i <= 10; i++)
            {
                var freeroam = CreateHorizonPacket(
                    isRaceOn: true,
                    distanceTraveled: i * 100.0f,
                    currentRaceTime: 10.0f + i * 5.0f,
                    currentLap: 10.0f + i * 5.0f,
                    racePosition: 0);
                bridge.UpdateRaceStateForPacket(freeroam, true, t0.AddSeconds(i));
                var snap = bridge.GetCurrentSnapshot();
                Assert.False(snap.IsInRace);
                Assert.Equal(0, snap.RaceSegmentIndex);
            }
        }

        [Fact]
        public void SessionManager_StopAndExport_WithRacePoints_ShouldWriteRacesAndHistorySummary()
        {
            // 1. Direct aggregation verification across 2 race segments
            var baseTime = new DateTime(2026, 12, 27, 5, 0, 0, DateTimeKind.Utc);
            var pts = new List<TrackPoint>
            {
                new TrackPoint { Timestamp = baseTime.AddSeconds(0), DistanceKm = 0.0, Elevation = 100, SpeedKmh = 30, Power = 150 },
                new TrackPoint { Timestamp = baseTime.AddSeconds(10), DistanceKm = 0.2, Elevation = 100, SpeedKmh = 40, Power = 250, HeartRate = 150, IsInRace = true, RaceIndex = 2, RacePosition = 5, LapNumber = 0, RaceTimeSec = 1.0 },
                new TrackPoint { Timestamp = baseTime.AddSeconds(40), DistanceKm = 0.9, Elevation = 112, SpeedKmh = 50, Power = 310, HeartRate = 160, IsInRace = true, RaceIndex = 2, RacePosition = 2, LapNumber = 1, RaceTimeSec = 31.0 },
                new TrackPoint { Timestamp = baseTime.AddSeconds(50), DistanceKm = 1.1, Elevation = 110, SpeedKmh = 25, Power = 120 },
                new TrackPoint { Timestamp = baseTime.AddSeconds(60), DistanceKm = 1.5, Elevation = 120, SpeedKmh = 45, Power = 280, HeartRate = 155, IsInRace = true, RaceIndex = 5, RacePosition = 1, LapNumber = 0, RaceTimeSec = 10.0, IsTeleport = true }
            };

            var built = SessionManager.BuildRaceRecords(pts);
            Assert.NotNull(built);
            Assert.Equal(2, built!.Count);
            Assert.Equal(1, built[0].Index);
            Assert.Equal(1, pts[1].RaceIndex);
            Assert.Equal(1, pts[2].RaceIndex);
            Assert.Equal(10.0, built[0].StartElapsedSec);
            Assert.Equal(40.0, built[0].EndElapsedSec);
            Assert.Equal(30.0, built[0].DurationSec);
            Assert.Equal(0.7, built[0].DistanceKm);
            Assert.Equal(12.0, built[0].ElevationGainM);
            Assert.Equal(45.0, built[0].AvgSpeedKmh);
            Assert.Equal(50.0, built[0].MaxSpeedKmh);
            Assert.Equal(280.0, built[0].AvgPowerWatts);
            Assert.Equal(310.0, built[0].MaxPowerWatts);
            Assert.Equal(155.0, built[0].AvgHeartRate);
            Assert.Equal(2, built[0].BestPosition);
            Assert.Equal(2, built[0].FinishPosition);
            Assert.Equal(1, built[0].MaxLapNumber);
            Assert.Equal(31.0, built[0].MaxRaceTimeSec);

            Assert.Equal(2, built[1].Index);
            Assert.Equal(2, pts[4].RaceIndex);
            Assert.Equal(10.0, built[1].DurationSec); // single point falls back to MaxRaceTimeSec
            Assert.Equal(1, built[1].BestPosition);
            Assert.Equal(1, built[1].FinishPosition);

            // 2. StopAndExport JSON + SessionHistoryManager round-trip
            string tempDir = Path.Combine(Path.GetTempPath(), "HC_RaceRec_" + Guid.NewGuid().ToString("N"));
            try
            {
                var session = new SessionManager();
                session.Start();
                session.UpdateMovingState(true, 1.0);

                // Non-race start point
                session.SetRacePointContext(false);
                session.AddTrackPoint(35.3600, 138.7200, 0, 0, 100, 30, 0, 150, 80, 130, 0, 0.0);

                // Race #1 (isTeleport: true bypasses 1s throttle for deterministic fast test)
                session.SetRacePointContext(true, raceIndex: 1, racePosition: 3, lapNumber: 0, raceTimeSec: 12.4);
                session.AddTrackPoint(35.3610, 138.7210, 0, 0, 105, 45, 0, 260, 90, 155, 2.0, 0.5, isTeleport: true);
                session.SetRacePointContext(true, raceIndex: 1, racePosition: 1, lapNumber: 1, raceTimeSec: 52.8);
                session.AddTrackPoint(35.3620, 138.7220, 0, 0, 115, 50, 0, 300, 95, 165, 3.0, 1.2, isTeleport: true);

                // Race #2
                session.SetRacePointContext(true, raceIndex: 2, racePosition: 2, lapNumber: 0, raceTimeSec: 25.0);
                session.AddTrackPoint(35.3650, 138.7250, 0, 0, 120, 48, 0, 280, 92, 160, 1.0, 2.0, isTeleport: true);

                var summary = session.StopAndExport(tempDir, 2.0, 20.0);
                Assert.NotNull(summary.Races);
                Assert.Equal(2, summary.Races!.Count);

                using var doc = JsonDocument.Parse(File.ReadAllText(summary.SavedJsonPath));
                var root = doc.RootElement;
                Assert.True(root.TryGetProperty("races", out var racesProp));
                Assert.Equal(2, racesProp.GetArrayLength());

                var p0 = root.GetProperty("points")[0];
                Assert.False(p0.TryGetProperty("IsInRace", out _));

                var p1 = root.GetProperty("points")[1];
                Assert.True(p1.GetProperty("IsInRace").GetBoolean());
                Assert.Equal(1, p1.GetProperty("RaceIndex").GetInt32());
                Assert.Equal(3, p1.GetProperty("RacePosition").GetInt32());
                Assert.Equal(0, p1.GetProperty("LapNumber").GetInt32());
                Assert.Equal(12.4, p1.GetProperty("RaceTimeSec").GetDouble());

                var history = SessionHistoryManager.GetHistoryList(tempDir);
                Assert.Single(history);
                Assert.Equal(2, history[0].RaceCount);
                Assert.True(history[0].RaceDurationSec > 0);
                Assert.Equal(0.7, history[0].RaceDistanceKm);
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        [Fact]
        public void SessionManager_StopAndExport_WithoutRace_ShouldOmitRaceFields_AndLoadLegacyJson()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "HC_NoRaceRec_" + Guid.NewGuid().ToString("N"));
            try
            {
                var session = new SessionManager();
                session.Start();
                session.SetRacePointContext(false);
                session.AddTrackPoint(35.36, 138.72, 0, 0, 100, 30, 0, 150, 80, 130, 0, 0.2);

                var summary = session.StopAndExport(tempDir, 0.2, 0.0);
                Assert.Null(summary.Races);

                string json = File.ReadAllText(summary.SavedJsonPath);
                Assert.DoesNotContain("\"races\"", json);
                Assert.DoesNotContain("\"IsInRace\"", json);

                // Also write a legacy JSON with no races field
                string legacyJson = @"{
  ""sessionId"": ""legacy_no_race"",
  ""startTime"": ""2026-08-01T10:00:00Z"",
  ""endTime"": ""2026-08-01T10:10:00Z"",
  ""summary"": {
    ""totalDurationSec"": 600,
    ""movingDurationSec"": 600,
    ""distanceKm"": 5.0
  },
  ""points"": []
}";
                File.WriteAllText(Path.Combine(tempDir, "HorizonCycling_legacy_no_race.json"), legacyJson);

                var list = SessionHistoryManager.GetHistoryList(tempDir);
                Assert.Equal(2, list.Count);
                Assert.All(list, item => Assert.Equal(0, item.RaceCount));
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }
    }
}
