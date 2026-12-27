using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;

namespace HorizonCyclingBridge.Telemetry
{
    public class TrackPoint
    {
        public DateTime Timestamp { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double PixelX { get; set; }
        public double PixelY { get; set; }
        public double Elevation { get; set; }
        public double SpeedKmh { get; set; }
        public double TargetSpeedKmh { get; set; }
        public double Power { get; set; }
        public double Cadence { get; set; }
        public double HeartRate { get; set; }
        public double Grade { get; set; }
        public double DistanceKm { get; set; }
        public bool IsTeleport { get; set; } = false;

        /// <summary>ワークアウト実行中の目標パワー (W)。非実行時は null (JSON 出力なし)</summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public double? WorkoutTargetPower { get; set; }

        /// <summary>ワークアウト実行中のブロック番号。非実行時は null (JSON 出力なし)</summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public int? WorkoutSegmentIndex { get; set; }

        /// <summary>レースイベント中フラグ。非レース時は null (JSON 出力なし)</summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public bool? IsInRace { get; set; }

        /// <summary>セッション内のレース区間連番 (1始まり)。非レース時は null (JSON 出力なし)</summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public int? RaceIndex { get; set; }

        /// <summary>レース中の現在順位 (1以上)。未取得/非レース時は null (JSON 出力なし)</summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public int? RacePosition { get; set; }

        /// <summary>レース中のラップ番号 (生値 0始まり)。非レース時は null (JSON 出力なし)</summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public int? LapNumber { get; set; }

        /// <summary>レース経過時間 (秒)。非レース時は null (JSON 出力なし)</summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public double? RaceTimeSec { get; set; }
    }

    /// <summary>走行セッション内のレース区間サマリー</summary>
    public class RaceSegmentRecord
    {
        public int Index { get; set; }
        public double StartElapsedSec { get; set; }
        public double EndElapsedSec { get; set; }
        public double DurationSec { get; set; }
        public double StartDistanceKm { get; set; }
        public double EndDistanceKm { get; set; }
        public double DistanceKm { get; set; }
        public double ElevationGainM { get; set; }
        public double AvgSpeedKmh { get; set; }
        public double MaxSpeedKmh { get; set; }
        public double AvgPowerWatts { get; set; }
        public double MaxPowerWatts { get; set; }
        public double AvgHeartRate { get; set; }
        public int BestPosition { get; set; }
        public int FinishPosition { get; set; }
        public int MaxLapNumber { get; set; }
        public double MaxRaceTimeSec { get; set; }
    }

    /// <summary>ワークアウト内ブロック別の記録結果</summary>
    public class WorkoutSegmentRecord
    {
        public int Index { get; set; }
        public string Type { get; set; } = "Steady";
        public int StartSec { get; set; }
        public int DurationSec { get; set; }
        public double TargetWatts { get; set; }
        public double AvgWatts { get; set; }
    }

    /// <summary>走行セッションに紐づくワークアウト記録</summary>
    public class WorkoutRecord
    {
        public string Title { get; set; } = "";
        public double Ftp { get; set; }
        public int PlannedDurationSec { get; set; }
        public int ActualDurationSec { get; set; }
        public bool Completed { get; set; }
        public double ComplianceTimeInTargetPct { get; set; }
        public List<WorkoutSegmentRecord> Segments { get; set; } = new List<WorkoutSegmentRecord>();
    }

    public enum SessionState
    {
        Stopped,
        Recording,
        AutoPaused,
        Paused
    }

    public class SessionSummary
    {
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public TimeSpan TotalDuration { get; set; }
        public TimeSpan MovingDuration { get; set; }
        public TimeSpan CyclingDuration { get; set; }
        public TimeSpan Duration { get => MovingDuration; set => MovingDuration = value; } // 互換性維持
        public double DistanceKm { get; set; }
        public double ElevationGainMeters { get; set; }
        public double ElevationLossMeters { get; set; }
        public double AvgSpeedKmh { get; set; }
        public double MaxSpeedKmh { get; set; }
        public double AvgPowerWatts { get; set; }
        public double MaxPowerWatts { get; set; }
        public double NormalizedPowerWatts { get; set; }
        public double AvgCadence { get; set; }
        public double AvgHeartRate { get; set; }
        public double MaxHeartRate { get; set; }
        public double CaloriesKcal { get; set; }
        public double Ftp { get; set; } = 200.0;
        public double IntensityFactor { get; set; } = 0.0;
        public double Tss { get; set; } = 0.0;
        public double CyclingAvgPowerWatts { get; set; }
        public double CyclingNormalizedPowerWatts { get; set; }
        public double CyclingIntensityFactor { get; set; }
        public double CyclingTss { get; set; }
        public double CyclingCaloriesKcal { get; set; }
        public double LegacyAvgPowerWatts { get; set; }
        public double LegacyNormalizedPowerWatts { get; set; }
        public double LegacyIntensityFactor { get; set; }
        public double LegacyTss { get; set; }
        public double LegacyCaloriesKcal { get; set; }
        public string SavedFilePath { get; set; } = "";
        public string SavedJsonPath { get; set; } = "";
        public WorkoutRecord? Workout { get; set; }
        public List<RaceSegmentRecord>? Races { get; set; }
    }

    public class SessionManager
    {
        private readonly List<TrackPoint> _trackPoints = new List<TrackPoint>();
        private readonly object _lock = new object();
        private DateTime _sessionStartTime;
        private DateTime _lastRecordTime;
        private double _movingSeconds = 0.0;
        private double _cyclingSeconds = 0.0;
        private double _accumulatedCyclingCaloriesKcal = 0.0;
        private double _accumulatedLegacyCaloriesKcal = 0.0;
        private double _accumulatedHrTss = 0.0;
        private bool _isManuallyPaused = false;
        private bool _isCurrentlyMoving = false;

        // リアルタイム NP / TSS 算出用（従来モード：全走行ポイント）
        private readonly List<double> _rolling30s = new List<double>();
        private double _rollingSum = 0.0;
        private double _sumFourthPower = 0.0;
        private int _rollingCount = 0;
        private double _sumPower = 0.0;
        private int _powerCount = 0;

        // リアルタイム NP / TSS 算出用（自転車のみモード：Power/Cadence/HRいずれか > 0 のポイント）
        private readonly List<double> _cyclingRolling30s = new List<double>();
        private double _cyclingRollingSum = 0.0;
        private double _cyclingSumFourthPower = 0.0;
        private int _cyclingRollingCount = 0;
        private double _cyclingSumPower = 0.0;
        private int _cyclingPowerCount = 0;

        /// <summary>
        /// 消費カロリー・TSS計算で自転車走行分（Power/Cadence/HeartRate > 0）のみを対象とするか
        /// </summary>
        public bool CyclingOnlyMetricsEnabled { get; set; } = true;

