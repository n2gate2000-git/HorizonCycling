using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace HorizonCyclingBridge.Telemetry
{
    public class SessionHistoryItem
    {
        public string SessionId { get; set; } = "";
        public string FileName { get; set; } = "";
        public string StartTime { get; set; } = "";
        public string EndTime { get; set; } = "";
        public double MovingDurationSec { get; set; }
        public double CyclingDurationSec { get; set; }
        public double TotalDurationSec { get; set; }
        public double DistanceKm { get; set; }
        public double ElevationGainM { get; set; }
        public double AvgSpeedKmh { get; set; }
        public double MaxSpeedKmh { get; set; }
        public double AvgPowerWatts { get; set; }
        public double MaxPowerWatts { get; set; }
        public double NormalizedPowerWatts { get; set; }
        public double Ftp { get; set; } = 200.0;
        public double IntensityFactor { get; set; } = 0.0;
        public double Tss { get; set; } = 0.0;
        public double AvgCadence { get; set; }
        public double AvgHeartRate { get; set; }
        public double MaxHeartRate { get; set; }
        public double CaloriesKcal { get; set; }
        public string GpxFileName { get; set; } = "";
        public string WorkoutTitle { get; set; } = "";
        public bool WorkoutCompleted { get; set; }
        public double WorkoutCompliancePct { get; set; }
        public int RaceCount { get; set; }
        public double RaceDurationSec { get; set; }
        public double RaceDistanceKm { get; set; }
    }

    public static class SessionHistoryManager
    {
        /// <summary>
        /// 保存されたセッション履歴の一覧を取得します（最新順）
        /// cyclingOnlyMetrics が指定されている場合、points 配列が存在するログに対して指定モードで消費カロリー・NP・IF・TSSを再計算します。
        /// </summary>
        public static List<SessionHistoryItem> GetHistoryList(
            string activitiesDirectory,
            bool? cyclingOnlyMetrics = null,
            double riderWeightKg = 70.0,
            double defaultFtp = 200.0,
            int maxHeartRate = 190,
            int restingHeartRate = 60)
        {
            var list = new List<SessionHistoryItem>();
            if (!Directory.Exists(activitiesDirectory))
            {
                return list;
            }

            var jsonFiles = Directory.GetFiles(activitiesDirectory, "HorizonCycling_*.json");

            foreach (var filePath in jsonFiles)
            {
                try
                {
                    string json = File.ReadAllText(filePath);
                    using var doc = JsonDocument.Parse(json);
                    var root = doc.RootElement;

                    var item = new SessionHistoryItem
                    {
                        FileName = Path.GetFileName(filePath),
                        GpxFileName = Path.ChangeExtension(Path.GetFileName(filePath), ".gpx")
                    };

                    if (root.TryGetProperty("sessionId", out var sid)) item.SessionId = sid.GetString() ?? "";
                    if (root.TryGetProperty("startTime", out var st)) item.StartTime = st.GetString() ?? "";
                    if (root.TryGetProperty("endTime", out var et)) item.EndTime = et.GetString() ?? "";

                    if (root.TryGetProperty("workout", out var wk) && wk.ValueKind == JsonValueKind.Object)
                    {
                        if (wk.TryGetProperty("title", out var wt)) item.WorkoutTitle = wt.GetString() ?? "";
                        if (wk.TryGetProperty("completed", out var wc) && (wc.ValueKind == JsonValueKind.True || wc.ValueKind == JsonValueKind.False)) item.WorkoutCompleted = wc.GetBoolean();
                        if (wk.TryGetProperty("complianceTimeInTargetPct", out var wp) && wp.ValueKind == JsonValueKind.Number) item.WorkoutCompliancePct = wp.GetDouble();
                    }

                    if (root.TryGetProperty("races", out var races) && races.ValueKind == JsonValueKind.Array)
                    {
                        double totalRaceDur = 0.0;
                        double totalRaceDist = 0.0;
                        int raceCount = 0;
                        foreach (var race in races.EnumerateArray())
                        {
                            if (race.ValueKind != JsonValueKind.Object) continue;
                            raceCount++;
                            if (race.TryGetProperty("durationSec", out var rd) && rd.ValueKind == JsonValueKind.Number) totalRaceDur += rd.GetDouble();
                            if (race.TryGetProperty("distanceKm", out var rkm) && rkm.ValueKind == JsonValueKind.Number) totalRaceDist += rkm.GetDouble();
                        }
                        item.RaceCount = raceCount;
                        item.RaceDurationSec = Math.Round(totalRaceDur, 1);
                        item.RaceDistanceKm = Math.Round(totalRaceDist, 2);
                    }

                    bool hasCyclingSummary = false;
                    bool hasLegacySummary = false;
                    bool hasCyclingDuration = false;

                    if (root.TryGetProperty("summary", out var sum))
                    {
                        if (sum.TryGetProperty("movingDurationSec", out var md)) item.MovingDurationSec = md.GetDouble();
                        if (sum.TryGetProperty("cyclingDurationSec", out var cd))
                        {
                            item.CyclingDurationSec = cd.GetDouble();
                            hasCyclingDuration = true;
                        }
                        if (sum.TryGetProperty("totalDurationSec", out var td)) item.TotalDurationSec = td.GetDouble();
                        if (sum.TryGetProperty("distanceKm", out var d)) item.DistanceKm = d.GetDouble();
                        if (sum.TryGetProperty("elevationGainM", out var eg)) item.ElevationGainM = eg.GetDouble();
                        if (sum.TryGetProperty("avgSpeedKmh", out var spd)) item.AvgSpeedKmh = spd.GetDouble();
                        if (sum.TryGetProperty("maxSpeedKmh", out var mspd)) item.MaxSpeedKmh = mspd.GetDouble();
                        if (sum.TryGetProperty("avgPowerWatts", out var pwr)) item.AvgPowerWatts = pwr.GetDouble();
                        if (sum.TryGetProperty("maxPowerWatts", out var mpwr)) item.MaxPowerWatts = mpwr.GetDouble();
                        if (sum.TryGetProperty("normalizedPowerWatts", out var np)) item.NormalizedPowerWatts = np.GetDouble();
                        if (sum.TryGetProperty("ftp", out var ftpVal)) item.Ftp = ftpVal.GetDouble();
                        if (sum.TryGetProperty("intensityFactor", out var ifVal)) item.IntensityFactor = ifVal.GetDouble();
                        if (sum.TryGetProperty("tss", out var tssVal)) item.Tss = tssVal.GetDouble();
                        if (sum.TryGetProperty("avgCadence", out var cad)) item.AvgCadence = cad.GetDouble();
                        if (sum.TryGetProperty("avgHeartRate", out var ahr)) item.AvgHeartRate = ahr.GetDouble();
                        if (sum.TryGetProperty("maxHeartRate", out var mhr)) item.MaxHeartRate = mhr.GetDouble();
                        if (sum.TryGetProperty("caloriesKcal", out var cal)) item.CaloriesKcal = cal.GetDouble();

                        if (sum.TryGetProperty("cyclingCaloriesKcal", out var cycCal) &&
                            sum.TryGetProperty("cyclingTss", out var cycTss))
                        {
                            hasCyclingSummary = true;
                            if (cyclingOnlyMetrics == true)
                            {
                                if (sum.TryGetProperty("cyclingAvgPowerWatts", out var cpwr)) item.AvgPowerWatts = cpwr.GetDouble();
                                if (sum.TryGetProperty("cyclingNormalizedPowerWatts", out var cnp)) item.NormalizedPowerWatts = cnp.GetDouble();
                                if (sum.TryGetProperty("cyclingIntensityFactor", out var cif)) item.IntensityFactor = cif.GetDouble();
                                item.Tss = cycTss.GetDouble();
                                item.CaloriesKcal = cycCal.GetDouble();
                            }
                        }

                        if (sum.TryGetProperty("legacyCaloriesKcal", out var legCal) &&
                            sum.TryGetProperty("legacyTss", out var legTss))
                        {
                            hasLegacySummary = true;
                            if (cyclingOnlyMetrics == false)
                            {
                                if (sum.TryGetProperty("legacyAvgPowerWatts", out var lpwr)) item.AvgPowerWatts = lpwr.GetDouble();
                                if (sum.TryGetProperty("legacyNormalizedPowerWatts", out var lnp)) item.NormalizedPowerWatts = lnp.GetDouble();
                                if (sum.TryGetProperty("legacyIntensityFactor", out var lif)) item.IntensityFactor = lif.GetDouble();
                                item.Tss = legTss.GetDouble();
                                item.CaloriesKcal = legCal.GetDouble();
                            }
                        }

                        // 過去のログ（tssが未保存）への自動フォールバック計算
                        if (!hasCyclingDuration && item.Tss == 0 && item.MovingDurationSec > 0)
                        {
                            double normPower = item.NormalizedPowerWatts > 0 ? item.NormalizedPowerWatts : item.AvgPowerWatts;
                            double ftp = item.Ftp > 0 ? item.Ftp : (defaultFtp > 0 ? defaultFtp : 200.0);
                            if (normPower > 0 && ftp > 0)
                            {
                                item.IntensityFactor = Math.Round(normPower / ftp, 2);
                                item.Tss = Math.Round((item.MovingDurationSec * Math.Pow(normPower, 2)) / (Math.Pow(ftp, 2) * 3600.0) * 100.0, 1);
                            }
                        }
                    }

                    // summary に該当モードの保存値が存在しない場合のみ points 配列から再計算を実行
                    // （保存値が存在する場合は走行プロファイルのリアルタイム積算値と100%一致させるため summary を優先）
                    bool needsPointRecalc = false;
                    if (cyclingOnlyMetrics.HasValue)
                    {
                        if (cyclingOnlyMetrics.Value)
                        {
                            needsPointRecalc = !hasCyclingSummary && !hasCyclingDuration;
                        }
                        else
                        {
                            needsPointRecalc = !hasLegacySummary && hasCyclingDuration;
                        }
                    }

                    if (needsPointRecalc &&
                        root.TryGetProperty("points", out var pts) &&
                        pts.ValueKind == JsonValueKind.Array &&
                        pts.GetArrayLength() > 0)
                    {
                        RecalculateMetricsFromPoints(
                            item,
                            pts,
                            cyclingOnlyMetrics!.Value,
                            riderWeightKg,
                            defaultFtp,
                            maxHeartRate,
                            restingHeartRate);
                    }

                    list.Add(item);
                }
                catch
                {
                    // 破損したファイルがあってもスキップ
                }
            }

            // 新しい順（ファイル名または開始日時の降順）にソート
            return list.OrderByDescending(x => x.StartTime).ThenByDescending(x => x.FileName).ToList();
        }

        private static void RecalculateMetricsFromPoints(
            SessionHistoryItem item,
            JsonElement pts,
            bool cyclingOnly,
            double riderWeightKg,
            double defaultFtp,
            int maxHeartRate,
            int restingHeartRate)
        {
            int count = pts.GetArrayLength();
            if (count <= 0) return;

            double[] powers = new double[count];
            double[] cadences = new double[count];
            double[] heartRates = new double[count];
            double[] speeds = new double[count];
            double[] dts = new double[count];

            DateTime? prevTime = null;
            double totalRawDt = 0.0;

            int idx = 0;
            foreach (var pt in pts.EnumerateArray())
            {
                double power = GetDoubleProp(pt, "Power", "power");
                double cadence = GetDoubleProp(pt, "Cadence", "cadence");
                double hr = GetDoubleProp(pt, "HeartRate", "heartRate");
                double speed = GetDoubleProp(pt, "SpeedKmh", "speedKmh");
                bool isTeleport = GetBoolProp(pt, "IsTeleport", "isTeleport");

                double dt = 1.0;
                DateTime? curTime = GetDateTimeProp(pt, "Timestamp", "timestamp");
                if (idx > 0 && curTime.HasValue && prevTime.HasValue && !isTeleport)
                {
                    double diff = (curTime.Value - prevTime.Value).TotalSeconds;
                    if (diff > 0.0 && diff <= 5.0)
                    {
                        dt = diff;
                    }
                }
                prevTime = curTime;

                powers[idx] = power;
                cadences[idx] = cadence;
                heartRates[idx] = hr;
                speeds[idx] = speed;
                dts[idx] = dt;
                totalRawDt += dt;
                idx++;
            }

            double dtScale = 1.0;
            if (totalRawDt > 0.0 && item.MovingDurationSec > 0.0)
            {
                dtScale = item.MovingDurationSec / totalRawDt;
            }

            double safeWeight = riderWeightKg > 0 ? riderWeightKg : 70.0;
            double ftp = item.Ftp > 0 ? item.Ftp : (defaultFtp > 0 ? defaultFtp : 200.0);
            item.Ftp = ftp;

            if (cyclingOnly)
            {
                double cyclingSec = 0.0;
                double sumPower = 0.0;
                int cyclingCount = 0;
                double calories = 0.0;
                double hrTss = 0.0;

                List<double> rolling30s = new List<double>();
                double sumFourthPower = 0.0;
                int rollingCount = 0;

                for (int i = 0; i < count; i++)
                {
                    double p = powers[i];
                    double c = cadences[i];
                    double h = heartRates[i];
                    double s = speeds[i];
                    double dt = dts[i] * dtScale;

                    if (SessionManager.IsCyclingActive(p, c, h))
                    {
                        cyclingSec += dt;
                        sumPower += p;
                        cyclingCount++;

                        calories += SessionManager.CalculateStepCaloriesKcal(
                            dt, p, c, h, s, safeWeight, cyclingOnlyMetrics: true, maxHeartRate, restingHeartRate);

                        if (p <= 0.0 && h > 0.0)
                        {
                            hrTss += SessionManager.CalculateStepHrTss(dt, h, maxHeartRate, restingHeartRate);
                        }

                        rolling30s.Add(p);
                        if (rolling30s.Count > 30) rolling30s.RemoveAt(0);
                        if (rolling30s.Count >= 10)
                        {
                            double avg = 0.0;
                            for (int r = 0; r < rolling30s.Count; r++) avg += rolling30s[r];
                            avg /= rolling30s.Count;
                            sumFourthPower += Math.Pow(avg, 4);
                            rollingCount++;
                        }
                    }
                }

                item.CyclingDurationSec = Math.Round(cyclingSec, 1);
                item.AvgPowerWatts = cyclingCount > 0 ? Math.Round(sumPower / cyclingCount, 1) : 0.0;
                double npExact = rollingCount > 0
                    ? Math.Round(Math.Pow(sumFourthPower / rollingCount, 0.25), 1)
                    : item.AvgPowerWatts;
                item.NormalizedPowerWatts = Math.Round(npExact, 0);

                if (npExact > 0 && ftp > 0)
                {
                    item.IntensityFactor = Math.Round(npExact / ftp, 2);
                    double powerTss = cyclingSec > 0
                        ? (cyclingSec * Math.Pow(npExact, 2)) / (Math.Pow(ftp, 2) * 3600.0) * 100.0
                        : 0.0;
                    item.Tss = Math.Round(powerTss + hrTss, 1);
                }
                else
                {
                    item.IntensityFactor = 0.0;
                    item.Tss = Math.Round(hrTss, 1);
                }

                item.CaloriesKcal = Math.Round(calories, 0);
            }
            else
            {
                double movingSec = item.MovingDurationSec > 0 ? item.MovingDurationSec : totalRawDt;
                double sumPower = 0.0;
                double calories = 0.0;

                List<double> rolling30s = new List<double>();
                double sumFourthPower = 0.0;
                int rollingCount = 0;

                for (int i = 0; i < count; i++)
                {
                    double p = powers[i];
                    double c = cadences[i];
                    double h = heartRates[i];
                    double s = speeds[i];
                    double dt = dts[i] * dtScale;

                    sumPower += p;
                    calories += SessionManager.CalculateStepCaloriesKcal(
                        dt, p, c, h, s, safeWeight, cyclingOnlyMetrics: false, maxHeartRate, restingHeartRate);

                    rolling30s.Add(p);
                    if (rolling30s.Count > 30) rolling30s.RemoveAt(0);
                    if (rolling30s.Count >= 10)
                    {
                        double avg = 0.0;
                        for (int r = 0; r < rolling30s.Count; r++) avg += rolling30s[r];
                        avg /= rolling30s.Count;
                        sumFourthPower += Math.Pow(avg, 4);
                        rollingCount++;
                    }
                }

                item.AvgPowerWatts = Math.Round(sumPower / count, 1);
                double npExact = rollingCount > 0
                    ? Math.Round(Math.Pow(sumFourthPower / rollingCount, 0.25), 1)
                    : item.AvgPowerWatts;
                item.NormalizedPowerWatts = Math.Round(npExact, 0);

                if (npExact > 0 && ftp > 0 && movingSec > 0)
                {
                    item.IntensityFactor = Math.Round(npExact / ftp, 2);
                    item.Tss = Math.Round((movingSec * Math.Pow(npExact, 2)) / (Math.Pow(ftp, 2) * 3600.0) * 100.0, 1);
                }
                else
                {
                    item.IntensityFactor = 0.0;
                    item.Tss = 0.0;
                }

                if (calories > 0.0)
                {
                    item.CaloriesKcal = Math.Round(calories, 0);
                }
                else
                {
                    double workKj = (item.AvgPowerWatts * movingSec) / 1000.0;
                    item.CaloriesKcal = Math.Round(workKj * 1.0 + (safeWeight * (movingSec / 3600.0)), 0);
                }
            }
        }

        private static double GetDoubleProp(JsonElement el, string prop1, string prop2)
        {
            if (el.TryGetProperty(prop1, out var v1) && v1.ValueKind == JsonValueKind.Number) return v1.GetDouble();
            if (el.TryGetProperty(prop2, out var v2) && v2.ValueKind == JsonValueKind.Number) return v2.GetDouble();
            return 0.0;
        }

        private static bool GetBoolProp(JsonElement el, string prop1, string prop2)
        {
            if (el.TryGetProperty(prop1, out var v1) && (v1.ValueKind == JsonValueKind.True || v1.ValueKind == JsonValueKind.False)) return v1.GetBoolean();
            if (el.TryGetProperty(prop2, out var v2) && (v2.ValueKind == JsonValueKind.True || v2.ValueKind == JsonValueKind.False)) return v2.GetBoolean();
            return false;
        }

        private static DateTime? GetDateTimeProp(JsonElement el, string prop1, string prop2)
        {
            string? s = null;
            if (el.TryGetProperty(prop1, out var v1) && v1.ValueKind == JsonValueKind.String) s = v1.GetString();
            else if (el.TryGetProperty(prop2, out var v2) && v2.ValueKind == JsonValueKind.String) s = v2.GetString();
            if (!string.IsNullOrEmpty(s) && DateTime.TryParse(s, null, System.Globalization.DateTimeStyles.RoundtripKind, out var dt))
            {
                return dt;
            }
            return null;
        }

        /// <summary>
        /// 特定のセッション詳細（座標点・全サマリー）のJSON文字列を取得します
        /// </summary>
        public static string? GetHistoryDetailJson(string activitiesDirectory, string fileName)
        {
            string cleanName = Path.GetFileName(fileName); // ディレクトリトラバーサル防止
            string filePath = Path.Combine(activitiesDirectory, cleanName);
            if (File.Exists(filePath))
            {
                return File.ReadAllText(filePath);
            }
            return null;
        }

        /// <summary>
        /// セッション履歴（JSON および GPX）を削除します
        /// </summary>
        public static bool DeleteHistory(string activitiesDirectory, string fileName)
        {
            string cleanName = Path.GetFileName(fileName);
            string jsonPath = Path.Combine(activitiesDirectory, cleanName);
            string gpxPath = Path.Combine(activitiesDirectory, Path.ChangeExtension(cleanName, ".gpx"));

            bool deleted = false;
            if (File.Exists(jsonPath))
            {
                File.Delete(jsonPath);
                deleted = true;
            }
            if (File.Exists(gpxPath))
            {
                File.Delete(gpxPath);
                deleted = true;
            }
            return deleted;
        }
    }
}
