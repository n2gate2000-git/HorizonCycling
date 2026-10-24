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
        public string SavedFilePath { get; set; } = "";
        public string SavedJsonPath { get; set; } = "";
    }

    public class SessionManager
    {
        private readonly List<TrackPoint> _trackPoints = new List<TrackPoint>();
        private readonly object _lock = new object();
        private DateTime _sessionStartTime;
        private DateTime _lastRecordTime;
        private double _movingSeconds = 0.0;
        private double _accumulatedCaloriesKcal = 0.0;
        private bool _isManuallyPaused = false;
        private bool _isCurrentlyMoving = false;

        // リアルタイム NP / TSS 算出用
        private readonly List<double> _rolling30s = new List<double>();
        private double _rollingSum = 0.0;
        private double _sumFourthPower = 0.0;
        private int _rollingCount = 0;
        private double _sumPower = 0.0;
        private int _powerCount = 0;

        /// <summary>
        /// 現在セッションのリアルタイム累積消費カロリー (kcal)
        /// </summary>
        public double CurrentCaloriesKcal
        {
            get
            {
                lock (_lock) return Math.Round(_accumulatedCaloriesKcal, 1);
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
                    if (_rollingCount > 0)
                    {
                        return Math.Round(Math.Pow(_sumFourthPower / _rollingCount, 0.25), 1);
                    }
                    return _powerCount > 0 ? Math.Round(_sumPower / _powerCount, 1) : 0.0;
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
                if (ftp <= 0 || _movingSeconds <= 0) return 0.0;
                double np = CurrentNormalizedPowerWatts;
                if (np <= 0) return 0.0;
                double tss = (_movingSeconds * Math.Pow(np, 2)) / (Math.Pow(ftp, 2) * 3600.0) * 100.0;
                return Math.Round(tss, 1);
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

        public void Start()
        {
            lock (_lock)
            {
                _trackPoints.Clear();
                _sessionStartTime = DateTime.UtcNow;
                _movingSeconds = 0.0;
                _accumulatedCaloriesKcal = 0.0;
                _lastRecordTime = DateTime.MinValue;
                _isManuallyPaused = false;
                _isCurrentlyMoving = false;

                _rolling30s.Clear();
                _rollingSum = 0.0;
                _sumFourthPower = 0.0;
                _rollingCount = 0;
                _sumPower = 0.0;
                _powerCount = 0;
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
        /// 走行状態の更新および移動時間・消費カロリーの積算
        /// </summary>
        public void UpdateMovingState(bool isMoving, double deltaSeconds, double powerWatts = 0.0, double speedKmh = 0.0, double riderWeightKg = 70.0)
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

                    // 体重連動カロリー計算 (kcal)
                    double safeWeight = riderWeightKg > 0 ? riderWeightKg : 70.0;
                    double deltaHours = deltaSeconds / 3600.0;

                    if (powerWatts > 0)
                    {
                        // パワー(W)ベース計算:
                        // 機械的仕事量 Work(kJ) = Power(W) * deltaSeconds / 1000
                        // 人間の運動効率約24% (1 kcal ≈ 4.184 kJ) により Work(kJ) * 1.0 kcal
                        // 加えて体重に応じた安静時代謝(1.0 METs * weight * time)を加算
                        double workKj = (powerWatts * deltaSeconds) / 1000.0;
                        _accumulatedCaloriesKcal += (workKj * 1.0) + (safeWeight * deltaHours);
                    }
                    else if (speedKmh >= 2.0)
                    {
                        // パワーゼロ時の走行METs推定（下り坂・惰性走行）
                        double mets = speedKmh < 15.0 ? 4.0 : (speedKmh < 22.0 ? 6.0 : (speedKmh < 28.0 ? 8.0 : 10.0));
                        _accumulatedCaloriesKcal += mets * safeWeight * deltaHours * 1.05;
                    }
                }
            }
        }

        /// <summary>
        /// 互換用オーバーロード
        /// </summary>
        public void UpdateMovingState(bool isMoving, double deltaSeconds)
        {
            UpdateMovingState(isMoving, deltaSeconds, 0.0, 0.0, 70.0);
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
                    IsTeleport = isTeleport
                });

                // リアルタイム NP / TSS 算出用のローリング値更新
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
            }
        }

        /// <summary>
        /// トラックポイントを記録（初回スタート地点、または移動中に1秒間隔で記録）
        /// </summary>
        public void AddTrackPoint(double lat, double lon, double ele, double speedKmh, double targetSpeedKmh, double power, double cadence, double heartRate, double grade, double distKm)
        {
            AddTrackPoint(lat, lon, 0, 0, ele, speedKmh, targetSpeedKmh, power, cadence, heartRate, grade, distKm);
        }

        public SessionSummary StopAndExport(string outputDirectory, double totalDistanceKm, double elevationGainM, double riderWeightKg = 70.0, double ftp = 200.0)
        {
            lock (_lock)
            {
                DateTime endTime = DateTime.UtcNow;
                var summary = new SessionSummary
                {
                    StartTime = _sessionStartTime != DateTime.MinValue ? _sessionStartTime : endTime,
                    EndTime = endTime,
                    TotalDuration = _sessionStartTime != DateTime.MinValue ? (endTime - _sessionStartTime) : TimeSpan.Zero,
                    MovingDuration = TimeSpan.FromSeconds(_movingSeconds),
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
                    double sumPower = 0;
                    double maxPower = 0;
                    double maxSpeed = 0;
                    double sumCadence = 0;
                    int cadenceCount = 0;
                    double sumHeartRate = 0;
                    int hrCount = 0;
                    double maxHeartRate = 0;

                    // NP (Normalized Power) 計算用 (30s ローリング平均の4乗平均の4乗根)
                    List<double> rolling30s = new List<double>();
                    double sumFourthPower = 0;
                    int rollingCount = 0;

                    for (int i = 0; i < _trackPoints.Count; i++)
                    {
                        var pt = _trackPoints[i];
                        sumPower += pt.Power;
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
                            if (pt.HeartRate > maxHeartRate) maxHeartRate = pt.HeartRate;
                        }

                        // 30秒ローリング平均
                        rolling30s.Add(pt.Power);
                        if (rolling30s.Count > 30) rolling30s.RemoveAt(0);

                        if (rolling30s.Count >= 10)
                        {
                            double rollAvg = 0;
                            for (int r = 0; r < rolling30s.Count; r++) rollAvg += rolling30s[r];
                            rollAvg /= rolling30s.Count;
                            sumFourthPower += Math.Pow(rollAvg, 4);
                            rollingCount++;
                        }
                    }

                    summary.AvgPowerWatts = sumPower / _trackPoints.Count;
                    summary.MaxPowerWatts = maxPower;
                    summary.MaxSpeedKmh = maxSpeed;
                    summary.AvgCadence = cadenceCount > 0 ? (sumCadence / cadenceCount) : 0;
                    summary.AvgHeartRate = hrCount > 0 ? (sumHeartRate / hrCount) : 0;
                    summary.MaxHeartRate = maxHeartRate;
                    summary.AvgSpeedKmh = summary.MovingDuration.TotalHours > 0 ? (totalDistanceKm / summary.MovingDuration.TotalHours) : 0;

                    if (rollingCount > 0)
                    {
                        summary.NormalizedPowerWatts = Math.Round(Math.Pow(sumFourthPower / rollingCount, 0.25));
                    }
                    else
                    {
                        summary.NormalizedPowerWatts = Math.Round(summary.AvgPowerWatts);
                    }

                    // FTP, IF, TSS 算出
                    summary.Ftp = ftp > 0 ? ftp : 200.0;
                    if (summary.NormalizedPowerWatts > 0 && summary.Ftp > 0)
                    {
                        summary.IntensityFactor = Math.Round(summary.NormalizedPowerWatts / summary.Ftp, 2);
                        if (summary.MovingDuration.TotalSeconds > 0)
                        {
                            summary.Tss = Math.Round((summary.MovingDuration.TotalSeconds * Math.Pow(summary.NormalizedPowerWatts, 2)) / (Math.Pow(summary.Ftp, 2) * 3600.0) * 100.0, 1);
                        }
                    }

                    // 体重連動カロリー計算: リアルタイム積算値がある場合はそれを採用、なければ仕事量＋体重安静代謝から算出
                    double safeWeight = riderWeightKg > 0 ? riderWeightKg : 70.0;
                    if (_accumulatedCaloriesKcal > 0)
                    {
                        summary.CaloriesKcal = Math.Round(_accumulatedCaloriesKcal, 0);
                    }
                    else
                    {
                        double workKj = (summary.AvgPowerWatts * summary.MovingDuration.TotalSeconds) / 1000.0;
                        summary.CaloriesKcal = Math.Round(workKj * 1.0 + (safeWeight * summary.MovingDuration.TotalHours), 0);
                    }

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
                    caloriesKcal = Math.Round(summary.CaloriesKcal, 0)
                },
                points = points
            };

            var options = new JsonSerializerOptions
            {
                WriteIndented = false
            };

            string json = JsonSerializer.Serialize(data, options);
            File.WriteAllText(filePath, json, Encoding.UTF8);
        }
    }
}