        /// <summary>
        /// 自転車として走行中であるか（パワー、ケイデンス、心拍数のいずれかが記録されているか）を判定
        /// </summary>
        public static bool IsCyclingActive(double powerWatts, double cadenceRpm, double heartRateBpm)
        {
            return powerWatts > 0.0 || cadenceRpm > 0.0 || heartRateBpm > 0.0;
        }

        /// <summary>
        /// 1ステップ（deltaSeconds秒）あたりの消費カロリー (kcal) を算出
        /// </summary>
        public static double CalculateStepCaloriesKcal(
            double deltaSeconds,
            double powerWatts,
            double cadenceRpm,
            double heartRateBpm,
            double speedKmh,
            double riderWeightKg,
            bool cyclingOnlyMetrics,
            int maxHeartRate = 190,
            int restingHeartRate = 60)
        {
            if (deltaSeconds <= 0.0) return 0.0;

            double safeWeight = riderWeightKg > 0 ? riderWeightKg : 70.0;
            double deltaHours = deltaSeconds / 3600.0;

            if (powerWatts > 0.0)
            {
                // パワー(W)ベース計算:
                // 機械的仕事量 Work(kJ) = Power(W) * deltaSeconds / 1000
                // 人間の運動効率約24% (1 kcal ≈ 4.184 kJ) により Work(kJ) * 1.0 kcal
                // 加えて体重に応じた安静時代謝(1.0 METs * weight * time)を加算
                double workKj = (powerWatts * deltaSeconds) / 1000.0;
                return (workKj * 1.0) + (safeWeight * deltaHours);
            }

            if (cyclingOnlyMetrics)
            {
                if (!IsCyclingActive(powerWatts, cadenceRpm, heartRateBpm))
                {
                    return 0.0;
                }

                if (heartRateBpm > 0.0)
                {
                    // 心拍予備率 (%HRR) に基づく METs 推定
                    int safeMaxHr = maxHeartRate > 100 ? maxHeartRate : 190;
                    int safeRestHr = (restingHeartRate > 30 && restingHeartRate < safeMaxHr) ? restingHeartRate : 60;
                    double hrrRatio = Math.Clamp((heartRateBpm - safeRestHr) / (double)(safeMaxHr - safeRestHr), 0.0, 1.0);
                    double mets = heartRateBpm <= safeRestHr ? 1.5 : (2.0 + hrrRatio * 8.0);
                    return mets * safeWeight * deltaHours * 1.05;
                }

                if (cadenceRpm > 0.0)
                {
                    // ケイデンスに基づく METs 推定
                    double mets = cadenceRpm < 60.0 ? 4.0 : (cadenceRpm < 80.0 ? 6.0 : 8.0);
                    return mets * safeWeight * deltaHours * 1.05;
                }

                return 0.0;
            }
            else
            {
                if (speedKmh >= 2.0)
                {
                    // 従来方式：パワーゼロ時の車速ベース走行METs推定
                    double mets = speedKmh < 15.0 ? 4.0 : (speedKmh < 22.0 ? 6.0 : (speedKmh < 28.0 ? 8.0 : 10.0));
                    return mets * safeWeight * deltaHours * 1.05;
                }
                return 0.0;
            }
        }

        /// <summary>
        /// パワー未計測・心拍数のみ計測時の1ステップあたりの心拍ベースTSS (hrTSS) を算出
        /// </summary>
        public static double CalculateStepHrTss(
            double deltaSeconds,
            double heartRateBpm,
            int maxHeartRate = 190,
            int restingHeartRate = 60)
        {
            if (deltaSeconds <= 0.0 || heartRateBpm <= 0.0) return 0.0;
            int safeMaxHr = maxHeartRate > 100 ? maxHeartRate : 190;
            int safeRestHr = (restingHeartRate > 30 && restingHeartRate < safeMaxHr) ? restingHeartRate : 60;
            double hrrRatio = Math.Clamp((heartRateBpm - safeRestHr) / (double)(safeMaxHr - safeRestHr), 0.0, 1.0);
            return (deltaSeconds / 3600.0) * Math.Pow(hrrRatio, 2) * 100.0;
        }

        /// <summary>
        /// 現在セッションのリアルタイム累積消費カロリー (kcal)
        /// </summary>
        public double CurrentCaloriesKcal
        {
            get
            {
                lock (_lock)
                {
                    double cal = CyclingOnlyMetricsEnabled ? _accumulatedCyclingCaloriesKcal : _accumulatedLegacyCaloriesKcal;
                    return Math.Round(cal, 1);
                }
            }
        }

        /// <summary>
        /// 現在セッションのリアルタイム正規化パワー (NP) (W)
        /// </summary>
        public double CurrentNormalizedPowerWatts
        {
            get
            {
                lock (_lock)
                {
                    if (CyclingOnlyMetricsEnabled)
                    {
                        if (_cyclingRollingCount > 0)
                        {
                            return Math.Round(Math.Pow(_cyclingSumFourthPower / _cyclingRollingCount, 0.25), 1);
                        }
                        return _cyclingPowerCount > 0 ? Math.Round(_cyclingSumPower / _cyclingPowerCount, 1) : 0.0;
                    }
                    else
                    {
                        if (_rollingCount > 0)
                        {
                            return Math.Round(Math.Pow(_sumFourthPower / _rollingCount, 0.25), 1);
                        }
                        return _powerCount > 0 ? Math.Round(_sumPower / _powerCount, 1) : 0.0;
                    }
                }
            }
        }

        /// <summary>
        /// 指定されたFTPに基づく現在セッションのリアルタイム強弱度 (Intensity Factor, IF)
        /// </summary>
        public double GetCurrentIntensityFactor(double ftp)
        {
            lock (_lock)
            {
                if (ftp <= 0) return 0.0;
                double np = CurrentNormalizedPowerWatts;
                if (np <= 0) return 0.0;
                return Math.Round(np / ftp, 2);
            }
        }

        /// <summary>
        /// 指定されたFTPに基づく現在セッションのリアルタイムTSS (Training Stress Score)
        /// TSS = (t * NP * IF) / (FTP * 3600) * 100 = (t * NP^2) / (FTP^2 * 3600) * 100
        /// </summary>
        public double GetCurrentTss(double ftp)
        {
            lock (_lock)
            {
                if (CyclingOnlyMetricsEnabled)
                {
                    if (_cyclingSeconds <= 0) return 0.0;
                    double np = CurrentNormalizedPowerWatts;
                    if (np > 0 && ftp > 0)
                    {
                        double tss = (_cyclingSeconds * Math.Pow(np, 2)) / (Math.Pow(ftp, 2) * 3600.0) * 100.0;
                        return Math.Round(tss + _accumulatedHrTss, 1);
                    }
                    return Math.Round(_accumulatedHrTss, 1);
                }
                else
                {
                    if (ftp <= 0 || _movingSeconds <= 0) return 0.0;
                    double np = CurrentNormalizedPowerWatts;
                    if (np <= 0) return 0.0;
                    double tss = (_movingSeconds * Math.Pow(np, 2)) / (Math.Pow(ftp, 2) * 3600.0) * 100.0;
                    return Math.Round(tss, 1);
                }
            }
        }

        public SessionState State
        {
            get
            {
                lock (_lock)
                {
                    if (_sessionStartTime == DateTime.MinValue) return SessionState.Stopped;
                    if (_isManuallyPaused) return SessionState.Paused;
                    return _isCurrentlyMoving ? SessionState.Recording : SessionState.AutoPaused;
                }
            }
        }

        public TimeSpan ElapsedTime
        {
            get
            {
                lock (_lock)
                {
                    return TimeSpan.FromSeconds(_movingSeconds);
                }
            }
        }

        public TimeSpan CyclingElapsedTime
        {
            get
            {
                lock (_lock)
                {
                    return TimeSpan.FromSeconds(_cyclingSeconds);
                }
            }
        }

        public TimeSpan TotalElapsedTime
        {
            get
            {
                lock (_lock)
                {
                    if (_sessionStartTime == DateTime.MinValue) return TimeSpan.Zero;
                    return DateTime.UtcNow - _sessionStartTime;
                }
            }
        }

        public int PointCount
        {
            get
            {
                lock (_lock) return _trackPoints.Count;
            }
        }

        // ワークアウト記録用コンテキスト
        private HorizonCyclingBridge.Workout.WorkoutDefinition? _workoutDef;
        private double _workoutFtp = 200.0;
        private bool _workoutCompleted = false;
        private double? _pendingWorkoutTarget;
        private int? _pendingWorkoutSegment;

        // レース記録用コンテキスト
        private bool _pendingIsInRace;
        private int? _pendingRaceIndex;
        private int? _pendingRacePosition;
        private int? _pendingLapNumber;
        private double? _pendingRaceTimeSec;

        /// <summary>ワークアウト開始を登録する (セッション開始前後どちらでも可)</summary>
        public void BeginWorkoutRecord(HorizonCyclingBridge.Workout.WorkoutDefinition def, double ftp)
        {
            lock (_lock)
            {
                _workoutDef = def;
                _workoutFtp = ftp > 0 ? ftp : 200.0;
                _workoutCompleted = false;
            }
        }

        /// <summary>ワークアウト完了を記録する</summary>
        public void MarkWorkoutCompleted()
        {
            lock (_lock) { _workoutCompleted = true; }
        }

        /// <summary>次回 AddTrackPoint に付与するワークアウト目標を設定 (null でクリア)</summary>
        public void SetWorkoutPointContext(double? targetWatts, int? segmentIndex)
        {
            lock (_lock)
            {
                _pendingWorkoutTarget = targetWatts;
                _pendingWorkoutSegment = segmentIndex;
            }
        }

        /// <summary>次回 AddTrackPoint に付与するレース状態を設定 (非レース時は全項目 null でクリア)</summary>
        public void SetRacePointContext(bool isInRace, int? raceIndex = null, int? racePosition = null, int? lapNumber = null, double? raceTimeSec = null)
        {
            lock (_lock)
            {
                if (!isInRace)
                {
                    _pendingIsInRace = false;
                    _pendingRaceIndex = null;
                    _pendingRacePosition = null;
                    _pendingLapNumber = null;
                    _pendingRaceTimeSec = null;
                    return;
                }

                _pendingIsInRace = true;
                _pendingRaceIndex = raceIndex;
                _pendingRacePosition = (racePosition.HasValue && racePosition.Value > 0) ? racePosition.Value : null;
                _pendingLapNumber = lapNumber;
                _pendingRaceTimeSec = raceTimeSec.HasValue ? Math.Round(raceTimeSec.Value, 1) : null;
            }
        }

        /// <summary>トラックポイントから連続するレース区間を集計する。レース点がなければ null</summary>
        public static List<RaceSegmentRecord>? BuildRaceRecords(IReadOnlyList<TrackPoint> points)
        {
            if (points == null || points.Count == 0) return null;

            DateTime t0 = points[0].Timestamp;
            var segments = new List<(int index, List<TrackPoint> pts)>();
            List<TrackPoint>? currentPts = null;
            int currentIdx = 0;

            foreach (var p in points)
            {
                if (p.IsInRace == true)
                {
                    int idx = p.RaceIndex ?? 1;
                    if (currentPts == null || currentIdx != idx)
                    {
                        currentPts = new List<TrackPoint>();
                        currentIdx = idx;
                        segments.Add((idx, currentPts));
                    }
                    currentPts.Add(p);
                }
                else
                {
                    currentPts = null;
                    currentIdx = 0;
                }
            }

            if (segments.Count == 0) return null;

            var records = new List<RaceSegmentRecord>(segments.Count);
            foreach (var (_, segPts) in segments)
            {
                int seqIndex = records.Count + 1;
                var first = segPts[0];
                var last = segPts[segPts.Count - 1];

                double startElapsed = Math.Max(0.0, (first.Timestamp - t0).TotalSeconds);
                double endElapsed = Math.Max(startElapsed, (last.Timestamp - t0).TotalSeconds);
                double maxRaceTime = 0.0;
                double sumSpeed = 0.0, maxSpeed = 0.0;
                double sumPower = 0.0, maxPower = 0.0;
                double sumHr = 0.0;
                int hrCount = 0;
                int bestPos = 0, finishPos = 0, maxLap = 0;
                double elevGain = 0.0;

                for (int i = 0; i < segPts.Count; i++)
                {
                    var pt = segPts[i];
                    pt.RaceIndex = seqIndex;
                    sumSpeed += pt.SpeedKmh;
                    if (pt.SpeedKmh > maxSpeed) maxSpeed = pt.SpeedKmh;

                    sumPower += pt.Power;
                    if (pt.Power > maxPower) maxPower = pt.Power;

                    if (pt.HeartRate > 0)
                    {
                        sumHr += pt.HeartRate;
                        hrCount++;
                    }

                    if (pt.RacePosition.HasValue && pt.RacePosition.Value > 0)
                    {
                        int pos = pt.RacePosition.Value;
                        if (bestPos == 0 || pos < bestPos) bestPos = pos;
                        finishPos = pos;
                    }

                    if (pt.LapNumber.HasValue && pt.LapNumber.Value > maxLap)
                    {
                        maxLap = pt.LapNumber.Value;
                    }

                    if (pt.RaceTimeSec.HasValue && pt.RaceTimeSec.Value > maxRaceTime)
                    {
                        maxRaceTime = pt.RaceTimeSec.Value;
                    }

                    if (i > 0 && !pt.IsTeleport)
                    {
                        double dEle = pt.Elevation - segPts[i - 1].Elevation;
                        if (dEle > 0.0) elevGain += dEle;
                    }
                }

                double tsDuration = (last.Timestamp - first.Timestamp).TotalSeconds;
                double durationSec = tsDuration > 0.0
                    ? tsDuration
                    : (maxRaceTime > 0.0 ? maxRaceTime : segPts.Count);

                double startDist = Math.Round(first.DistanceKm, 2);
                double endDist = Math.Round(last.DistanceKm, 2);
                double distKm = Math.Round(Math.Max(0.0, last.DistanceKm - first.DistanceKm), 2);

                records.Add(new RaceSegmentRecord
                {
                    Index = seqIndex,
                    StartElapsedSec = Math.Round(startElapsed, 1),
                    EndElapsedSec = Math.Round(endElapsed, 1),
                    DurationSec = Math.Round(durationSec, 1),
                    StartDistanceKm = startDist,
                    EndDistanceKm = endDist,
                    DistanceKm = distKm,
                    ElevationGainM = Math.Round(elevGain, 1),
                    AvgSpeedKmh = Math.Round(sumSpeed / segPts.Count, 1),
                    MaxSpeedKmh = Math.Round(maxSpeed, 1),
                    AvgPowerWatts = Math.Round(sumPower / segPts.Count, 1),
                    MaxPowerWatts = Math.Round(maxPower, 0),
                    AvgHeartRate = hrCount > 0 ? Math.Round(sumHr / hrCount, 0) : 0.0,
                    BestPosition = bestPos,
                    FinishPosition = finishPos,
                    MaxLapNumber = maxLap,
                    MaxRaceTimeSec = Math.Round(maxRaceTime, 1)
                });
            }

            return records;
        }

        /// <summary>トラックポイントからワークアウト記録を集計する。ワークアウトポイントがなければ null</summary>
        public static WorkoutRecord? BuildWorkoutRecord(
            HorizonCyclingBridge.Workout.WorkoutDefinition? def,
            double ftp,
            bool completed,
            IReadOnlyList<TrackPoint> points,
            double tolerancePct = 0.05)
        {
            if (def == null) return null;

            var wPoints = new List<TrackPoint>();
            foreach (var p in points)
            {
                if (p.WorkoutSegmentIndex.HasValue && p.WorkoutTargetPower.HasValue) wPoints.Add(p);
            }
            if (wPoints.Count == 0) return null;

            var rec = new WorkoutRecord
            {
                Title = def.Title,
                Ftp = ftp,
                PlannedDurationSec = def.TotalDurationSec,
                ActualDurationSec = (int)Math.Round(Math.Max(0, (wPoints[wPoints.Count - 1].Timestamp - wPoints[0].Timestamp).TotalSeconds)),
                Completed = completed
            };

            int inTarget = 0;
            int evaluated = 0;
            foreach (var p in wPoints)
            {
                double t = p.WorkoutTargetPower!.Value;
                if (t <= 0) continue;
                evaluated++;
                if (Math.Abs(p.Power - t) <= t * tolerancePct) inTarget++;
            }
            rec.ComplianceTimeInTargetPct = evaluated > 0 ? Math.Round(inTarget * 100.0 / evaluated, 1) : 0.0;

            foreach (var seg in def.Segments)
            {
                double sumP = 0, sumT = 0; int n = 0;
                foreach (var p in wPoints)
                {
                    if (p.WorkoutSegmentIndex == seg.SegmentIndex)
                    {
                        sumP += p.Power; sumT += p.WorkoutTargetPower!.Value; n++;
                    }
                }
                if (n == 0) continue; // 未実施ブロックは出力しない
                rec.Segments.Add(new WorkoutSegmentRecord
                {
                    Index = seg.SegmentIndex,
                    Type = seg.SegmentType,
                    StartSec = seg.StartSec,
                    DurationSec = seg.DurationSec,
                    TargetWatts = Math.Round(sumT / n, 0),
                    AvgWatts = Math.Round(sumP / n, 0)
                });
            }
            return rec;
        }

        public void Start()
        {
            lock (_lock)
            {
                _trackPoints.Clear();
                _sessionStartTime = DateTime.UtcNow;
                _movingSeconds = 0.0;
                _cyclingSeconds = 0.0;
                _accumulatedCyclingCaloriesKcal = 0.0;
                _accumulatedLegacyCaloriesKcal = 0.0;
                _accumulatedHrTss = 0.0;
                _lastRecordTime = DateTime.MinValue;
                _isManuallyPaused = false;
                _isCurrentlyMoving = false;

                _rolling30s.Clear();
                _rollingSum = 0.0;
                _sumFourthPower = 0.0;
                _rollingCount = 0;
                _sumPower = 0.0;
                _powerCount = 0;

                _cyclingRolling30s.Clear();
                _cyclingRollingSum = 0.0;
                _cyclingSumFourthPower = 0.0;
                _cyclingRollingCount = 0;
                _cyclingSumPower = 0.0;
                _cyclingPowerCount = 0;

                _pendingIsInRace = false;
                _pendingRaceIndex = null;
                _pendingRacePosition = null;
                _pendingLapNumber = null;
                _pendingRaceTimeSec = null;
            }
        }

        public void Pause()
        {
            lock (_lock)
            {
                _isManuallyPaused = true;
            }
        }

        public void Resume()
        {
            lock (_lock)
            {
                _isManuallyPaused = false;
            }
        }

        /// <summary>
        /// 走行状態の更新および移動時間・消費カロリーの積算（ケイデンス・心拍数対応）
        /// </summary>
        public void UpdateMovingState(
            bool isMoving,
            double deltaSeconds,
            double powerWatts,
            double speedKmh,
            double riderWeightKg,
            double cadenceRpm,
            double heartRateBpm,
            int maxHeartRate = 190,
            int restingHeartRate = 60)
        {
            lock (_lock)
            {
                if (_sessionStartTime == DateTime.MinValue || _isManuallyPaused)
                {
                    _isCurrentlyMoving = false;
                    return;
                }

                _isCurrentlyMoving = isMoving;
                if (isMoving && deltaSeconds > 0 && deltaSeconds < 2.0)
                {
                    _movingSeconds += deltaSeconds;
                    _accumulatedLegacyCaloriesKcal += CalculateStepCaloriesKcal(
                        deltaSeconds, powerWatts, cadenceRpm, heartRateBpm, speedKmh, riderWeightKg,
                        cyclingOnlyMetrics: false, maxHeartRate, restingHeartRate);

                    if (IsCyclingActive(powerWatts, cadenceRpm, heartRateBpm))
                    {
                        _cyclingSeconds += deltaSeconds;
                        _accumulatedCyclingCaloriesKcal += CalculateStepCaloriesKcal(
                            deltaSeconds, powerWatts, cadenceRpm, heartRateBpm, speedKmh, riderWeightKg,
                            cyclingOnlyMetrics: true, maxHeartRate, restingHeartRate);

                        if (powerWatts <= 0.0 && heartRateBpm > 0.0)
                        {
                            _accumulatedHrTss += CalculateStepHrTss(deltaSeconds, heartRateBpm, maxHeartRate, restingHeartRate);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 走行状態の更新および移動時間・消費カロリーの積算
        /// </summary>
        public void UpdateMovingState(bool isMoving, double deltaSeconds, double powerWatts = 0.0, double speedKmh = 0.0, double riderWeightKg = 70.0)
        {
            UpdateMovingState(isMoving, deltaSeconds, powerWatts, speedKmh, riderWeightKg, 0.0, 0.0);
        }

        /// <summary>
        /// 互換用オーバーロード
        /// </summary>
        public void UpdateMovingState(bool isMoving, double deltaSeconds)
        {
            UpdateMovingState(isMoving, deltaSeconds, 0.0, 0.0, 70.0, 0.0, 0.0);
        }

        /// <summary>
        /// 互換用オーバーロード (lat, lon, ele, speedKmh, power, cadence, heartRate)
        /// </summary>
        public void AddTrackPoint(double lat, double lon, double ele, double speedKmh, double power, double cadence, double heartRate = 0)
        {
            AddTrackPoint(lat, lon, ele, speedKmh, 0.0, power, cadence, heartRate, 0.0, 0.0);
        }

        /// <summary>
        /// トラックポイントを記録（Pixel座標指定付き）
        /// </summary>
        public void AddTrackPoint(double lat, double lon, double pixelX, double pixelY, double ele, double speedKmh, double targetSpeedKmh, double power, double cadence, double heartRate, double grade, double distKm, bool isTeleport = false)
        {
            lock (_lock)
            {
                if (_sessionStartTime == DateTime.MinValue || _isManuallyPaused) return;

                DateTime now = DateTime.UtcNow;

                // 初回ポイントまたはテレポート時は即時記録。それ以降は移動中かつ1秒間隔で記録
                bool isFirstPoint = _trackPoints.Count == 0;
                if (!isFirstPoint && !isTeleport && !_isCurrentlyMoving) return;

                if (!isFirstPoint && !isTeleport && (now - _lastRecordTime).TotalMilliseconds < 1000) return;

                // pixelX/Yが未指定の場合、GPSからの逆算
                if (pixelX == 0 && pixelY == 0 && (lat != 0 || lon != 0))
                {
                    double worldX = (lon - 138.7274) * 91287.0;
                    double worldZ = (35.3606 - lat) * 111139.0;
                    pixelX = 4096.0 + worldX * 0.263;
                    pixelY = 4096.0 - worldZ * 0.263;
                }

                _lastRecordTime = now;
                _trackPoints.Add(new TrackPoint
                {
                    Timestamp = now,
                    Latitude = lat,
                    Longitude = lon,
                    PixelX = Math.Round(pixelX, 1),
                    PixelY = Math.Round(pixelY, 1),
                    Elevation = ele,
                    SpeedKmh = speedKmh,
                    TargetSpeedKmh = targetSpeedKmh,
                    Power = power,
                    Cadence = cadence,
                    HeartRate = heartRate,
                    Grade = grade,
                    DistanceKm = distKm,
                    IsTeleport = isTeleport,
                    WorkoutTargetPower = _pendingWorkoutTarget,
                    WorkoutSegmentIndex = _pendingWorkoutSegment,
                    IsInRace = _pendingIsInRace ? true : null,
                    RaceIndex = _pendingIsInRace ? _pendingRaceIndex : null,
                    RacePosition = _pendingIsInRace ? _pendingRacePosition : null,
                    LapNumber = _pendingIsInRace ? _pendingLapNumber : null,
                    RaceTimeSec = _pendingIsInRace ? _pendingRaceTimeSec : null
                });

                // 1. 従来モード用ローリング値更新（全ポイント）
                _sumPower += power;
                _powerCount++;
                _rolling30s.Add(power);
                _rollingSum += power;
                if (_rolling30s.Count > 30)
                {
                    _rollingSum -= _rolling30s[0];
                    _rolling30s.RemoveAt(0);
                }
                if (_rolling30s.Count >= 10)
                {
                    double rollAvg = _rollingSum / _rolling30s.Count;
                    _sumFourthPower += Math.Pow(rollAvg, 4);
                    _rollingCount++;
                }

                // 2. 自転車のみモード用ローリング値更新（Power/Cadence/HRいずれか > 0 のみ）
                if (IsCyclingActive(power, cadence, heartRate))
                {
                    _cyclingSumPower += power;
                    _cyclingPowerCount++;
                    _cyclingRolling30s.Add(power);
                    _cyclingRollingSum += power;
                    if (_cyclingRolling30s.Count > 30)
                    {
                        _cyclingRollingSum -= _cyclingRolling30s[0];
                        _cyclingRolling30s.RemoveAt(0);
                    }
                    if (_cyclingRolling30s.Count >= 10)
                    {
                        double cRollAvg = _cyclingRollingSum / _cyclingRolling30s.Count;
                        _cyclingSumFourthPower += Math.Pow(cRollAvg, 4);
                        _cyclingRollingCount++;
                    }
                }
            }
        }

        /// <summary>
        /// トラックポイントを記録（初回スタート地点、または移動中に1秒間隔で記録）
        /// </summary>
        public void AddTrackPoint(double lat, double lon, double ele, double speedKmh, double targetSpeedKmh, double power, double cadence, double heartRate, double grade, double distKm)
        {
            AddTrackPoint(lat, lon, 0, 0, ele, speedKmh, targetSpeedKmh, power, cadence, heartRate, grade, distKm);
        }

        public SessionSummary StopAndExport(
            string outputDirectory,
            double totalDistanceKm,
            double elevationGainM,
            double riderWeightKg = 70.0,
            double ftp = 200.0,
            bool? cyclingOnlyMetrics = null,
            int maxHeartRate = 190,
            int restingHeartRate = 60)
        {
            lock (_lock)
            {
                bool useCyclingOnly = cyclingOnlyMetrics ?? CyclingOnlyMetricsEnabled;
                DateTime endTime = DateTime.UtcNow;
                var summary = new SessionSummary
                {
                    StartTime = _sessionStartTime != DateTime.MinValue ? _sessionStartTime : endTime,
                    EndTime = endTime,
                    TotalDuration = _sessionStartTime != DateTime.MinValue ? (endTime - _sessionStartTime) : TimeSpan.Zero,
                    MovingDuration = TimeSpan.FromSeconds(_movingSeconds),
                    CyclingDuration = TimeSpan.FromSeconds(_cyclingSeconds),
                    DistanceKm = totalDistanceKm,
                    ElevationGainMeters = elevationGainM,
                };

                _sessionStartTime = DateTime.MinValue;
                _isCurrentlyMoving = false;
                _isManuallyPaused = false;

                // 記録ポイントが0件かつ移動距離が0の場合はファイルを保存しない
                if (_trackPoints.Count == 0 && totalDistanceKm < 0.001)
                {
                    _trackPoints.Clear();
                    summary.SavedFilePath = string.Empty;
                    summary.SavedJsonPath = string.Empty;
                    return summary;
                }

                if (_trackPoints.Count > 0)
                {
                    double sumPowerAll = 0;
                    double sumPowerCycling = 0;
                    int cyclingPointCount = 0;
                    double maxPower = 0;
                    double maxSpeed = 0;
                    double sumCadence = 0;
                    int cadenceCount = 0;
                    double sumHeartRate = 0;
                    int hrCount = 0;
                    double maxHrRecorded = 0;

                    List<double> rolling30sAll = new List<double>();
                    double sumFourthPowerAll = 0;
                    int rollingCountAll = 0;

                    List<double> rolling30sCycling = new List<double>();
                    double sumFourthPowerCycling = 0;
                    int rollingCountCycling = 0;

                    double safeWeight = riderWeightKg > 0 ? riderWeightKg : 70.0;
                    double pointsCyclingCalories = 0.0;
                    double pointsHrTss = 0.0;

                    for (int i = 0; i < _trackPoints.Count; i++)
                    {
                        var pt = _trackPoints[i];
                        sumPowerAll += pt.Power;
                        if (pt.Power > maxPower) maxPower = pt.Power;
                        if (pt.SpeedKmh > maxSpeed) maxSpeed = pt.SpeedKmh;
                        if (pt.Cadence > 0)
                        {
                            sumCadence += pt.Cadence;
                            cadenceCount++;
                        }
                        if (pt.HeartRate > 0)
                        {
                            sumHeartRate += pt.HeartRate;
                            hrCount++;
                            if (pt.HeartRate > maxHrRecorded) maxHrRecorded = pt.HeartRate;
                        }

                        // 全ポイント30秒ローリング平均
                        rolling30sAll.Add(pt.Power);
                        if (rolling30sAll.Count > 30) rolling30sAll.RemoveAt(0);
                        if (rolling30sAll.Count >= 10)
                        {
                            double rollAvg = 0;
                            for (int r = 0; r < rolling30sAll.Count; r++) rollAvg += rolling30sAll[r];
                            rollAvg /= rolling30sAll.Count;
                            sumFourthPowerAll += Math.Pow(rollAvg, 4);
                            rollingCountAll++;
                        }

                        // 自転車アクティブポイントのみの集計
                        if (IsCyclingActive(pt.Power, pt.Cadence, pt.HeartRate))
                        {
                            sumPowerCycling += pt.Power;
                            cyclingPointCount++;

                            rolling30sCycling.Add(pt.Power);
                            if (rolling30sCycling.Count > 30) rolling30sCycling.RemoveAt(0);
                            if (rolling30sCycling.Count >= 10)
                            {
                                double cRollAvg = 0;
                                for (int r = 0; r < rolling30sCycling.Count; r++) cRollAvg += rolling30sCycling[r];
                                cRollAvg /= rolling30sCycling.Count;
                                sumFourthPowerCycling += Math.Pow(cRollAvg, 4);
                                rollingCountCycling++;
                            }

                            pointsCyclingCalories += CalculateStepCaloriesKcal(
                                1.0, pt.Power, pt.Cadence, pt.HeartRate, pt.SpeedKmh, safeWeight,
                                cyclingOnlyMetrics: true, maxHeartRate, restingHeartRate);
                            if (pt.Power <= 0.0 && pt.HeartRate > 0.0)
                            {
                                pointsHrTss += CalculateStepHrTss(1.0, pt.HeartRate, maxHeartRate, restingHeartRate);
                            }
                        }
                    }

                    summary.MaxPowerWatts = maxPower;
                    summary.MaxSpeedKmh = maxSpeed;
                    summary.AvgCadence = cadenceCount > 0 ? (sumCadence / cadenceCount) : 0;
                    summary.AvgHeartRate = hrCount > 0 ? (sumHeartRate / hrCount) : 0;
                    summary.MaxHeartRate = maxHrRecorded;
                    summary.AvgSpeedKmh = summary.MovingDuration.TotalHours > 0 ? (totalDistanceKm / summary.MovingDuration.TotalHours) : 0;
                    summary.Ftp = ftp > 0 ? ftp : 200.0;

                    double effectiveCyclingSeconds = _cyclingSeconds;
                    if (effectiveCyclingSeconds <= 0.0 && cyclingPointCount > 0)
                    {
                        effectiveCyclingSeconds = _movingSeconds > 0.0
                            ? _movingSeconds * ((double)cyclingPointCount / _trackPoints.Count)
                            : cyclingPointCount;
                    }
                    summary.CyclingDuration = TimeSpan.FromSeconds(effectiveCyclingSeconds);

                    // 自転車走行分のみのメトリクス算出 (リアルタイム表示と完全に一致させるため NP は小数第1位丸めで IF/TSS を計算)
                    double cyclingAvgPowerRaw = cyclingPointCount > 0 ? (sumPowerCycling / cyclingPointCount) : 0.0;
                    summary.CyclingAvgPowerWatts = Math.Round(cyclingAvgPowerRaw, 1);
                    double cyclingNpExact = rollingCountCycling > 0
                        ? Math.Round(Math.Pow(sumFourthPowerCycling / rollingCountCycling, 0.25), 1)
                        : summary.CyclingAvgPowerWatts;
                    summary.CyclingNormalizedPowerWatts = Math.Round(cyclingNpExact, 0);

                    double hrTssToAdd = _accumulatedHrTss > 0.0 ? _accumulatedHrTss : pointsHrTss;
                    if (cyclingNpExact > 0 && summary.Ftp > 0)
                    {
                        summary.CyclingIntensityFactor = Math.Round(cyclingNpExact / summary.Ftp, 2);
                        if (effectiveCyclingSeconds > 0)
                        {
                            double powerTss = (effectiveCyclingSeconds * Math.Pow(cyclingNpExact, 2)) / (Math.Pow(summary.Ftp, 2) * 3600.0) * 100.0;
                            summary.CyclingTss = Math.Round(powerTss + hrTssToAdd, 1);
                        }
                        else
                        {
                            summary.CyclingTss = Math.Round(hrTssToAdd, 1);
                        }
                    }
                    else
                    {
                        summary.CyclingIntensityFactor = 0.0;
                        summary.CyclingTss = hrTssToAdd > 0.0 ? Math.Round(hrTssToAdd, 1) : 0.0;
                    }

                    if (_accumulatedCyclingCaloriesKcal > 0.0)
                    {
                        summary.CyclingCaloriesKcal = Math.Round(Math.Round(_accumulatedCyclingCaloriesKcal, 1), 0);
                    }
                    else if (cyclingPointCount > 0)
                    {
                        summary.CyclingCaloriesKcal = Math.Round(pointsCyclingCalories, 0);
                    }
                    else
                    {
                        summary.CyclingCaloriesKcal = 0.0;
                    }

                    // 従来方式（全移動時間）のメトリクス算出
                    double legacyAvgPowerRaw = sumPowerAll / _trackPoints.Count;
                    summary.LegacyAvgPowerWatts = Math.Round(legacyAvgPowerRaw, 1);
                    double legacyNpExact = rollingCountAll > 0
                        ? Math.Round(Math.Pow(sumFourthPowerAll / rollingCountAll, 0.25), 1)
                        : summary.LegacyAvgPowerWatts;
                    summary.LegacyNormalizedPowerWatts = Math.Round(legacyNpExact, 0);

                    if (legacyNpExact > 0 && summary.Ftp > 0)
                    {
                        summary.LegacyIntensityFactor = Math.Round(legacyNpExact / summary.Ftp, 2);
                        if (summary.MovingDuration.TotalSeconds > 0)
                        {
                            summary.LegacyTss = Math.Round((summary.MovingDuration.TotalSeconds * Math.Pow(legacyNpExact, 2)) / (Math.Pow(summary.Ftp, 2) * 3600.0) * 100.0, 1);
                        }
                    }

                    if (_accumulatedLegacyCaloriesKcal > 0.0)
                    {
                        summary.LegacyCaloriesKcal = Math.Round(Math.Round(_accumulatedLegacyCaloriesKcal, 1), 0);
                    }
                    else
                    {
                        double workKj = (legacyAvgPowerRaw * summary.MovingDuration.TotalSeconds) / 1000.0;
                        summary.LegacyCaloriesKcal = Math.Round(workKj * 1.0 + (safeWeight * summary.MovingDuration.TotalHours), 0);
                    }

                    if (useCyclingOnly)
                    {
                        summary.AvgPowerWatts = summary.CyclingAvgPowerWatts;
                        summary.NormalizedPowerWatts = summary.CyclingNormalizedPowerWatts;
                        summary.IntensityFactor = summary.CyclingIntensityFactor;
                        summary.Tss = summary.CyclingTss;
                        summary.CaloriesKcal = summary.CyclingCaloriesKcal;
                    }
                    else
                    {
                        summary.AvgPowerWatts = summary.LegacyAvgPowerWatts;
                        summary.NormalizedPowerWatts = summary.LegacyNormalizedPowerWatts;
                        summary.IntensityFactor = summary.LegacyIntensityFactor;
                        summary.Tss = summary.LegacyTss;
                        summary.CaloriesKcal = summary.LegacyCaloriesKcal;
                    }

                    summary.Workout = BuildWorkoutRecord(_workoutDef, _workoutFtp, _workoutCompleted, _trackPoints);
                    summary.Races = BuildRaceRecords(_trackPoints);
                    _workoutDef = null;
                    _workoutCompleted = false;
                    _pendingWorkoutTarget = null;
                    _pendingWorkoutSegment = null;
                    _pendingIsInRace = false;
                    _pendingRaceIndex = null;
                    _pendingRacePosition = null;
                    _pendingLapNumber = null;
                    _pendingRaceTimeSec = null;

                    Directory.CreateDirectory(outputDirectory);
                    string timeStampStr = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    string gpxPath = Path.Combine(outputDirectory, $"HorizonCycling_{timeStampStr}.gpx");
                    string jsonPath = Path.Combine(outputDirectory, $"HorizonCycling_{timeStampStr}.json");

                    // 1. GPX 1.1 エクスポート
                    GpxExporter.ExportGpx(gpxPath, _trackPoints, summary);
                    summary.SavedFilePath = gpxPath;

                    // 2. JSON エクスポート
                    JsonExporter.ExportJson(jsonPath, _trackPoints, summary);
                    summary.SavedJsonPath = jsonPath;

                    _trackPoints.Clear();
                }

                return summary;
            }
        }

        public List<TrackPoint> GetRecentPoints(int maxPoints = 500)
        {
            lock (_lock)
            {
                if (_trackPoints.Count <= maxPoints) return new List<TrackPoint>(_trackPoints);
                return _trackPoints.GetRange(_trackPoints.Count - maxPoints, maxPoints);
            }
        }
    }

    public static class GpxExporter
    {
        public static void ExportGpx(string filePath, IReadOnlyList<TrackPoint> points, SessionSummary summary)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.AppendLine("<gpx creator=\"HorizonCycling\" version=\"1.1\"");
            sb.AppendLine("     xmlns=\"http://www.topografix.com/GPX/1/1\"");
            sb.AppendLine("     xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"");
            sb.AppendLine("     xmlns:gpxtpx=\"http://www.garmin.com/xmlschemas/TrackPointExtension/v1\"");
            sb.AppendLine("     xsi:schemaLocation=\"http://www.topografix.com/GPX/1/1 http://www.topografix.com/GPX/1/1/gpx.xsd http://www.garmin.com/xmlschemas/TrackPointExtension/v1 http://www.garmin.com/xmlschemas/TrackPointExtensionv1.xsd\">");
            sb.AppendLine("  <metadata>");
            sb.AppendLine($"    <name>HorizonCycling Activity - {summary.StartTime:yyyy-MM-dd HH:mm}</name>");
            sb.AppendLine($"    <time>{summary.StartTime:yyyy-MM-ddTHH:mm:ssZ}</time>");
            sb.AppendLine("  </metadata>");
            sb.AppendLine("  <trk>");
            sb.AppendLine("    <name>Forza Horizon Virtual Ride</name>");
            sb.AppendLine("    <type>Cycling</type>");
            sb.AppendLine("    <trkseg>");

            var nfi = CultureInfo.InvariantCulture.NumberFormat;
            TrackPoint? prevPt = null;

            foreach (var pt in points)
            {
                if (prevPt != null)
                {
                    // 2点間の直線距離が45px相当（約170m以上）急変、または明示的テレポートの場合にtrksegを分割
                    double dLat = (pt.Latitude - prevPt.Latitude) * 111139.0;
                    double dLon = (pt.Longitude - prevPt.Longitude) * 91287.0;
                    double distMeters = Math.Sqrt(dLat * dLat + dLon * dLon);
                    bool isJump = pt.IsTeleport || (distMeters >= 170.0);

                    if (isJump)
                    {
                        sb.AppendLine("    </trkseg>");
                        sb.AppendLine("    <trkseg>");
                    }
                }
                prevPt = pt;

                sb.AppendLine($"      <trkpt lat=\"{pt.Latitude.ToString("F7", nfi)}\" lon=\"{pt.Longitude.ToString("F7", nfi)}\">");
                sb.AppendLine($"        <ele>{pt.Elevation.ToString("F2", nfi)}</ele>");
                sb.AppendLine($"        <time>{pt.Timestamp:yyyy-MM-ddTHH:mm:ssZ}</time>");
                sb.AppendLine("        <extensions>");
                sb.AppendLine($"          <power>{Math.Round(pt.Power)}</power>");
                sb.AppendLine($"          <targetSpeed>{pt.TargetSpeedKmh.ToString("F1", nfi)}</targetSpeed>");
                sb.AppendLine($"          <grade>{pt.Grade.ToString("F1", nfi)}</grade>");
                sb.AppendLine("          <gpxtpx:TrackPointExtension>");
                sb.AppendLine($"            <gpxtpx:speed>{(pt.SpeedKmh / 3.6).ToString("F2", nfi)}</gpxtpx:speed>");
                if (pt.Cadence > 0)
                {
                    sb.AppendLine($"            <gpxtpx:cad>{Math.Round(pt.Cadence)}</gpxtpx:cad>");
                }
                if (pt.HeartRate > 0)
                {
                    sb.AppendLine($"            <gpxtpx:hr>{Math.Round(pt.HeartRate)}</gpxtpx:hr>");
                }
                sb.AppendLine("          </gpxtpx:TrackPointExtension>");
                sb.AppendLine("        </extensions>");
                sb.AppendLine("      </trkpt>");
            }

            sb.AppendLine("    </trkseg>");
            sb.AppendLine("  </trk>");
            sb.AppendLine("</gpx>");

            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
        }
    }

    public static class JsonExporter
    {
        public static void ExportJson(string filePath, IReadOnlyList<TrackPoint> points, SessionSummary summary)
        {
            var data = new
            {
                sessionId = Path.GetFileNameWithoutExtension(filePath).Replace("HorizonCycling_", ""),
                startTime = summary.StartTime.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                endTime = summary.EndTime.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                summary = new
                {
                    totalDurationSec = summary.TotalDuration.TotalSeconds,
                    movingDurationSec = summary.MovingDuration.TotalSeconds,
                    cyclingDurationSec = summary.CyclingDuration.TotalSeconds,
                    distanceKm = Math.Round(summary.DistanceKm, 2),
                    elevationGainM = Math.Round(summary.ElevationGainMeters, 1),
                    avgSpeedKmh = Math.Round(summary.AvgSpeedKmh, 1),
                    maxSpeedKmh = Math.Round(summary.MaxSpeedKmh, 1),
                    avgPowerWatts = Math.Round(summary.AvgPowerWatts, 1),
                    maxPowerWatts = Math.Round(summary.MaxPowerWatts, 0),
                    normalizedPowerWatts = Math.Round(summary.NormalizedPowerWatts, 0),
                    ftp = Math.Round(summary.Ftp, 0),
                    intensityFactor = Math.Round(summary.IntensityFactor, 2),
                    tss = Math.Round(summary.Tss, 1),
                    avgCadence = Math.Round(summary.AvgCadence, 0),
                    avgHeartRate = Math.Round(summary.AvgHeartRate, 0),
                    maxHeartRate = Math.Round(summary.MaxHeartRate, 0),
                    caloriesKcal = Math.Round(summary.CaloriesKcal, 0),
                    cyclingAvgPowerWatts = Math.Round(summary.CyclingAvgPowerWatts, 1),
                    cyclingNormalizedPowerWatts = Math.Round(summary.CyclingNormalizedPowerWatts, 0),
                    cyclingIntensityFactor = Math.Round(summary.CyclingIntensityFactor, 2),
                    cyclingTss = Math.Round(summary.CyclingTss, 1),
                    cyclingCaloriesKcal = Math.Round(summary.CyclingCaloriesKcal, 0),
                    legacyAvgPowerWatts = Math.Round(summary.LegacyAvgPowerWatts, 1),
                    legacyNormalizedPowerWatts = Math.Round(summary.LegacyNormalizedPowerWatts, 0),
                    legacyIntensityFactor = Math.Round(summary.LegacyIntensityFactor, 2),
                    legacyTss = Math.Round(summary.LegacyTss, 1),
                    legacyCaloriesKcal = Math.Round(summary.LegacyCaloriesKcal, 0)
                },
                workout = summary.Workout == null ? null : new
                {
                    title = summary.Workout.Title,
                    ftp = Math.Round(summary.Workout.Ftp, 0),
                    plannedDurationSec = summary.Workout.PlannedDurationSec,
                    actualDurationSec = summary.Workout.ActualDurationSec,
                    completed = summary.Workout.Completed,
                    complianceTimeInTargetPct = summary.Workout.ComplianceTimeInTargetPct,
                    segments = summary.Workout.Segments
                },
                races = (summary.Races == null || summary.Races.Count == 0) ? null : summary.Races.ConvertAll(r => new
                {
                    index = r.Index,
                    startElapsedSec = r.StartElapsedSec,
                    endElapsedSec = r.EndElapsedSec,
                    durationSec = r.DurationSec,
                    startDistanceKm = r.StartDistanceKm,
                    endDistanceKm = r.EndDistanceKm,
                    distanceKm = r.DistanceKm,
                    elevationGainM = r.ElevationGainM,
                    avgSpeedKmh = r.AvgSpeedKmh,
                    maxSpeedKmh = r.MaxSpeedKmh,
                    avgPowerWatts = r.AvgPowerWatts,
                    maxPowerWatts = r.MaxPowerWatts,
                    avgHeartRate = r.AvgHeartRate,
                    bestPosition = r.BestPosition,
                    finishPosition = r.FinishPosition,
                    maxLapNumber = r.MaxLapNumber,
                    maxRaceTimeSec = r.MaxRaceTimeSec
                }),
                points = points
            };

            var options = new JsonSerializerOptions
            {
                WriteIndented = false,
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
            };

            string json = JsonSerializer.Serialize(data, options);
            File.WriteAllText(filePath, json, Encoding.UTF8);
        }
    }
}
