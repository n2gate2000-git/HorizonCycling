using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using HorizonCyclingBridge.Controller;
using HorizonCyclingBridge.Telemetry;
using HorizonCyclingBridge.Trainer;
using HorizonCyclingBridge.Workout;

namespace HorizonCyclingBridge.Core
{
    public class BridgeStateSnapshot
    {
        // システム状態
        public string ModeName { get; set; } = "SIMULATION MODE";
        public int Mode { get; set; } = 2; // 1: Arcade, 2: Simulation
        public string BleStatus { get; set; } = "Disconnected";
        public string ConnectedDeviceName { get; set; } = "None";
        public bool IsBleConnected { get; set; } = false;

        // 心拍計ステータス
        public bool IsHrConnected { get; set; } = false;
        public string HrStatus { get; set; } = "Disconnected";
        public string ConnectedHrDeviceName { get; set; } = "None";

        // セカンダリ ケイデンス / パワーメーター (Magene PES-P505 等) ステータス
        public bool IsCadenceConnected { get; set; } = false;
        public string CadenceStatus { get; set; } = "Disconnected";
        public string ConnectedCadenceDeviceName { get; set; } = "None";

        // OpenBikeControl コントローラーステータス
        public bool IsControllerConnected { get; set; } = false;
        public string ControllerStatus { get; set; } = "Disconnected";
        public string ConnectedControllerDeviceName { get; set; } = "None";

        public bool IsVJoyActive { get; set; } = false;
        public bool IsTelemetryActive { get; set; } = false;
        public bool PedalBrakeEnabled { get; set; } = true;
        public double Difficulty { get; set; } = 0.5;
        public double Ftp { get; set; } = 200.0;
        public double RiderWeightKg { get; set; } = 70.0;
        public bool FreerideOverlayEnabled { get; set; } = false;
        public bool AutoSwitchProfileOnWorkout { get; set; } = false;
        public bool WorkoutUseTargetPowerForThrottle { get; set; } = false;
        public bool CyclingOnlyMetricsEnabled { get; set; } = true;

        // リアルタイムメトリクス
        public double Power { get; set; } = 0.0;
        public double Wkg { get; set; } = 0.0;
        public double CaloriesKcal { get; set; } = 0.0;
        public double Cadence { get; set; } = 0.0;
        public double HeartRate { get; set; } = 0.0;
        public double TargetSpeedKmh { get; set; } = 0.0;
        public double CarSpeedKmh { get; set; } = 0.0;
        public double RawGrade { get; set; } = 0.0;
        public double SentGrade { get; set; } = 0.0;
        public double Throttle { get; set; } = 0.0;
        public double Brake { get; set; } = 0.0;
        public byte Gear { get; set; } = 1;
        public double Tss { get; set; } = 0.0;
        public double IntensityFactor { get; set; } = 0.0;
        public double NormalizedPowerWatts { get; set; } = 0.0;

        // 座標・標高・セッション
        public float PositionX { get; set; } = 0.0f;
        public float PositionY { get; set; } = 0.0f; // 標高
        public float PositionZ { get; set; } = 0.0f;
        public float Yaw { get; set; } = 0.0f;
        public double MapPixelX { get; set; } = 4096.0;
        public double MapPixelY { get; set; } = 4096.0;
        public double Latitude { get; set; } = 35.3606;
        public double Longitude { get; set; } = 138.7274;

        public double ElevationMeters { get; set; } = 0.0;
        public double ElevationGainMeters { get; set; } = 0.0;
        public double TotalDistanceKm { get; set; } = 0.0;

        public bool IsPositionValid { get; set; } = true;
        public bool IsTeleport { get; set; } = false;
        public string SessionState { get; set; } = "Stopped";
        public double ElapsedSeconds { get; set; } = 0.0;

        // ワークアウト状態
        public bool IsWorkoutActive { get; set; } = false;
        public WorkoutStateSnapshot? Workout { get; set; }
    }

    public class BleDeviceInfo
    {
        public ulong Address { get; set; }
        public string MacAddressHex => Address.ToString("X12");
        public string FormattedMac => string.Join(":", Enumerable.Range(0, 6).Select(i => (Address >> ((5 - i) * 8) & 0xFF).ToString("X2")));
        public string Name { get; set; } = "Unknown";
        public string TypeName { get; set; } = "Ftms"; // Ftms, CyclingPower, or Heart Rate Monitor
        public int SensorTypeInt { get; set; } = 1; // 1: Ftms, 2: CyclingPower, 3: HeartRate
        public string Category { get; set; } = "trainer"; // "trainer", "cadence", "heartrate", "controller" or "other"
        public bool IsPaired { get; set; } = false;
        public bool HasOpenBikeControl { get; set; } = false; // OpenBikeControl サービスUUIDをアドバタイズしているか
    }

    /// <summary>
    /// HorizonCycling の中核となるバックグラウンドブリッジサービス
    /// </summary>
    public class BridgeService : IDisposable
    {
        private readonly AppConfig _config;
        private readonly VJoyVehicleController _vjoy;
        private readonly ForzaUdpReceiver _udpReceiver;
        private readonly CoordinateEngine _coordEngine;
        private readonly ElevationTracker _elevationTracker;
        private readonly SessionManager _sessionManager;
        private readonly WorkoutLibraryManager _workoutLibrary;
        private readonly WorkoutEngine _workoutEngine;

        private FtmsClient? _ftmsClient;
        private CyclingPowerClient? _powerClient;
        private HeartRateClient? _heartRateClient;
        private CyclingPowerClient? _cadenceClient; // セカンダリ ケイデンス / パワーメーター (Magene PES-P505 等)
        private OpenBikeControlClient? _controllerClient; // OpenBikeControl コントローラー
        private readonly OpenBikeControlMapper _controllerMapper;
        private IPowerMappingStrategy _strategy;

        private double _currentPower = 0.0;
        private double _currentCadence = 0.0;
        private double _currentHeartRate = 0.0;
        private double _filteredGrade = 0.0;
        private double _trainerDifficulty = 0.5;
        private double _trainerSpeedKmh = 0.0;
        private double _lastSentGrade = 999.0;
        private uint _lastSentTimeMS = 0;
        private DateTime _lastSentTime = DateTime.MinValue;
        private const double EMA_ALPHA = 0.03;

        private double _lastThrottle = 0.0;
        private double _lastBrake = 0.0;
        private System.Threading.Timer? _idleTimer;

        private DateTime _lastPacketTime = DateTime.MinValue;
        private ForzaDataPacket? _lastPacket = null;
        private bool _isDisposed = false;
        private bool _isBleConnected = false;
        private string _bleStatus = "Disconnected";

        private bool _isHrConnected = false;
        private string _hrStatus = "Disconnected";
        private int _isHrConnecting = 0;
        private int _isBleScanningCount = 0;
        private DateTime _lastHrConnectAttemptUtc = DateTime.MinValue;

        public bool IsHeartRateConfigured => _config.HeartRateEnabled && (_config.HeartRateSourceMacAddress != 0 || !string.IsNullOrWhiteSpace(_config.HeartRateSourceName));

        private bool _isCadenceConnected = false;
        private string _cadenceStatus = "Disconnected";

        private bool _isControllerConnected = false;
        private string _controllerStatus = "Disconnected";
        private const double CONTROLLER_DIFFICULTY_STEP = 0.05; // コントローラーによる難易度 / ワークアウト強度の変更幅 (5%)
        private double _cadencePower = 0.0;
        private double _ftmsPower = 0.0;
        private double _cadenceSensorCadence = 0.0;
        private double _ftmsCadence = 0.0;
        private DateTime _lastLoopTime = DateTime.UtcNow;
        private long _lastWorkoutTimestamp = 0;
        private long _lastIdleHousekeepingTimestamp = 0;

        // メニュー画面・0,0,0ワープ対策用キャッシュ
        private bool _hasValidPosition = false;
        private bool _isLastPositionValid = false;
        private bool _lastIsTeleport = false;
        private float _lastValidPositionX = 0f;
        private float _lastValidPositionY = 0f;
        private float _lastValidPositionZ = 0f;
        private float _lastValidYaw = 0f;
        private double _lastValidPixelX = 4096.0;
        private double _lastValidPixelY = 4096.0;
        private double _lastValidLat = 35.3606;
        private double _lastValidLon = 138.7274;
        private bool _isNextPointTeleport = false;

        public event Action<BridgeStateSnapshot>? OnStateUpdated;
        public event Action<string>? OnLogMessage;
        public event Action<SessionSummary>? OnSessionSaved;
        public event Action<WorkoutStateSnapshot>? OnWorkoutStateUpdated;
        public event Action<string>? OnWorkoutMessage;
        public event Action<RampTestResult>? OnRampTestResult;

        public CoordinateEngine CoordinateEngine => _coordEngine;
        public ElevationTracker ElevationTracker => _elevationTracker;
        public SessionManager SessionManager => _sessionManager;
        public WorkoutLibraryManager WorkoutLibrary => _workoutLibrary;
        public WorkoutEngine WorkoutEngine => _workoutEngine;
        public AppConfig Config => _config;

        public BridgeService(AppConfig? config = null)
        {
            _config = config ?? ConfigManager.Load();
            _vjoy = new VJoyVehicleController(1);
            _vjoy.OnStatusMessage += msg => Log(msg);
            _controllerMapper = new OpenBikeControlMapper(_config.ControllerButtonMap);

            int port = 5000;
            _udpReceiver = new ForzaUdpReceiver(port);
            _udpReceiver.OnStatusMessage += msg => Log(msg);

            _coordEngine = new CoordinateEngine
            {
                WorldOriginX = _config.MapOriginX,
                WorldOriginZ = _config.MapOriginZ,
                WorldScale = _config.MapScale > 0 ? _config.MapScale : 0.263,
                InvertZ = _config.InvertZ
            };
            _elevationTracker = new ElevationTracker();
            _sessionManager = new SessionManager { CyclingOnlyMetricsEnabled = _config.CyclingOnlyMetricsEnabled };

            _workoutLibrary = new WorkoutLibraryManager(ftp: _config.Ftp);
            _workoutEngine = new WorkoutEngine();

            _workoutEngine.OnTargetPowerChanged += async (watts) =>
            {
                if (_isBleConnected && _ftmsClient != null && _ftmsClient.IsConnected)
                {
                    await _ftmsClient.SetTargetPowerAsync(watts);
                }
            };
            _workoutEngine.OnMessageAlert += (msg) =>
            {
                Log($"[WORKOUT] 💬 {msg}");
                OnWorkoutMessage?.Invoke(msg);
            };
            _workoutEngine.OnWorkoutCompleted += () =>
            {
                Log("[WORKOUT] 🎉 ワークアウト完了！お疲れ様でした！");
                _sessionManager.MarkWorkoutCompleted();
            };
            _workoutEngine.OnRampTestCompleted += (res) =>
            {
                Log($"[RAMP-TEST] 🎉 ランプテスト完了! 新測定FTP: {res.NewFtp}W (旧: {res.OldFtp}W, {res.FtpDelta:+#;-#;0}W), 1分最大平均: {res.Best1MinPower:F1}W");
                OnRampTestResult?.Invoke(res);
            };
            _workoutEngine.OnStateUpdated += (snap) =>
            {
                EnrichWorkoutSnapshot(snap);
                OnWorkoutStateUpdated?.Invoke(snap);
            };

            _trainerDifficulty = Math.Clamp(_config.TrainerDifficulty, 0.0, 1.0);
            
            int mode = (_config.DefaultMode == 1 || _config.DefaultMode == 2) ? _config.DefaultMode : 2;
            if (mode == 1)
            {
                _strategy = new ArcadeMappingStrategy(_config.Ftp);
            }
            else
            {
                _strategy = new SimulationMappingStrategy { RiderWeightKg = _config.RiderWeightKg };
            }
            _strategy.PedalBrakeEnabled = _config.PedalBrakeEnabled;

            // マップピン情報のロード試行
            string[] possiblePinPaths = {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "map", "fh6_japan_pins.json"),
                Path.Combine(Directory.GetCurrentDirectory(), "map", "fh6_japan_pins.json"),
                @"d:\develop\HorizonCycling\map\fh6_japan_pins.json"
            };
            foreach (var p in possiblePinPaths)
            {
                if (File.Exists(p))
                {
                    _coordEngine.LoadPins(p);
                    break;
                }
            }
        }

        /// <summary>
        /// マップ上の指定ピクセル位置に現在の自車位置を吸着（キャリブレーション）
        /// </summary>
        public void CalibrateMap(double targetPixelX, double targetPixelY)
        {
            if (_lastPacket == null)
            {
                Log("[MAP-WARN] テレメトリを受信していないため、キャリブレーションできません。ゲームを起動して車を走らせてください。");
                return;
            }

            _coordEngine.Calibrate(targetPixelX, targetPixelY, _lastPacket.PositionX, _lastPacket.PositionZ);
            _config.MapOriginX = _coordEngine.WorldOriginX;
            _config.MapOriginZ = _coordEngine.WorldOriginZ;
            ConfigManager.Save(_config);
            Log($"[MAP] キャリブレーション完了: 原点(X={_coordEngine.WorldOriginX:F1}, Z={_coordEngine.WorldOriginZ:F1}) -> 地図位置({targetPixelX:F0}, {targetPixelY:F0})");
        }

        /// <summary>
        /// マップの縮尺・反転設定の更新
        /// </summary>
        public void UpdateMapConfig(double scale, bool invertZ, double? originX = null, double? originZ = null)
        {
            if (scale > 0) _coordEngine.WorldScale = scale;
            _coordEngine.InvertZ = invertZ;
            if (originX.HasValue) _coordEngine.WorldOriginX = originX.Value;
            if (originZ.HasValue) _coordEngine.WorldOriginZ = originZ.Value;

            _config.MapScale = _coordEngine.WorldScale;
            _config.InvertZ = _coordEngine.InvertZ;
            _config.MapOriginX = _coordEngine.WorldOriginX;
            _config.MapOriginZ = _coordEngine.WorldOriginZ;
            ConfigManager.Save(_config);
            Log($"[MAP] マップ設定更新: 縮尺={_coordEngine.WorldScale:F2}, Z反転={invertZ}, 原点=({_coordEngine.WorldOriginX:F0}, {_coordEngine.WorldOriginZ:F0})");
        }

        public void SetMode(int mode)
        {
            if (mode == 1)
            {
                _strategy = new ArcadeMappingStrategy(_config.Ftp);
                Log("[MODE] Switched to ARCADE MODE.");
            }
            else
            {
                _strategy = new SimulationMappingStrategy { RiderWeightKg = _config.RiderWeightKg };
                Log("[MODE] Switched to SIMULATION MODE.");
            }
            _strategy.PedalBrakeEnabled = _config.PedalBrakeEnabled;

            _config.DefaultMode = mode;
            ConfigManager.Save(_config);
        }

        public void SetDifficulty(double difficulty)
        {
            _trainerDifficulty = Math.Clamp(difficulty, 0.0, 1.0);
            _config.TrainerDifficulty = _trainerDifficulty;
            ConfigManager.Save(_config);
            Log($"[CONFIG] Trainer Difficulty set to {_trainerDifficulty * 100:F0}%.");
        }

        public void SetPedalBrake(bool enabled)
        {
            _config.PedalBrakeEnabled = enabled;
            _strategy.PedalBrakeEnabled = enabled;
            ConfigManager.Save(_config);
            Log($"[CONFIG] Pedal Brake {(enabled ? "Enabled" : "Disabled")}.");
        }

        public void SetFtp(double ftp)
        {
            if (ftp <= 0) return;
            _config.Ftp = ftp;
            ConfigManager.Save(_config);

            _workoutLibrary.SetFtp(ftp);

            if (_strategy is ArcadeMappingStrategy arcade)
            {
                arcade.Ftp = ftp;
            }
            Log($"[CONFIG] Rider FTP set to {_config.Ftp:F0}W.");
        }

        public void SetRiderWeight(double weight)
        {
            if (weight < 30.0 || weight > 250.0) return;
            _config.RiderWeightKg = Math.Round(weight, 1);
            ConfigManager.Save(_config);
            if (_strategy is SimulationMappingStrategy sim)
            {
                sim.RiderWeightKg = _config.RiderWeightKg;
            }
            Log($"[CONFIG] Rider Weight set to {_config.RiderWeightKg:F1}kg (Power-to-weight and physics updated).");
            PushCurrentSnapshot();
        }

        public void SetMaxHeartRate(int maxHr)
        {
            if (maxHr < 60 || maxHr > 250) return;
            _config.MaxHeartRate = maxHr;
            ConfigManager.Save(_config);
            Log($"[CONFIG] Rider Max HR set to {_config.MaxHeartRate} bpm.");
        }

        public void SetRestingHeartRate(int restingHr)
        {
            if (restingHr < 30 || restingHr > 120) return;
            _config.RestingHeartRate = restingHr;
            ConfigManager.Save(_config);
            Log($"[CONFIG] Rider Resting HR set to {_config.RestingHeartRate} bpm.");
        }

        public void SetProfileRecentDistance(int distanceM)
        {
            int clamped = Math.Clamp(distanceM, 100, 1000);
            clamped = (int)Math.Round(clamped / 100.0) * 100;
            _config.ProfileRecentDistanceM = clamped;
            ConfigManager.Save(_config);
            Log($"[CONFIG] Profile recent distance set to {clamped}m.");
        }

        public void SetFreerideOverlay(bool enabled)
        {
            _config.FreerideOverlayEnabled = enabled;
            ConfigManager.Save(_config);
            Log($"[CONFIG] Freeride Overlay {(enabled ? "Enabled" : "Disabled")}.");
            PushCurrentSnapshot();
        }

        public void SetAutoSwitchProfileOnWorkout(bool enabled)
        {
            _config.AutoSwitchProfileOnWorkout = enabled;
            ConfigManager.Save(_config);
            Log($"[CONFIG] Auto Switch Profile on Workout {(enabled ? "Enabled" : "Disabled")}.");
            PushCurrentSnapshot();
        }

        public void SetWorkoutUseTargetPowerForThrottle(bool enabled)
        {
            _config.WorkoutUseTargetPowerForThrottle = enabled;
            ConfigManager.Save(_config);
            Log($"[CONFIG] Workout Target Power Throttle {(enabled ? "Enabled" : "Disabled")}.");
            PushCurrentSnapshot();
        }

        public void SetCyclingOnlyMetrics(bool enabled)
        {
            _config.CyclingOnlyMetricsEnabled = enabled;
            _sessionManager.CyclingOnlyMetricsEnabled = enabled;
            ConfigManager.Save(_config);
            Log($"[CONFIG] Cycling-only Calorie/TSS calculation {(enabled ? "Enabled" : "Disabled")}.");
            PushCurrentSnapshot();
        }

        public void SetLanguage(string lang)
        {
            if (string.IsNullOrWhiteSpace(lang)) return;
            string normalized = lang.ToLowerInvariant().StartsWith("en") ? "en" : "ja";
            _config.Language = normalized;
            ConfigManager.Save(_config);
            Log($"[CONFIG] Language set to {normalized}.");
        }

        public string Language => _config.Language;

        public void SetX360ceConfig(bool autoLaunch, string path)
        {
            _config.AutoLaunchX360ce = autoLaunch;
            _config.X360cePath = path ?? string.Empty;
            ConfigManager.Save(_config);
            Log($"[CONFIG] x360ce 設定更新: 自動起動={autoLaunch}, パス='{_config.X360cePath}'");
        }

        public bool IsX360ceRunning()
        {
            try
            {
                string procName = "x360ce";
                if (!string.IsNullOrWhiteSpace(_config.X360cePath))
                {
                    try
                    {
                        string fn = Path.GetFileNameWithoutExtension(_config.X360cePath);
                        if (!string.IsNullOrWhiteSpace(fn))
                        {
                            procName = fn;
                        }
                    }
                    catch { }
                }

                var procs = Process.GetProcessesByName(procName);
                if (procs.Length > 0) return true;

                if (!procName.Equals("x360ce", StringComparison.OrdinalIgnoreCase))
                {
                    var fallbackProcs = Process.GetProcessesByName("x360ce");
                    if (fallbackProcs.Length > 0) return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                Log($"[X360CE-WARN] プロセス確認エラー: {ex.Message}");
                return false;
            }
        }

        public (bool Success, string Message) TryLaunchX360ce()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_config.X360cePath))
                {
                    return (false, "x360ce.exe のパスが設定されていません。");
                }

                if (!File.Exists(_config.X360cePath))
                {
                    return (false, $"指定された実行ファイルが見つかりません: {_config.X360cePath}");
                }

                if (IsX360ceRunning())
                {
                    return (true, "x360ce は既に起動しています。");
                }

                var psi = new ProcessStartInfo
                {
                    FileName = _config.X360cePath,
                    WorkingDirectory = Path.GetDirectoryName(_config.X360cePath) ?? string.Empty,
                    UseShellExecute = true
                };
                Process.Start(psi);
                Log($"[X360CE] 起動しました: {_config.X360cePath}");
                return (true, "x360ce を起動しました。");
            }
            catch (Exception ex)
            {
                Log($"[X360CE-ERR] 起動失敗: {ex.Message}");
                return (false, $"起動エラー: {ex.Message}");
            }
        }

        public void CheckAndAutoLaunchX360ce()
        {
            if (!_config.AutoLaunchX360ce) return;

            if (string.IsNullOrWhiteSpace(_config.X360cePath))
            {
                Log("[X360CE] 自動起動が有効ですが、x360ce.exe のパスが未設定です。");
                return;
            }

            if (IsX360ceRunning())
            {
                Log("[X360CE] x360ce は既に実行中のため起動をスキップします。");
                return;
            }

            var result = TryLaunchX360ce();
            Log($"[X360CE] 自動起動結果: {result.Message}");
        }

        public void SetForzaConfig(bool autoLaunch, string path)
        {
            _config.AutoLaunchForza = autoLaunch;
            _config.ForzaPath = path ?? string.Empty;
            ConfigManager.Save(_config);
            Log($"[CONFIG] Forza Horizon 設定更新: 自動起動={autoLaunch}, パス='{_config.ForzaPath}'");
        }

        public bool IsForzaRunning()
        {
            try
            {
                string? targetName = null;
                if (!string.IsNullOrWhiteSpace(_config.ForzaPath))
                {
                    try
                    {
                        string fn = Path.GetFileNameWithoutExtension(_config.ForzaPath);
                        if (!string.IsNullOrWhiteSpace(fn))
                        {
                            targetName = fn;
                        }
                    }
                    catch { }
                }

                if (!string.IsNullOrWhiteSpace(targetName))
                {
                    var specificProcs = Process.GetProcessesByName(targetName);
                    if (specificProcs.Length > 0) return true;
                }

                // Forza 関連プロセスの走査 (ForzaHorizon6, ForzaHorizon5, ForzaMotorsport 等)
                var allProcs = Process.GetProcesses();
                foreach (var p in allProcs)
                {
                    try
                    {
                        string pName = p.ProcessName;
                        if (pName.StartsWith("ForzaHorizon", StringComparison.OrdinalIgnoreCase) ||
                            pName.Equals("Forza", StringComparison.OrdinalIgnoreCase) ||
                            pName.StartsWith("Forza", StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                    catch { }
                }

                return false;
            }
            catch (Exception ex)
            {
                Log($"[FORZA-WARN] プロセス確認エラー: {ex.Message}");
                return false;
            }
        }

        public (bool Success, string Message) TryLaunchForza()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_config.ForzaPath))
                {
                    return (false, "Forza Horizon のパスまたは起動コマンドが設定されていません。");
                }

                if (IsForzaRunning())
                {
                    return (true, "Forza Horizon は既に起動しています。");
                }

                string path = _config.ForzaPath.Trim();

                if (File.Exists(path))
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = path,
                        WorkingDirectory = Path.GetDirectoryName(path) ?? string.Empty,
                        UseShellExecute = true
                    };
                    Process.Start(psi);
                    Log($"[FORZA] 起動しました: {path}");
                    return (true, "Forza Horizon を起動しました。");
                }
                else if (path.StartsWith("steam://", StringComparison.OrdinalIgnoreCase) ||
                         path.StartsWith("shell:", StringComparison.OrdinalIgnoreCase) ||
                         path.StartsWith("explorer.exe", StringComparison.OrdinalIgnoreCase))
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = path,
                        UseShellExecute = true
                    };
                    Process.Start(psi);
                    Log($"[FORZA] コマンド/URIを実行しました: {path}");
                    return (true, "Forza Horizon を起動しました。");
                }
                else
                {
                    return (false, $"指定されたファイルまたはコマンドが見つかりません: {path}");
                }
            }
            catch (Exception ex)
            {
                Log($"[FORZA-ERR] 起動失敗: {ex.Message}");
                return (false, $"起動エラー: {ex.Message}");
            }
        }

        public void CheckAndAutoLaunchForza()
        {
            if (!_config.AutoLaunchForza) return;

            if (string.IsNullOrWhiteSpace(_config.ForzaPath))
            {
                Log("[FORZA] 自動起動が有効ですが、Forza Horizon のパスが未設定です。");
                return;
            }

            if (IsForzaRunning())
            {
                Log("[FORZA] Forza Horizon は既に実行中のため起動をスキップします。");
                return;
            }

            var result = TryLaunchForza();
            Log($"[FORZA] 自動起動結果: {result.Message}");
        }

        public int ProfileRecentDistanceM => _config.ProfileRecentDistanceM;

        private string? _activitiesDirectory;
        public string ActivitiesDirectory
        {
            get
            {
                if (_activitiesDirectory != null) return _activitiesDirectory;

                // exeを起動したフォルダ（BaseDirectory）の下に logs/activities を作成
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string dir = Path.Combine(baseDir, "logs", "activities");
                try
                {
                    Directory.CreateDirectory(dir);
                    _activitiesDirectory = dir;

                    // 旧固定フォルダ (d:\develop\HorizonCycling\logs\activities) からの既存ログ移行
                    string legacyDir = @"d:\develop\HorizonCycling\logs\activities";
                    if (Directory.Exists(legacyDir) && !string.Equals(Path.GetFullPath(dir), Path.GetFullPath(legacyDir), StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (var file in Directory.GetFiles(legacyDir, "HorizonCycling_*.*"))
                        {
                            string dest = Path.Combine(dir, Path.GetFileName(file));
                            if (!File.Exists(dest))
                            {
                                try { File.Copy(file, dest, false); } catch { }
                            }
                        }
                    }

                    return dir;
                }
                catch
                {
                    string fallback = Path.Combine(Directory.GetCurrentDirectory(), "logs", "activities");
                    Directory.CreateDirectory(fallback);
                    _activitiesDirectory = fallback;
                    return fallback;
                }
            }
        }

        public void StartSession()
        {
            _elevationTracker.Reset();
            _sessionManager.Start();
            Log("[SESSION] Started recording activity.");
        }

        public void PauseSession()
        {
            _sessionManager.Pause();
            Log("[SESSION] Paused.");
        }

        public void ResumeSession()
        {
            _sessionManager.Resume();
            Log("[SESSION] Resumed.");
        }

        public void StopSession()
        {
            // トラックポイントが0件でも有効座標がある場合は現在位置を追加して確実に保存可能にする
            if (_sessionManager.PointCount == 0 && _hasValidPosition)
            {
                (double pixelX, double pixelY) = _coordEngine.WorldToPixel(_lastValidPositionX, _lastValidPositionZ);
                (double lat, double lon) = _coordEngine.WorldToGps(_lastValidPositionX, _lastValidPositionZ);
                _sessionManager.AddTrackPoint(lat, lon, pixelX, pixelY, _elevationTracker.CurrentElevation, 0.0, 0.0, _currentPower, _currentCadence, _currentHeartRate, _filteredGrade, _elevationTracker.TotalDistanceMeters / 1000.0);
            }

            var summary = _sessionManager.StopAndExport(ActivitiesDirectory, _elevationTracker.TotalDistanceMeters / 1000.0, _elevationTracker.ElevationGain, _config.RiderWeightKg, _config.Ftp, _config.CyclingOnlyMetricsEnabled, _config.MaxHeartRate, _config.RestingHeartRate);
            if (!string.IsNullOrEmpty(summary.SavedFilePath))
            {
                Log($"[SESSION] Finished. Saved to: {summary.SavedFilePath}");
                OnSessionSaved?.Invoke(summary);
            }
            else
            {
                Log("[SESSION] Finished. (No movement detected, session export skipped)");
                OnSessionSaved?.Invoke(summary);
            }

            // 保存完了後、トラッカーを初期化して次のセッションの自動記録を即時開始
            _elevationTracker.Reset();
            _sessionManager.Start();
            Log("[SESSION] Auto-recording restarted for the next activity.");
        }

        /// <summary>
        /// 軌跡をクリアし、直前のセッションを安全に保存した上で新しい記録を即座に開始します
        /// </summary>
        public SessionSummary? ClearTrackAndRestart()
        {
            SessionSummary? summary = null;
            if (_sessionManager.PointCount > 0 || _elevationTracker.TotalDistanceMeters > 0)
            {
                summary = _sessionManager.StopAndExport(ActivitiesDirectory, _elevationTracker.TotalDistanceMeters / 1000.0, _elevationTracker.ElevationGain, _config.RiderWeightKg, _config.Ftp, _config.CyclingOnlyMetricsEnabled, _config.MaxHeartRate, _config.RestingHeartRate);
                if (!string.IsNullOrEmpty(summary.SavedFilePath))
                {
                    Log($"[SESSION] Saved previous session before clearing: {summary.SavedFilePath}");
                    OnSessionSaved?.Invoke(summary);
                }
                else
                {
                    Log("[SESSION] Cleared track. (Distance was 0 km, session export skipped)");
                }
            }

            _elevationTracker.Reset();
            _sessionManager.Start();
            Log("[SESSION] Cleared track and automatically started a new session.");
            return summary;
        }

        public void ClearTrack()
        {
            ClearTrackAndRestart();
        }

        public List<SessionHistoryItem> GetHistoryList()
        {
            return SessionHistoryManager.GetHistoryList(ActivitiesDirectory, _config.CyclingOnlyMetricsEnabled, _config.RiderWeightKg, _config.Ftp, _config.MaxHeartRate, _config.RestingHeartRate);
        }

        public string? GetHistoryDetailJson(string fileName)
        {
            return SessionHistoryManager.GetHistoryDetailJson(ActivitiesDirectory, fileName);
        }

        public bool DeleteHistory(string fileName)
        {
            return SessionHistoryManager.DeleteHistory(ActivitiesDirectory, fileName);
        }

        #region ワークアウト管理・制御API

        public bool IsWorkoutActive => _workoutEngine.IsActive;

        public List<WorkoutSummaryItem> GetWorkoutLibrary()
        {
            return _workoutLibrary.GetLibrary();
        }

        public WorkoutDefinition? LoadWorkoutDetail(string filePath)
        {
            return _workoutLibrary.LoadWorkout(filePath);
        }

        public List<string> ImportWorkoutFiles(IEnumerable<string> filePaths)
        {
            var res = _workoutLibrary.ImportFiles(filePaths);
            Log($"[WORKOUT] Imported {res.Count} workout file(s).");
            return res;
        }

        private void ResetWorkoutClock()
        {
            Interlocked.Exchange(ref _lastWorkoutTimestamp, Stopwatch.GetTimestamp());
        }

        private void AdvanceWorkoutClock()
        {
            if (!_workoutEngine.IsActive)
            {
                Interlocked.Exchange(ref _lastWorkoutTimestamp, 0);
                return;
            }

            long nowTicks = Stopwatch.GetTimestamp();
            long prevTicks = Interlocked.Exchange(ref _lastWorkoutTimestamp, nowTicks);
            if (prevTicks <= 0) return;

            double deltaSec = (double)(nowTicks - prevTicks) / Stopwatch.Frequency;
            if (deltaSec > 0.0 && deltaSec <= 5.0)
            {
                _workoutEngine.Update(deltaSec, _config.Ftp, _currentPower, _currentCadence);
            }
        }

        public bool StartWorkout(string filePath)
        {
            var def = _workoutLibrary.LoadWorkout(filePath);
            if (def == null || def.Segments.Count == 0)
            {
                Log($"[WORKOUT-ERR] Failed to load workout: {filePath}");
                return false;
            }

            _workoutEngine.Start(def, _config.Ftp);
            _sessionManager.BeginWorkoutRecord(def, _config.Ftp);
            ResetWorkoutClock();
            bool isVirtual = _config.PowerSourceType == SensorType.CyclingPower || _ftmsClient == null || !_ftmsClient.IsConnected;
            string ergModeStr = isVirtual ? "Virtual ERG mode (Manual Guidance)" : "FTMS Auto ERG mode";
            Log($"[WORKOUT] Started: \"{def.Title}\" ({def.TotalDurationSec / 60}m {def.TotalDurationSec % 60}s, {def.Segments.Count} blocks). {ergModeStr} enabled.");
            PushCurrentSnapshot();
            return true;
        }

        public void PauseWorkout()
        {
            _workoutEngine.Pause();
            Interlocked.Exchange(ref _lastWorkoutTimestamp, 0);
            Log("[WORKOUT] Workout paused.");
            PushCurrentSnapshot();
        }

        public void ResumeWorkout()
        {
            _workoutEngine.Resume();
            ResetWorkoutClock();
            Log("[WORKOUT] Workout resumed.");
            PushCurrentSnapshot();
        }

        public void StopWorkout()
        {
            if (_workoutEngine.IsActive)
            {
                _workoutEngine.Stop();
                Interlocked.Exchange(ref _lastWorkoutTimestamp, 0);
                // 勾配モードへ復帰するため抵抗リセット
                if (_isBleConnected && _ftmsClient != null)
                {
                    _ = _ftmsClient.SetTargetResistanceLevelAsync(0);
                    _lastSentGrade = 999.0;
                }
                Log("[WORKOUT] Stopped workout. Restored normal SIM mode.");
                PushCurrentSnapshot();
            }
        }

        public void SkipWorkoutStep()
        {
            _workoutEngine.SkipStep();
            ResetWorkoutClock();
            Log("[WORKOUT] Skipped to next step.");
            PushCurrentSnapshot();
        }

        public void PreviousWorkoutStep()
        {
            _workoutEngine.PreviousStep();
            ResetWorkoutClock();
            Log("[WORKOUT] Returned to previous step.");
            PushCurrentSnapshot();
        }

        public void SetWorkoutIntensityBias(double bias)
        {
            _workoutEngine.SetIntensityBias(bias);
            Log($"[WORKOUT] Intensity bias set to {bias * 100:F0}%.");
            PushCurrentSnapshot();
        }

        public WorkoutStateSnapshot GetWorkoutSnapshot()
        {
            var snap = _workoutEngine.CreateSnapshot();
            EnrichWorkoutSnapshot(snap);
            return snap;
        }

        private void EnrichWorkoutSnapshot(WorkoutStateSnapshot snap)
        {
            if (snap == null) return;
            bool isVirtual = _config.PowerSourceType == SensorType.CyclingPower || _ftmsClient == null || !_ftmsClient.IsConnected;
            snap.IsVirtualErgMode = isVirtual;
            if (isVirtual && snap.IsActive && snap.TargetWatts > 0)
            {
                int diff = (int)Math.Round(_currentPower) - snap.TargetWatts;
                if (diff < -15)
                {
                    snap.PacingHint = "UP";
                    snap.PacingMessage = "▲ レバー/ケイデンスUP";
                }
                else if (diff > 15)
                {
                    snap.PacingHint = "DOWN";
                    snap.PacingMessage = "▼ レバー/ケイデンスDOWN";
                }
                else
                {
                    snap.PacingHint = "MATCH";
                    snap.PacingMessage = "✔ TARGET MATCH";
                }
            }
        }

        /// <summary>
        /// ランプテスト（FTP自動計測モード）を開始
        /// </summary>
        public bool StartRampTest()
        {
            // ライブラリから Ramp Test を検索
            var library = _workoutLibrary.GetLibrary();
            var rampItem = library.FirstOrDefault(w => w.Title.Contains("Ramp Test", StringComparison.OrdinalIgnoreCase) || (w.Tags != null && w.Tags.Contains("RampTest")));

            WorkoutDefinition? def = null;
            if (rampItem != null && File.Exists(rampItem.FilePath))
            {
                def = _workoutLibrary.LoadWorkout(rampItem.FilePath);
            }

            if (def == null)
            {
                // ライブラリに見つからない場合は標準ランプテスト（100W開始、毎分+20W）を動的生成
                def = WorkoutLibraryManager.CreateStandardRampTest(_config.Ftp);
            }

            def.IsRampTest = true;
            _workoutEngine.Start(def, _config.Ftp);
            _sessionManager.BeginWorkoutRecord(def, _config.Ftp);
            ResetWorkoutClock();
            Log($"[RAMP-TEST] ⚡ ランプテスト開始: \"{def.Title}\" (ウォームアップ後 毎分+20W自動上昇、ケイデンス50rpm以下で自動終了)");
            PushCurrentSnapshot();
            return true;
        }

        /// <summary>
        /// ランプテストで測定された新FTPを設定ファイルに保存・適用
        /// </summary>
        public void ApplyRampTestFtp(double newFtp)
        {
            if (newFtp < 50 || newFtp > 600) return;
            SetFtp(newFtp);
            Log($"[RAMP-TEST] 💾 新FTP {newFtp:F0}W を設定(config.json)に保存・適用しました。");
            PushCurrentSnapshot();
        }

        #endregion

        public async Task StartAsync()
        {
            // vJoy 初期化
            _vjoy.Initialize();

            // UDP受信パケットハンドラ登録
            _udpReceiver.OnPacketReceived += HandlePacketReceived;
            _udpReceiver.Start();
            Log("[SYSTEM] HorizonCycling core service started.");

            // アプリ起動時の自動記録開始
            _sessionManager.Start();
            Log("[SESSION] Auto-recording initialized. Ready to ride.");

            // アイドル監視およびワークアウト高精度タイマー（25ms = 40Hz周期）
            Interlocked.Exchange(ref _lastIdleHousekeepingTimestamp, Stopwatch.GetTimestamp());
            _idleTimer = new System.Threading.Timer(OnIdleTimerTick, null, 25, 25);

            // 起動直後の初期スナップショット配信
            if (IsHeartRateConfigured)
            {
                string hrDisplayName = !string.IsNullOrEmpty(_config.HeartRateSourceName)
                    ? _config.HeartRateSourceName
                    : $"{_config.HeartRateSourceMacAddress:X}";
                _hrStatus = $"Connecting ({hrDisplayName})...";
            }
            PushCurrentSnapshot();

            // BLE接続（バックグラウンド非同期）
            bool hasTrainerConfigured = _config.PowerSourceType != SensorType.None && _config.PowerSourceMacAddress != 0;
            _ = Task.Run(async () =>
            {
                await ConnectConfiguredSensorAsync();
            });
            _ = Task.Run(async () =>
            {
                if (hasTrainerConfigured)
                {
                    await Task.Delay(400);
                }
                await ConnectConfiguredHeartRateAsync(isBackgroundRetry: false);
            });
            _ = Task.Run(async () =>
            {
                if (hasTrainerConfigured)
                {
                    await Task.Delay(800);
                }
                await ConnectConfiguredCadenceAsync();
            });
            _ = Task.Run(async () =>
            {
                if (hasTrainerConfigured)
                {
                    await Task.Delay(1200);
                }
                await ConnectConfiguredControllerAsync();
            });

            // x360ce.exe 自動起動処理（設定が有効な場合）
            _ = Task.Run(() =>
            {
                CheckAndAutoLaunchX360ce();
            });

            // Forza Horizon 自動起動処理（設定が有効な場合）
            _ = Task.Run(() =>
            {
                CheckAndAutoLaunchForza();
            });
        }

        private void OnIdleTimerTick(object? state)
        {
            if (_isDisposed) return;

            double msSinceLastPacket = (DateTime.UtcNow - _lastPacketTime).TotalMilliseconds;

            // 1. ワークアウト実行中は高精度ストップウォッチで常に時間を進め、
            //    UDPパケットが途切れている場合(>50ms)でも25ms周期でスナップショットを配信して
            //    カウントダウン表示とブザー音を正確に等間隔で駆動する
            bool wasWorkoutActive = _workoutEngine.IsActive;
            if (wasWorkoutActive)
            {
                AdvanceWorkoutClock();
                if (msSinceLastPacket >= 50)
                {
                    PushCurrentSnapshot();
                }
            }

            // 2. 直近1秒以上テレメトリを受信していない待機時の定期処理 (1秒周期)
            if (msSinceLastPacket >= 1000)
            {
                long nowTicks = Stopwatch.GetTimestamp();
                long prevIdleTicks = Interlocked.Read(ref _lastIdleHousekeepingTimestamp);
                double idleElapsedSec = prevIdleTicks > 0 ? (double)(nowTicks - prevIdleTicks) / Stopwatch.Frequency : 1.0;

                if (prevIdleTicks <= 0 || idleElapsedSec >= 1.0)
                {
                    Interlocked.Exchange(ref _lastIdleHousekeepingTimestamp, nowTicks);
                    double stepSec = Math.Clamp(idleElapsedSec, 0.1, 2.0);

                    // Forza未起動時でもローラーを漕いでいる場合は移動時間とカロリーを積算
                    if (_currentPower > 0 || _currentCadence > 0)
                    {
                        _sessionManager.UpdateMovingState(true, stepSec, _currentPower, 0.0, _config.RiderWeightKg, _currentCadence, _currentHeartRate, _config.MaxHeartRate, _config.RestingHeartRate);
                    }

                    if (!wasWorkoutActive)
                    {
                        PushCurrentSnapshot();
                    }
                }
            }
            else
            {
                Interlocked.Exchange(ref _lastIdleHousekeepingTimestamp, Stopwatch.GetTimestamp());
            }

            // 3. 設定済みの心拍計が未接続の場合、バックグラウンドで自動再接続を継続試行 (約8秒間隔)
            if (IsHeartRateConfigured && !_isHrConnected && Volatile.Read(ref _isHrConnecting) == 0 && Volatile.Read(ref _isBleScanningCount) == 0)
            {
                if ((DateTime.UtcNow - _lastHrConnectAttemptUtc).TotalSeconds >= 8.0)
                {
                    _lastHrConnectAttemptUtc = DateTime.UtcNow;
                    _ = Task.Run(async () =>
                    {
                        await ConnectConfiguredHeartRateAsync(isBackgroundRetry: true);
                    });
                }
            }
        }

        public async Task<List<BleDeviceInfo>> ScanBleDevicesAsync(int timeoutSeconds = 6)
        {
            var foundDevices = new List<BleDeviceInfo>();
            Log($"[SETUP] Scanning for BLE devices ({timeoutSeconds}s)...");

            Interlocked.Increment(ref _isBleScanningCount);
            if (!_isHrConnected && Volatile.Read(ref _isHrConnecting) != 0)
            {
                try { _heartRateClient?.Disconnect(); } catch { }
            }

            try
            {
            // 1. ペアリング済みデバイス検索
            try
            {
                var ftmsSelector = Windows.Devices.Bluetooth.GenericAttributeProfile.GattDeviceService.GetDeviceSelectorFromUuid(Guid.Parse("00001826-0000-1000-8000-00805f9b34fb"));
                var ftmsDevices = await Windows.Devices.Enumeration.DeviceInformation.FindAllAsync(ftmsSelector);
                foreach (var d in ftmsDevices)
                {
                    var bleDevice = await Windows.Devices.Bluetooth.BluetoothLEDevice.FromIdAsync(d.Id);
                    if (bleDevice != null && !foundDevices.Any(x => x.Address == bleDevice.BluetoothAddress))
                    {
                        foundDevices.Add(new BleDeviceInfo
                        {
                            Address = bleDevice.BluetoothAddress,
                            Name = string.IsNullOrEmpty(bleDevice.Name) ? "FTMS Trainer" : bleDevice.Name,
                            TypeName = "FTMS Smart Trainer",
                            SensorTypeInt = 1,
                            IsPaired = true
                        });
                    }
                }

                var powerSelector = Windows.Devices.Bluetooth.GenericAttributeProfile.GattDeviceService.GetDeviceSelectorFromUuid(Guid.Parse("00001818-0000-1000-8000-00805f9b34fb"));
                var powerDevices = await Windows.Devices.Enumeration.DeviceInformation.FindAllAsync(powerSelector);
                foreach (var d in powerDevices)
                {
                    var bleDevice = await Windows.Devices.Bluetooth.BluetoothLEDevice.FromIdAsync(d.Id);
                    if (bleDevice != null && !foundDevices.Any(x => x.Address == bleDevice.BluetoothAddress))
                    {
                        foundDevices.Add(new BleDeviceInfo
                        {
                            Address = bleDevice.BluetoothAddress,
                            Name = string.IsNullOrEmpty(bleDevice.Name) ? "Power Meter" : bleDevice.Name,
                            TypeName = "Cycling Power Meter",
                            SensorTypeInt = 2,
                            Category = "cadence",
                            IsPaired = true
                        });
                    }
                }

                var cscSelector = Windows.Devices.Bluetooth.GenericAttributeProfile.GattDeviceService.GetDeviceSelectorFromUuid(Guid.Parse("00001816-0000-1000-8000-00805f9b34fb"));
                var cscDevices = await Windows.Devices.Enumeration.DeviceInformation.FindAllAsync(cscSelector);
                foreach (var d in cscDevices)
                {
                    var bleDevice = await Windows.Devices.Bluetooth.BluetoothLEDevice.FromIdAsync(d.Id);
                    if (bleDevice != null && !foundDevices.Any(x => x.Address == bleDevice.BluetoothAddress))
                    {
                        foundDevices.Add(new BleDeviceInfo
                        {
                            Address = bleDevice.BluetoothAddress,
                            Name = string.IsNullOrEmpty(bleDevice.Name) ? "Cadence Sensor" : bleDevice.Name,
                            TypeName = "Cadence Sensor",
                            SensorTypeInt = 2,
                            Category = "cadence",
                            IsPaired = true
                        });
                    }
                }

                var hrSelector = Windows.Devices.Bluetooth.GenericAttributeProfile.GattDeviceService.GetDeviceSelectorFromUuid(Guid.Parse("0000180d-0000-1000-8000-00805f9b34fb"));
                var hrDevices = await Windows.Devices.Enumeration.DeviceInformation.FindAllAsync(hrSelector);
                foreach (var d in hrDevices)
                {
                    var bleDevice = await Windows.Devices.Bluetooth.BluetoothLEDevice.FromIdAsync(d.Id);
                    if (bleDevice != null && !foundDevices.Any(x => x.Address == bleDevice.BluetoothAddress))
                    {
                        foundDevices.Add(new BleDeviceInfo
                        {
                            Address = bleDevice.BluetoothAddress,
                            Name = string.IsNullOrEmpty(bleDevice.Name) ? "Heart Rate Monitor" : bleDevice.Name,
                            TypeName = "Heart Rate Monitor",
                            SensorTypeInt = 3,
                            Category = "heartrate",
                            IsPaired = true
                        });
                    }
                }

                var obcSelector = Windows.Devices.Bluetooth.GenericAttributeProfile.GattDeviceService.GetDeviceSelectorFromUuid(OpenBikeControlClient.OBC_SERVICE_UUID);
                var obcDevices = await Windows.Devices.Enumeration.DeviceInformation.FindAllAsync(obcSelector);
                foreach (var d in obcDevices)
                {
                    var bleDevice = await Windows.Devices.Bluetooth.BluetoothLEDevice.FromIdAsync(d.Id);
                    if (bleDevice == null) continue;

                    var existing = foundDevices.FirstOrDefault(x => x.Address == bleDevice.BluetoothAddress);
                    if (existing != null)
                    {
                        existing.HasOpenBikeControl = true;
                        continue;
                    }

                    foundDevices.Add(new BleDeviceInfo
                    {
                        Address = bleDevice.BluetoothAddress,
                        Name = string.IsNullOrEmpty(bleDevice.Name) ? "OpenBikeControl" : bleDevice.Name,
                        TypeName = "OpenBikeControl Controller",
                        SensorTypeInt = 0,
                        Category = "controller",
                        IsPaired = true,
                        HasOpenBikeControl = true
                    });
                }
            }
            catch (Exception ex)
            {
                Log($"[SETUP] Paired query warning: {ex.Message}");
            }

            // 2. Advertisement Watcher (Activeスキャン & フィルタなしで確実に検出)
            try
            {
                var watcher = new Windows.Devices.Bluetooth.Advertisement.BluetoothLEAdvertisementWatcher
                {
                    ScanningMode = Windows.Devices.Bluetooth.Advertisement.BluetoothLEScanningMode.Active
                };

                watcher.Received += (s, e) =>
                {
                    lock (foundDevices)
                    {
                        string localName = e.Advertisement.LocalName ?? string.Empty;
                        bool hasHrUuid = e.Advertisement.ServiceUuids.Any(u => u == Guid.Parse("0000180d-0000-1000-8000-00805f9b34fb") || u.ToString().StartsWith("0000180d", StringComparison.OrdinalIgnoreCase));
                        bool hasFtmsUuid = e.Advertisement.ServiceUuids.Any(u => u == Guid.Parse("00001826-0000-1000-8000-00805f9b34fb") || u.ToString().StartsWith("00001826", StringComparison.OrdinalIgnoreCase));
                        bool hasPowerUuid = e.Advertisement.ServiceUuids.Any(u => u == Guid.Parse("00001818-0000-1000-8000-00805f9b34fb") || u.ToString().StartsWith("00001818", StringComparison.OrdinalIgnoreCase));
                        bool hasCscUuid = e.Advertisement.ServiceUuids.Any(u => u == Guid.Parse("00001816-0000-1000-8000-00805f9b34fb") || u.ToString().StartsWith("00001816", StringComparison.OrdinalIgnoreCase));
                        bool hasObcUuid = e.Advertisement.ServiceUuids.Contains(OpenBikeControlClient.OBC_SERVICE_UUID);

                        string upperName = localName.ToUpperInvariant();

                        bool isPowerOrCadenceByName = upperName.Contains("PES") ||
                                                      upperName.Contains("P505") ||
                                                      upperName.Contains("P325") ||
                                                      upperName.Contains("P500") ||
                                                      upperName.Contains("P300") ||
                                                      upperName.Contains("PWR") ||
                                                      upperName.Contains("POWER") ||
                                                      upperName.Contains("CADENCE") ||
                                                      upperName.Contains("RPM") ||
                                                      upperName.Contains("BK467") ||
                                                      upperName.Contains("S3+") ||
                                                      upperName.Contains("SPD/CAD") ||
                                                      upperName.Contains("ASSIOMA") ||
                                                      upperName.Contains("STAGES") ||
                                                      upperName.Contains("4IIII") ||
                                                      upperName.Contains("ROTOR") ||
                                                      upperName.Contains("FAVERO");

                        bool isMageneDevice = upperName.Contains("MAGENE");

                        bool isHrByName = upperName.Contains("HR") ||
                                          upperName.Contains("HEART") ||
                                          upperName.Contains("PULSE") ||
                                          upperName.Contains("POLAR") ||
                                          upperName.Contains("TICKR") ||
                                          upperName.Contains("COOSPO") ||
                                          upperName.Contains("XOSS") ||
                                          upperName.Contains("GARMIN") ||
                                          upperName.Contains("H64") ||
                                          upperName.Contains("H303") ||
                                          upperName.Contains("H808") ||
                                          upperName.Contains("H603") ||
                                          upperName.Contains("H10") ||
                                          upperName.Contains("H9") ||
                                          upperName.Contains("H7") ||
                                          upperName.Contains("OH1") ||
                                          upperName.Contains("VERITY") ||
                                          upperName.Contains("STRAP") ||
                                          upperName.Contains("BAND") ||
                                          upperName.Contains("CHEST") ||
                                          upperName.Contains("COROS") ||
                                          upperName.Contains("DUAL");

                        bool isTrainerByName = upperName.Contains("TACX") ||
                                               upperName.Contains("KICKR") ||
                                               upperName.Contains("WAHOO") ||
                                               upperName.Contains("FLUX") ||
                                               upperName.Contains("NEO") ||
                                               upperName.Contains("SARIS") ||
                                               upperName.Contains("DIRETO") ||
                                               upperName.Contains("SUITO") ||
                                               upperName.Contains("THINKRIDER") ||
                                               upperName.Contains("T2") ||
                                               upperName.Contains("CYCLOPS") ||
                                               upperName.Contains("TRAINER");

                        bool isWattbike = upperName.Contains("WATTBIKE") || upperName.Contains("WPM");
                        bool isT2 = upperName.Contains("T2");

                        // カテゴリ決定（WattbikeおよびUUIDを最優先、次に明確なキーワードで判定）
                        string category;
                        int typeInt;
                        string typeName;

                        if (isWattbike)
                        {
                            category = "trainer";
                            typeInt = hasFtmsUuid ? 1 : 2;
                            typeName = hasFtmsUuid ? "Wattbike Smart Bike (FTMS)" : "Wattbike (WPM Model B)";
                        }
                        else if (hasFtmsUuid)
                        {
                            category = "trainer";
                            typeInt = 1;
                            typeName = "FTMS Smart Trainer";
                        }
                        else if (hasObcUuid && !hasPowerUuid)
                        {
                            // OpenBikeControl コントローラーはサービスUUIDのみで判定 (デバイス名による推測より優先)
                            category = "controller";
                            typeInt = 0;
                            typeName = "OpenBikeControl Controller";
                        }
                        else if (isTrainerByName)
                        {
                            category = "trainer";
                            // T2等のスマートローラーで Cycling Power (0x1818) をアドバタイズしている場合は 2 (CyclingPower) を優先割り当て
                            typeInt = (hasPowerUuid && !hasFtmsUuid) ? 2 : 1;
                            typeName = isT2 ? "CYCPLUS T2 Smart Trainer" : (typeInt == 1 ? "FTMS Smart Trainer" : "Smart Trainer (Power)");
                        }
                        else if (hasPowerUuid || hasCscUuid || isPowerOrCadenceByName || (isMageneDevice && !isHrByName))
                        {
                            category = "cadence";
                            typeInt = 2;
                            typeName = (upperName.Contains("PES") || upperName.Contains("P505") || upperName.Contains("POWER") || upperName.Contains("PWR") || hasPowerUuid)
                                ? "Cycling Power Meter (P505等)"
                                : "Cadence Sensor";
                        }
                        else if (hasHrUuid || isHrByName)
                        {
                            category = "heartrate";
                            typeInt = 3;
                            typeName = "Heart Rate Monitor";
                        }
                        else if (!string.IsNullOrEmpty(localName))
                        {
                            category = "other";
                            typeInt = 0;
                            typeName = "Bluetooth Device";
                        }
                        else
                        {
                            // 名前も該当UUIDもないパケットはスキップ
                            return;
                        }

                        string finalName = !string.IsNullOrEmpty(localName) ? localName : typeName;

                        // 既存デバイスの更新 (Scan Responseで名前やUUIDが届いた場合など)
                        var existing = foundDevices.FirstOrDefault(d => d.Address == e.BluetoothAddress);
                        if (existing != null)
                        {
                            if (!string.IsNullOrEmpty(localName) && (existing.Name == "Unknown Device" || existing.Name == "Heart Rate Monitor" || existing.Name == "FTMS Trainer" || existing.Name == "Power Meter" || existing.Name == "Cadence Sensor" || existing.Name == "Bluetooth Device" || existing.Name.StartsWith("Wattbike")))
                            {
                                existing.Name = localName;
                            }
                            if (category != "other" || existing.Category == "other")
                            {
                                existing.Category = category;
                                existing.SensorTypeInt = typeInt;
                                existing.TypeName = typeName;
                            }
                            existing.HasOpenBikeControl = existing.HasOpenBikeControl || hasObcUuid;
                            return;
                        }

                        foundDevices.Add(new BleDeviceInfo
                        {
                            Address = e.BluetoothAddress,
                            Name = finalName,
                            TypeName = typeName,
                            SensorTypeInt = typeInt,
                            Category = category,
                            IsPaired = false,
                            HasOpenBikeControl = hasObcUuid
                        });
                    }
                };

                watcher.Start();
                await Task.Delay(timeoutSeconds * 1000);
                watcher.Stop();
            }
            catch (Exception ex)
            {
                Log($"[SETUP] Advertisement scan warning: {ex.Message}");
            }
            }
            finally
            {
                Interlocked.Decrement(ref _isBleScanningCount);
            }

            Log($"[SETUP] Scan finished. Found {foundDevices.Count} devices.");
            return foundDevices;
        }

        public async Task<bool> ConnectSensorAsync(SensorType type, ulong macAddress, string name)
        {
            _ftmsClient?.Disconnect();
            _ftmsClient?.Dispose();
            _ftmsClient = null;

            _powerClient?.Disconnect();
            _powerClient?.Dispose();
            _powerClient = null;

            _isBleConnected = false;
            _config.PowerSourceType = type;
            _config.PowerSourceMacAddress = macAddress;
            _config.PowerSourceName = name;
            ConfigManager.Save(_config);

            Log($"[BLE] Target trainer/power device changed to {name} ({macAddress:X}). Connecting...");
            bool res = await ConnectConfiguredSensorAsync();
            PushCurrentSnapshot();
            return res;
        }

        public async Task<bool> ConnectConfiguredSensorAsync()
        {
            try
            {
                if (_config.PowerSourceType == SensorType.Ftms)
                {
                    _ftmsClient = new FtmsClient();
                    _ftmsClient.OnStatusMessage += msg => Log($"[BLE] {msg}");
                    _ftmsClient.OnPowerReceived += power =>
                    {
                        _ftmsPower = power;
                        // ケイデンス/パワーメーター（P505）が接続されており、PreferPowerMeterWattsがtrueならパワーメーターの数値を優先
                        if (_cadenceClient == null || !_isCadenceConnected || !_config.PreferPowerMeterWatts)
                        {
                            _currentPower = power;
                        }
                        if ((DateTime.UtcNow - _lastPacketTime).TotalMilliseconds >= 500)
                        {
                            PushCurrentSnapshot();
                        }
                    };
                    _ftmsClient.OnCadenceReceived += cadence =>
                    {
                        _ftmsCadence = cadence;
                        // ケイデンス/パワーメーター（P505）が接続されていない場合のみ、トレーナーのケイデンスを採用
                        if (_cadenceClient == null || !_isCadenceConnected)
                        {
                            _currentCadence = cadence;
                        }
                    };
                    _ftmsClient.OnSpeedReceived += speed => _trainerSpeedKmh = speed;

                    string displayName = string.IsNullOrEmpty(_config.PowerSourceName) ? $"{_config.PowerSourceMacAddress:X}" : _config.PowerSourceName;
                    _bleStatus = $"Connecting ({displayName})...";
                    PushCurrentSnapshot();

                    _isBleConnected = await _ftmsClient.ScanAndConnectAsync(20000, _config.PowerSourceMacAddress);
                    if (_isBleConnected)
                    {
                        await _ftmsClient.SetTargetResistanceLevelAsync(0);
                        _lastSentGrade = 0.0;
                        _bleStatus = $"Connected ({displayName})";
                        Log($"[BLE] Smart trainer connected: {displayName} (Resistance: Level 0).");
                        PushCurrentSnapshot();
                        return true;
                    }
                    else
                    {
                        Log($"[BLE] FTMS 接続がタイムアウト/失敗しました ({displayName})。Cycling Power (0x1818) での接続を自動フォールバック試行します...");
                        _ftmsClient?.Disconnect();
                        _ftmsClient?.Dispose();
                        _ftmsClient = null;

                        _powerClient = new CyclingPowerClient();
                        _powerClient.OnStatusMessage += msg => Log($"[BLE] {msg}");
                        _powerClient.OnPowerReceived += power =>
                        {
                            _currentPower = power;
                            if ((DateTime.UtcNow - _lastPacketTime).TotalMilliseconds >= 500)
                            {
                                PushCurrentSnapshot();
                            }
                        };
                        _powerClient.OnCadenceReceived += cadence =>
                        {
                            _currentCadence = cadence;
                        };

                        _isBleConnected = await _powerClient.ScanAndConnectAsync(10000, _config.PowerSourceMacAddress);
                        if (_isBleConnected)
                        {
                            _config.PowerSourceType = SensorType.CyclingPower;
                            ConfigManager.Save(_config);
                            _bleStatus = $"Connected ({displayName})";
                            Log($"[BLE] Cycling Power フォールバックで正常に接続しました: {displayName}.");
                            PushCurrentSnapshot();
                            return true;
                        }

                        _bleStatus = "Connection Failed";
                        PushCurrentSnapshot();
                        return false;
                    }
                }
                else if (_config.PowerSourceType == SensorType.CyclingPower)
                {
                    _powerClient = new CyclingPowerClient();
                    _powerClient.OnStatusMessage += msg => Log($"[BLE] {msg}");
                    _powerClient.OnPowerReceived += power =>
                    {
                        _currentPower = power;
                        if ((DateTime.UtcNow - _lastPacketTime).TotalMilliseconds >= 500)
                        {
                            PushCurrentSnapshot();
                        }
                    };
                    _powerClient.OnCadenceReceived += cadence =>
                    {
                        _currentCadence = cadence;
                    };

                    string displayName = string.IsNullOrEmpty(_config.PowerSourceName) ? $"{_config.PowerSourceMacAddress:X}" : _config.PowerSourceName;
                    _bleStatus = $"Connecting ({displayName})...";
                    PushCurrentSnapshot();

                    _isBleConnected = await _powerClient.ScanAndConnectAsync(20000, _config.PowerSourceMacAddress);
                    if (_isBleConnected)
                    {
                        _bleStatus = $"Connected ({displayName})";
                        Log($"[BLE] Cycling Power Meter connected: {displayName}.");
                        PushCurrentSnapshot();
                        return true;
                    }
                    else
                    {
                        Log($"[BLE] Cycling Power 接続がタイムアウト/失敗しました ({displayName})。FTMS (0x1826) での接続を自動フォールバック試行します...");
                        _powerClient?.Disconnect();
                        _powerClient?.Dispose();
                        _powerClient = null;

                        _ftmsClient = new FtmsClient();
                        _ftmsClient.OnStatusMessage += msg => Log($"[BLE] {msg}");
                        _ftmsClient.OnPowerReceived += power =>
                        {
                            _ftmsPower = power;
                            if (_cadenceClient == null || !_isCadenceConnected || !_config.PreferPowerMeterWatts)
                            {
                                _currentPower = power;
                            }
                            if ((DateTime.UtcNow - _lastPacketTime).TotalMilliseconds >= 500)
                            {
                                PushCurrentSnapshot();
                            }
                        };
                        _ftmsClient.OnCadenceReceived += cadence =>
                        {
                            _ftmsCadence = cadence;
                            if (_cadenceClient == null || !_isCadenceConnected)
                            {
                                _currentCadence = cadence;
                            }
                        };
                        _ftmsClient.OnSpeedReceived += speed => _trainerSpeedKmh = speed;

                        _isBleConnected = await _ftmsClient.ScanAndConnectAsync(10000, _config.PowerSourceMacAddress);
                        if (_isBleConnected)
                        {
                            _config.PowerSourceType = SensorType.Ftms;
                            ConfigManager.Save(_config);
                            await _ftmsClient.SetTargetResistanceLevelAsync(0);
                            _lastSentGrade = 0.0;
                            _bleStatus = $"Connected ({displayName})";
                            Log($"[BLE] FTMS フォールバックで正常に接続しました: {displayName}.");
                            PushCurrentSnapshot();
                            return true;
                        }

                        _bleStatus = "Connection Failed";
                        PushCurrentSnapshot();
                        return false;
                    }
                }
                else
                {
                    _bleStatus = "Not Configured (Fallback 0W)";
                    PushCurrentSnapshot();
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log($"[BLE-ERR] Connection error: {ex.Message}");
                _bleStatus = "Error";
                PushCurrentSnapshot();
                return false;
            }
        }

        // =========================================================================
        // セカンダリ ケイデンス / パワーメーター (Magene PES-P505 等) 接続管理
        // =========================================================================

        public async Task<bool> ConnectCadenceSensorAsync(ulong macAddress, string name)
        {
            _cadenceClient?.Disconnect();
            _cadenceClient?.Dispose();
            _cadenceClient = null;

            // もし既にスマートローラー（Wattbike等）として接続されている同じMACアドレスの場合、
            // 二重のBLE接続を試みずに「スマートローラー内蔵ケイデンス」として即座に有効化
            if (_isBleConnected && _config.PowerSourceMacAddress == macAddress && macAddress != 0)
            {
                Log($"[CADENCE] {name} は既にスマートローラーとして接続されています。本体内蔵ケイデンスを使用します。");
                _isCadenceConnected = true;
                _config.CadenceSourceMacAddress = macAddress;
                _config.CadenceSourceName = $"{name} (内蔵)";
                _config.CadenceSourceType = SensorType.CyclingPower;
                _config.CadenceSourceEnabled = true;
                _cadenceStatus = "Connected (内蔵)";
                ConfigManager.Save(_config);
                PushCurrentSnapshot();
                return true;
            }

            _isCadenceConnected = false;
            _config.CadenceSourceMacAddress = macAddress;
            _config.CadenceSourceName = name;
            _config.CadenceSourceType = SensorType.CyclingPower;
            _config.CadenceSourceEnabled = true;
            ConfigManager.Save(_config);

            Log($"[CADENCE] Target Cadence/Power Meter set to {name} ({macAddress:X}). Connecting...");
            bool res = await ConnectConfiguredCadenceAsync();
            PushCurrentSnapshot();
            return res;
        }

        public void DisconnectCadenceSensor()
        {
            _cadenceClient?.Disconnect();
            _cadenceClient?.Dispose();
            _cadenceClient = null;

            _isCadenceConnected = false;
            _cadenceStatus = "Disconnected";
            _cadenceSensorCadence = 0.0;
            _currentCadence = _ftmsCadence;
            _config.CadenceSourceMacAddress = 0;
            _config.CadenceSourceName = "";
            _config.CadenceSourceEnabled = false;
            ConfigManager.Save(_config);
            Log("[CADENCE] Cadence/Power Meter disconnected and unconfigured.");
            PushCurrentSnapshot();
        }

        public async Task<bool> ConnectConfiguredCadenceAsync()
        {
            try
            {
                if (!_config.CadenceSourceEnabled || _config.CadenceSourceMacAddress == 0)
                {
                    _cadenceStatus = "Not Configured";
                    PushCurrentSnapshot();
                    return false;
                }

                // メインのスマートローラーと同じMACアドレスの場合は、メインのBLE接続からケイデンスを受信するため二重接続をスキップ
                if (_isBleConnected && _config.PowerSourceMacAddress == _config.CadenceSourceMacAddress)
                {
                    _isCadenceConnected = true;
                    string devName = string.IsNullOrEmpty(_config.CadenceSourceName) ? "内蔵" : _config.CadenceSourceName;
                    _cadenceStatus = $"Connected ({devName})";
                    PushCurrentSnapshot();
                    return true;
                }

                _cadenceClient?.Disconnect();
                _cadenceClient?.Dispose();
                _cadenceClient = new CyclingPowerClient();

                _cadenceClient.OnStatusMessage += msg => Log(msg);
                _cadenceClient.OnCadenceReceived += cadence =>
                {
                    _cadenceSensorCadence = cadence;
                    _currentCadence = cadence; // ケイデンスセンサーからの値を最優先で反映
                    if ((DateTime.UtcNow - _lastPacketTime).TotalMilliseconds >= 500)
                    {
                        PushCurrentSnapshot();
                    }
                };
                _cadenceClient.OnPowerReceived += power =>
                {
                    _cadencePower = power;
                    // PreferPowerMeterWatts が有効な場合、パワー値もP505を優先採用
                    if (_config.PreferPowerMeterWatts)
                    {
                        _currentPower = power;
                    }
                    if ((DateTime.UtcNow - _lastPacketTime).TotalMilliseconds >= 500)
                    {
                        PushCurrentSnapshot();
                    }
                };
                _cadenceClient.OnConnectionStateChanged += connected =>
                {
                    _isCadenceConnected = connected;
                    string devName = string.IsNullOrEmpty(_config.CadenceSourceName) ? $"{_config.CadenceSourceMacAddress:X}" : _config.CadenceSourceName;
                    _cadenceStatus = connected ? $"Connected ({devName})" : "Disconnected";
                    PushCurrentSnapshot();
                };

                string displayName = string.IsNullOrEmpty(_config.CadenceSourceName) ? $"{_config.CadenceSourceMacAddress:X}" : _config.CadenceSourceName;
                _cadenceStatus = $"Connecting ({displayName})...";
                PushCurrentSnapshot();

                _isCadenceConnected = await _cadenceClient.ScanAndConnectAsync(20000, _config.CadenceSourceMacAddress);
                if (_isCadenceConnected)
                {
                    _cadenceStatus = $"Connected ({displayName})";
                    Log($"[CADENCE] Cadence/Power Meter connected: {displayName}.");
                    PushCurrentSnapshot();
                    return true;
                }
                else
                {
                    _cadenceStatus = "Connection Failed (Spin cranks)";
                    Log($"[CADENCE] Connection to {displayName} timed out or failed. Please rotate pedals/cranks to wake up sensor and retry.");
                    PushCurrentSnapshot();
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log($"[CADENCE-ERR] Connection error: {ex.Message}");
                _cadenceStatus = "Error";
                PushCurrentSnapshot();
                return false;
            }
        }

        public void SetPreferPowerMeterWatts(bool prefer)
        {
            _config.PreferPowerMeterWatts = prefer;
            ConfigManager.Save(_config);
            Log($"[CONFIG] Prefer Power Meter Watts set to {prefer}.");
        }

        public async Task<bool> ConnectHeartRateSensorAsync(ulong macAddress, string name)
        {
            _config.HeartRateSourceMacAddress = macAddress;
            _config.HeartRateSourceName = name ?? string.Empty;
            _config.HeartRateEnabled = true;
            ConfigManager.Save(_config);

            _isHrConnected = false;
            try
            {
                _heartRateClient?.Disconnect();
                _heartRateClient?.Dispose();
            }
            catch { }
            _heartRateClient = null;

            // バックグラウンド接続試行が進行中の場合は完了を少し待つ
            for (int i = 0; i < 40 && Volatile.Read(ref _isHrConnecting) != 0; i++)
            {
                await Task.Delay(50);
            }

            Log($"[HRM] Target Heart Rate device set to {name} ({macAddress:X}). Connecting...");
            bool res = await ConnectConfiguredHeartRateAsync(isBackgroundRetry: false);
            PushCurrentSnapshot();
            return res;
        }

        public void DisconnectHeartRateSensor()
        {
            _config.HeartRateSourceMacAddress = 0;
            _config.HeartRateSourceName = "";
            ConfigManager.Save(_config);

            try
            {
                _heartRateClient?.Disconnect();
                _heartRateClient?.Dispose();
            }
            catch { }
            _heartRateClient = null;

            _isHrConnected = false;
            _hrStatus = "Disconnected";
            _currentHeartRate = 0.0;
            Log("[HRM] Heart Rate Monitor disconnected and unconfigured.");
            PushCurrentSnapshot();
        }

        public async Task<bool> ConnectConfiguredHeartRateAsync(bool isBackgroundRetry = false)
        {
            if (_isDisposed) return false;

            if (!IsHeartRateConfigured)
            {
                _hrStatus = "Not Configured";
                PushCurrentSnapshot();
                return false;
            }

            if (_isHrConnected && _heartRateClient != null && _heartRateClient.IsConnected)
            {
                return true;
            }

            if (Interlocked.CompareExchange(ref _isHrConnecting, 1, 0) != 0)
            {
                return false;
            }

            _lastHrConnectAttemptUtc = DateTime.UtcNow;

            try
            {
                try
                {
                    _heartRateClient?.Disconnect();
                    _heartRateClient?.Dispose();
                }
                catch { }

                var client = new HeartRateClient();
                _heartRateClient = client;

                string displayName = !string.IsNullOrEmpty(_config.HeartRateSourceName)
                    ? _config.HeartRateSourceName
                    : $"{_config.HeartRateSourceMacAddress:X}";

                if (!isBackgroundRetry)
                {
                    client.OnStatusMessage += msg => Log(msg);
                }
                else
                {
                    client.OnStatusMessage += msg =>
                    {
                        if (msg.Contains("connected successfully") || msg.Contains("Found HRM") || msg.Contains("Found paired"))
                        {
                            Log(msg);
                        }
                    };
                }

                client.OnHeartRateReceived += hr =>
                {
                    if (_heartRateClient != client) return;
                    _currentHeartRate = hr;
                    if (!_isHrConnected && hr > 0)
                    {
                        _isHrConnected = true;
                        string devName = !string.IsNullOrEmpty(_config.HeartRateSourceName)
                            ? _config.HeartRateSourceName
                            : $"{_config.HeartRateSourceMacAddress:X}";
                        _hrStatus = $"Connected ({devName})";
                        PushCurrentSnapshot();
                    }
                    else if ((DateTime.UtcNow - _lastPacketTime).TotalMilliseconds >= 500)
                    {
                        PushCurrentSnapshot();
                    }
                };

                client.OnConnectionStateChanged += connected =>
                {
                    if (_heartRateClient != client) return;
                    _isHrConnected = connected;
                    string devName = !string.IsNullOrEmpty(_config.HeartRateSourceName)
                        ? _config.HeartRateSourceName
                        : $"{_config.HeartRateSourceMacAddress:X}";
                    if (connected)
                    {
                        _hrStatus = $"Connected ({devName})";
                    }
                    else
                    {
                        _currentHeartRate = 0.0;
                        _hrStatus = IsHeartRateConfigured ? $"Connecting ({devName})..." : "Disconnected";
                        _lastHrConnectAttemptUtc = DateTime.UtcNow;
                    }
                    PushCurrentSnapshot();
                };

                _hrStatus = $"Connecting ({displayName})...";
                PushCurrentSnapshot();

                int timeoutMs = isBackgroundRetry ? 12000 : 20000;
                bool connected = await client.ScanAndConnectAsync(timeoutMs, _config.HeartRateSourceMacAddress, _config.HeartRateSourceName);

                if (_heartRateClient != client)
                {
                    return _isHrConnected;
                }

                _isHrConnected = connected;
                if (connected)
                {
                    bool configChanged = false;
                    if (client.BluetoothAddress != 0 && _config.HeartRateSourceMacAddress != client.BluetoothAddress)
                    {
                        _config.HeartRateSourceMacAddress = client.BluetoothAddress;
                        configChanged = true;
                    }
                    if (string.IsNullOrWhiteSpace(_config.HeartRateSourceName) &&
                        !string.IsNullOrWhiteSpace(client.DeviceName) &&
                        client.DeviceName != "None" &&
                        client.DeviceName != "Heart Rate Monitor")
                    {
                        _config.HeartRateSourceName = client.DeviceName;
                        displayName = _config.HeartRateSourceName;
                        configChanged = true;
                    }
                    if (configChanged)
                    {
                        ConfigManager.Save(_config);
                    }

                    _hrStatus = $"Connected ({displayName})";
                    Log($"[HRM] Heart Rate Monitor connected: {displayName}.");
                    PushCurrentSnapshot();
                    return true;
                }
                else
                {
                    _hrStatus = IsHeartRateConfigured ? $"Waiting ({displayName})..." : "Connection Failed";
                    PushCurrentSnapshot();
                    return false;
                }
            }
            catch (Exception ex)
            {
                if (!isBackgroundRetry)
                {
                    Log($"[HRM-ERR] Connection error: {ex.Message}");
                }
                _hrStatus = "Error";
                PushCurrentSnapshot();
                return false;
            }
            finally
            {
                _lastHrConnectAttemptUtc = DateTime.UtcNow;
                Interlocked.Exchange(ref _isHrConnecting, 0);
            }
        }

        public async Task<bool> ConnectControllerAsync(ulong macAddress, string name)
        {
            DisposeControllerClient();

            _config.ControllerSourceMacAddress = macAddress;
            _config.ControllerSourceName = name;
            _config.ControllerEnabled = true;
            ConfigManager.Save(_config);

            Log($"[OBC] Target OpenBikeControl controller set to {name} ({macAddress:X}). Connecting...");
            bool res = await ConnectConfiguredControllerAsync();
            PushCurrentSnapshot();
            return res;
        }

        public void DisconnectController()
        {
            DisposeControllerClient();

            _controllerStatus = "Disconnected";
            _config.ControllerSourceMacAddress = 0;
            _config.ControllerSourceName = "";
            ConfigManager.Save(_config);
            Log("[OBC] OpenBikeControl controller disconnected and unconfigured.");
            PushCurrentSnapshot();
        }

        public async Task<bool> ConnectConfiguredControllerAsync()
        {
            try
            {
                if (!_config.ControllerEnabled || _config.ControllerSourceMacAddress == 0)
                {
                    _controllerStatus = "Not Configured";
                    PushCurrentSnapshot();
                    return false;
                }

                DisposeControllerClient();
                _controllerClient = new OpenBikeControlClient(_controllerMapper.SupportedButtonIds);

                _controllerClient.OnStatusMessage += msg => Log(msg);
                _controllerClient.OnButtonStateReceived += data =>
                {
                    List<ControllerAction> actions;
                    lock (_controllerMapper)
                    {
                        actions = _controllerMapper.ProcessMessage(data);
                    }
                    ApplyControllerActions(actions);
                };
                _controllerClient.OnConnectionStateChanged += connected =>
                {
                    _isControllerConnected = connected;
                    if (!connected)
                    {
                        ReleaseControllerActions();
                    }
                    string devName = string.IsNullOrEmpty(_config.ControllerSourceName) ? $"{_config.ControllerSourceMacAddress:X}" : _config.ControllerSourceName;
                    _controllerStatus = connected ? $"Connected ({devName})" : "Disconnected";
                    PushCurrentSnapshot();
                };

                string displayName = string.IsNullOrEmpty(_config.ControllerSourceName) ? $"{_config.ControllerSourceMacAddress:X}" : _config.ControllerSourceName;
                _controllerStatus = $"Connecting ({displayName})...";
                PushCurrentSnapshot();

                _isControllerConnected = await _controllerClient.ScanAndConnectAsync(20000, _config.ControllerSourceMacAddress);
                if (_isControllerConnected)
                {
                    _controllerStatus = $"Connected ({displayName})";
                    Log($"[OBC] OpenBikeControl controller connected: {displayName}.");
                    PushCurrentSnapshot();
                    return true;
                }
                else
                {
                    _controllerStatus = "Connection Failed";
                    PushCurrentSnapshot();
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log($"[OBC-ERR] Connection error: {ex.Message}");
                _controllerStatus = "Error";
                PushCurrentSnapshot();
                return false;
            }
        }

        private void DisposeControllerClient()
        {
            _controllerClient?.Disconnect();
            _controllerClient?.Dispose();
            _controllerClient = null;
            _isControllerConnected = false;
            ReleaseControllerActions();
        }

        /// <summary>
        /// 切断時に押下中のボタン・ブレーキを解放 (押しっぱなし防止)
        /// </summary>
        private void ReleaseControllerActions()
        {
            List<ControllerAction> actions;
            lock (_controllerMapper)
            {
                actions = _controllerMapper.Reset();
            }
            ApplyControllerActions(actions);
        }

        /// <summary>
        /// コントローラー操作を vJoy ボタン / ブレーキ軸 / アプリ内操作へ反映
        /// </summary>
        private void ApplyControllerActions(List<ControllerAction> actions)
        {
            foreach (var action in actions)
            {
                string target = action.Target;
                if (target.StartsWith("Button", StringComparison.OrdinalIgnoreCase) && int.TryParse(target.Substring(6), out int buttonNumber))
                {
                    _vjoy.SetButton(buttonNumber, action.Pressed);
                    continue;
                }

                if (string.Equals(target, OpenBikeControlMapper.TARGET_BRAKE, StringComparison.OrdinalIgnoreCase))
                {
                    _vjoy.SetBrakeOverride(action.Pressed ? action.Value : 0.0f);
                    continue;
                }

                // 以下のアプリ内操作は押下時のみ実行
                if (!action.Pressed) continue;

                switch (target)
                {
                    case "DifficultyUp":
                    case "DifficultyDown":
                        double delta = target == "DifficultyUp" ? CONTROLLER_DIFFICULTY_STEP : -CONTROLLER_DIFFICULTY_STEP;
                        if (_workoutEngine.IsActive)
                        {
                            // ワークアウト中は目標パワーの強度 (Intensity Bias) を調整
                            SetWorkoutIntensityBias(_workoutEngine.IntensityBias + delta);
                        }
                        else
                        {
                            SetDifficulty(_trainerDifficulty + delta);
                            PushCurrentSnapshot();
                        }
                        break;
                    case "WorkoutSkip":
                        if (_workoutEngine.IsActive) SkipWorkoutStep();
                        break;
                    case "WorkoutPrevious":
                        if (_workoutEngine.IsActive) PreviousWorkoutStep();
                        break;
                    case "WorkoutPause":
                        if (_workoutEngine.IsActive) PauseWorkout();
                        break;
                    case "WorkoutResume":
                        if (_workoutEngine.IsActive) ResumeWorkout();
                        break;
                    default:
                        Log($"[OBC] Unknown button target '{target}' in ControllerButtonMap.");
                        break;
                }
            }
        }

        internal void HandlePacketReceived(ForzaDataPacket packet)
        {
            DateTime now = DateTime.UtcNow;
            double deltaSec = (now - _lastLoopTime).TotalSeconds;
            _lastLoopTime = now;
            if (deltaSec <= 0 || deltaSec > 0.5) deltaSec = 0.016;

            _lastPacketTime = now;
            _lastPacket = packet;

            if (_workoutEngine.IsActive)
            {
                AdvanceWorkoutClock();
            }

            double rawGradePercent = -Math.Tan(packet.Pitch) * 100.0;
            double trueRoadGrade = rawGradePercent;
            if (packet.SpeedKmh > 3.0f)
            {
                trueRoadGrade = rawGradePercent - (packet.AccelerationZ * 0.12) - 0.9;
            }
            else
            {
                trueRoadGrade = 0.0;
            }

            double difficultyGrade = trueRoadGrade * _trainerDifficulty;
            if (trueRoadGrade < 0.0)
            {
                difficultyGrade = trueRoadGrade * (_trainerDifficulty * 0.5);
            }

            double correctedGrade = difficultyGrade;
            if (packet.SpeedKmh <= 3.0f)
            {
                correctedGrade = 0.0;
            }

            if (_strategy is SimulationMappingStrategy simStrategy)
            {
                simStrategy.TrainerSpeedKmh = _trainerSpeedKmh;
                simStrategy.RoadGradePercent = difficultyGrade;
                simStrategy.TrueRoadGradePercent = trueRoadGrade;
            }
            else if (_strategy is ArcadeMappingStrategy arcadeStrategy)
            {
                if (_config.WorkoutUseTargetPowerForThrottle && _workoutEngine.IsActive && _workoutEngine.CurrentTargetWatts > 0)
                {
                    arcadeStrategy.TargetPower = _workoutEngine.CurrentTargetWatts;
                }
                else
                {
                    arcadeStrategy.TargetPower = null;
                }
            }

            ControlOutput control = _strategy.CalculateOutput(_currentPower, packet);
            if (_vjoy.IsAcquired)
            {
                _vjoy.SendInputs(control.Throttle, control.Brake);
            }

            // 勾配フィルタ更新
            _filteredGrade = (_filteredGrade * (1.0 - EMA_ALPHA)) + (correctedGrade * EMA_ALPHA);

            // ゼロ座標およびメニュー画面判定
            // Forza はメニューやポーズ、マップ画面を開くと PositionX/Y/Z がすべて 0 に飛ぶ
            bool isZeroPosition = Math.Abs(packet.PositionX) < 0.0001f && 
                                  Math.Abs(packet.PositionY) < 0.0001f && 
                                  Math.Abs(packet.PositionZ) < 0.0001f;
            bool isPositionValid = packet.IsRaceOn && !isZeroPosition;
            _isLastPositionValid = isPositionValid;

            double pixelX;
            double pixelY;
            double lat;
            double lon;
            float outPosX;
            float outPosY;
            float outPosZ;
            float outYaw;
            bool isFastTravel = false;

            if (isPositionValid)
            {
                // ファストトラベル（テレポート・リセット）判定
                if (_hasValidPosition)
                {
                    float dx = packet.PositionX - _lastValidPositionX;
                    float dy = packet.PositionY - _lastValidPositionY;
                    float dz = packet.PositionZ - _lastValidPositionZ;
                    double horizontalDist = Math.Sqrt(dx * dx + dz * dz);
                    double verticalDist = Math.Abs(dy);

                    // 最高速でも到達不能な距離（時速400km/h = 111m/s相当）
                    double maxAllowedHorizontal = Math.Max(35.0, (packet.SpeedKmh / 3.6) * deltaSec * 3.0 + 15.0);
                    double maxAllowedVertical = Math.Max(4.0, (packet.SpeedKmh / 3.6) * deltaSec * 1.5 + 2.0);

                    if (horizontalDist > maxAllowedHorizontal || (verticalDist > maxAllowedVertical && deltaSec < 0.5))
                    {
                        isFastTravel = true;
                        _isNextPointTeleport = true;
                        Log($"[TELEMETRY] Fast travel detected (Jumped {horizontalDist:F0}m, Ele: {dy:+0.0;-0.0}m). Elevation gain skipped.");
                    }
                }

                // 有効な走行座標
                (pixelX, pixelY) = _coordEngine.WorldToPixel(packet.PositionX, packet.PositionZ);
                (lat, lon) = _coordEngine.WorldToGps(packet.PositionX, packet.PositionZ);

                _lastValidPositionX = packet.PositionX;
                _lastValidPositionY = packet.PositionY;
                _lastValidPositionZ = packet.PositionZ;
                _lastValidYaw = packet.Yaw;
                _lastValidPixelX = pixelX;
                _lastValidPixelY = pixelY;
                _lastValidLat = lat;
                _lastValidLon = lon;
                _hasValidPosition = true;

                outPosX = packet.PositionX;
                outPosY = packet.PositionY;
                outPosZ = packet.PositionZ;
                outYaw = packet.Yaw;

                // 標高トラッカー更新 (ファストトラベル時は獲得標高加算をスキップ)
                _elevationTracker.Update(packet.PositionY, packet.SpeedKmh, _filteredGrade, deltaSec, isFastTravel);

                // オートポーズ判定（車速 >= 1.0 km/h かつ 有効座標 かつ 非ファストトラベル）
                bool isMoving = packet.SpeedKmh >= 1.0f && !isFastTravel;
                _sessionManager.UpdateMovingState(isMoving, deltaSec, _currentPower, packet.SpeedKmh, _config.RiderWeightKg, _currentCadence, _currentHeartRate, _config.MaxHeartRate, _config.RestingHeartRate);

                // セッショントラックポイント記録 (走行中かつ有効座標のみ)
                double currentTargetSpeed = (_strategy as SimulationMappingStrategy)?.TargetSpeedKmh ?? 0.0;
                bool isPtTeleport = _isNextPointTeleport;
                if (_workoutEngine.IsRunning)
                    _sessionManager.SetWorkoutPointContext(_workoutEngine.CurrentTargetWatts, _workoutEngine.CurrentSegmentIndex);
                else
                    _sessionManager.SetWorkoutPointContext(null, null);
                _sessionManager.AddTrackPoint(lat, lon, pixelX, pixelY, _elevationTracker.CurrentElevation, packet.SpeedKmh, currentTargetSpeed, _currentPower, _currentCadence, _currentHeartRate, _filteredGrade, _elevationTracker.TotalDistanceMeters / 1000.0, isPtTeleport);
                if (isPtTeleport) _isNextPointTeleport = false;
            }
            else
            {
                // メニュー中や停止中は移動フラグをfalseにしてオートポーズ
                _sessionManager.UpdateMovingState(false, deltaSec, _currentPower, 0.0, _config.RiderWeightKg, _currentCadence, _currentHeartRate, _config.MaxHeartRate, _config.RestingHeartRate);
                // メニュー中や0,0,0受信時は直前の有効座標を維持して原点ジャンプを防ぐ
                if (_hasValidPosition)
                {
                    outPosX = _lastValidPositionX;
                    outPosY = _lastValidPositionY;
                    outPosZ = _lastValidPositionZ;
                    outYaw = _lastValidYaw;
                    pixelX = _lastValidPixelX;
                    pixelY = _lastValidPixelY;
                    lat = _lastValidLat;
                    lon = _lastValidLon;

                    // 標高が0mに急落して累積標高が崩れないよう、直前標高を維持
                    _elevationTracker.Update(_lastValidPositionY, 0.0f, 0.0, deltaSec);
                }
                else
                {
                    // まだ有効座標を受信していない初期状態
                    (pixelX, pixelY) = _coordEngine.WorldToPixel(packet.PositionX, packet.PositionZ);
                    (lat, lon) = _coordEngine.WorldToGps(packet.PositionX, packet.PositionZ);
                    outPosX = packet.PositionX;
                    outPosY = packet.PositionY;
                    outPosZ = packet.PositionZ;
                    outYaw = packet.Yaw;

                    _elevationTracker.Update(packet.PositionY, 0.0f, 0.0, deltaSec);
                }

                // もし初回スタート地点がまだ記録されていなければ、停止中であっても現在地点をスタート地点として記録
                if (_sessionManager.PointCount == 0 && _hasValidPosition)
                {
                    _sessionManager.AddTrackPoint(lat, lon, pixelX, pixelY, _elevationTracker.CurrentElevation, 0.0, 0.0, _currentPower, _currentCadence, _currentHeartRate, _filteredGrade, 0.0);
                }
            }

            // スマートローラー負荷フィードバック (ワークアウト中はERGモード固定のため勾配送信をスキップ)
            if (_isBleConnected && _ftmsClient != null && _ftmsClient.IsConnected && !_workoutEngine.IsActive)
            {
                // 車両停止中（< 1.0 km/h）またはレース非アクティブ時は負荷をフリー(0.0%)に解放
                bool shouldReleaseLoad = !packet.IsRaceOn || packet.SpeedKmh < 1.0f;
                double effectiveGrade = shouldReleaseLoad ? 0.0 : _filteredGrade;

                double timeDiffMs = (now - _lastSentTime).TotalMilliseconds;
                double gradeDiff = Math.Abs(effectiveGrade - _lastSentGrade);

                // 判定条件:
                // 1. 初回送信 (_lastSentGrade == 999.0)
                // 2. ゼロ復帰 (勾配がほぼ平坦に戻った時、または停止・非レース時)
                // 3. 有意な勾配変化 (800ms以上経過 かつ 0.3%以上の変化)
                // 4. キープアライブ (坂道を走行中、パケット欠落やトレーナータイムアウトを防ぐため3秒ごとに再送)
                bool isZeroReset = (Math.Abs(effectiveGrade) < 0.2 || shouldReleaseLoad) && _lastSentGrade != 0.0 && _lastSentGrade != 999.0;
                bool isSignificantChange = timeDiffMs >= 800 && gradeDiff >= 0.3;
                bool isKeepAlive = timeDiffMs >= 3000 && _lastSentGrade != 999.0;

                if (_lastSentGrade == 999.0 || isSignificantChange || isZeroReset || isKeepAlive)
                {
                    double targetIncline = isZeroReset ? 0.0 : effectiveGrade;

                    // 急激な負荷変化の緩和（最大ステップ ±2.0%/回）※キープアライブやゼロリセット時はステップ制限なし
                    if (!isZeroReset && !isKeepAlive && _lastSentGrade != 999.0)
                    {
                        double maxStep = 2.0;
                        double step = Math.Clamp(effectiveGrade - _lastSentGrade, -maxStep, maxStep);
                        targetIncline = _lastSentGrade + step;
                    }

                    targetIncline = Math.Round(targetIncline, 1);

                    // 仮想ギア比（Simulation モード時: 車速がターゲット速度を下回った際の負荷抜け防止）
                    if (_strategy is SimulationMappingStrategy simStrat)
                    {
                        double targetSpd = simStrat.TargetSpeedKmh;
                        double carSpd = packet.SpeedKmh;
                        if (targetSpd > 10.0 && carSpd < targetSpd * 0.95 && targetIncline > 0.0)
                        {
                            double deficit = 1.0 - (carSpd / targetSpd);
                            double gearMultiplier = Math.Max(0.0, 1.0 - (deficit * 4.0));
                            targetIncline = targetIncline * gearMultiplier;
                        }
                    }

                    // 安全クランプ（難易度を考慮した最大傾斜制限）
                    double maxIncline = 20.0 * _trainerDifficulty;
                    double minIncline = -10.0 * _trainerDifficulty;
                    targetIncline = Math.Clamp(targetIncline, minIncline, maxIncline);
                    targetIncline = Math.Round(targetIncline, 1);

                    // CUI版で実証済みの方式（登坂: シミュレーションパラメータOpCode 0x11、平地・下り: フリーレベル0）で送信
                    _ = _ftmsClient.SendGradeSimulationAsync(targetIncline);

                    // ログ出力（キープアライブ再送時はログ抑制し、勾配変化時またはゼロリセット時のみ出力）
                    if (_lastSentGrade != targetIncline || _lastSentGrade == 999.0)
                    {
                        if (targetIncline <= 0.0)
                        {
                            Log($"[TRAINER] Incline set to FREE (0.0%, Road: {trueRoadGrade:F1}%)");
                        }
                        else
                        {
                            Log($"[TRAINER] Incline sent: {targetIncline:F1}% (Road: {trueRoadGrade:F1}%, Diff: {_trainerDifficulty * 100:F0}%)");
                        }
                    }

                    _lastSentGrade = targetIncline;
                    _lastSentTime = now;
                    _lastSentTimeMS = packet.TimestampMS;
                }
            }

            _lastThrottle = control.Throttle;
            _lastBrake = control.Brake;

            // スナップショット通知
            PushCurrentSnapshot();
        }

        public BridgeStateSnapshot GetCurrentSnapshot()
        {
            double targetSpeedKmh = (_strategy is SimulationMappingStrategy sim) ? sim.TargetSpeedKmh : 0.0;
            bool isTelemetryActive = (DateTime.UtcNow - _lastPacketTime).TotalMilliseconds < 1500;
            var packet = _lastPacket;

            return new BridgeStateSnapshot
            {
                ModeName = _strategy is ArcadeMappingStrategy ? "ARCADE MODE" : "SIMULATION MODE",
                Mode = _strategy is ArcadeMappingStrategy ? 1 : 2,
                BleStatus = _bleStatus,
                ConnectedDeviceName = string.IsNullOrEmpty(_config.PowerSourceName) ? "None" : _config.PowerSourceName,
                IsBleConnected = _isBleConnected,

                IsHrConnected = _isHrConnected,
                HrStatus = _hrStatus,
                ConnectedHrDeviceName = string.IsNullOrEmpty(_config.HeartRateSourceName) ? "None" : _config.HeartRateSourceName,

                IsCadenceConnected = _isCadenceConnected || (_isBleConnected && (_config.PowerSourceType == SensorType.Ftms || _config.PowerSourceType == SensorType.CyclingPower)),
                CadenceStatus = _isCadenceConnected ? _cadenceStatus : (_isBleConnected ? "Connected (内蔵)" : _cadenceStatus),
                ConnectedCadenceDeviceName = !string.IsNullOrEmpty(_config.CadenceSourceName)
                    ? _config.CadenceSourceName
                    : (_isBleConnected ? $"{_config.PowerSourceName} (内蔵)" : "None"),

                IsControllerConnected = _isControllerConnected,
                ControllerStatus = _controllerStatus,
                ConnectedControllerDeviceName = string.IsNullOrEmpty(_config.ControllerSourceName) ? "None" : _config.ControllerSourceName,

                IsVJoyActive = _vjoy.IsAcquired,
                IsTelemetryActive = isTelemetryActive,
                PedalBrakeEnabled = _strategy.PedalBrakeEnabled,
                Difficulty = _trainerDifficulty,
                Ftp = _config.Ftp,
                RiderWeightKg = _config.RiderWeightKg,
                FreerideOverlayEnabled = _config.FreerideOverlayEnabled,
                AutoSwitchProfileOnWorkout = _config.AutoSwitchProfileOnWorkout,
                WorkoutUseTargetPowerForThrottle = _config.WorkoutUseTargetPowerForThrottle,
                CyclingOnlyMetricsEnabled = _config.CyclingOnlyMetricsEnabled,

                Power = _currentPower,
                Wkg = _config.RiderWeightKg > 0 ? Math.Round(_currentPower / _config.RiderWeightKg, 1) : 0.0,
                CaloriesKcal = _sessionManager.CurrentCaloriesKcal,
                Cadence = _currentCadence,
                HeartRate = _currentHeartRate,
                TargetSpeedKmh = targetSpeedKmh,
                CarSpeedKmh = (isTelemetryActive && packet != null) ? packet.SpeedKmh : 0f,
                RawGrade = isTelemetryActive ? _filteredGrade : 0.0,
                SentGrade = _lastSentGrade == 999.0 ? 0.0 : _lastSentGrade,
                Throttle = _lastThrottle,
                Brake = _lastBrake,
                Gear = (isTelemetryActive && packet != null) ? packet.Gear : (byte)0,
                Tss = _sessionManager.GetCurrentTss(_config.Ftp),
                IntensityFactor = _sessionManager.GetCurrentIntensityFactor(_config.Ftp),
                NormalizedPowerWatts = _sessionManager.CurrentNormalizedPowerWatts,

                PositionX = _lastValidPositionX,
                PositionY = _lastValidPositionY,
                PositionZ = _lastValidPositionZ,
                Yaw = _lastValidYaw,
                MapPixelX = _lastValidPixelX,
                MapPixelY = _lastValidPixelY,
                Latitude = _lastValidLat,
                Longitude = _lastValidLon,
                IsPositionValid = isTelemetryActive ? _isLastPositionValid : _hasValidPosition,
                IsTeleport = isTelemetryActive ? _lastIsTeleport : false,

                ElevationMeters = _elevationTracker.CurrentElevation,
                ElevationGainMeters = _elevationTracker.ElevationGain,
                TotalDistanceKm = _elevationTracker.TotalDistanceMeters / 1000.0,

                SessionState = _sessionManager.State.ToString(),
                ElapsedSeconds = _sessionManager.ElapsedTime.TotalSeconds,

                IsWorkoutActive = _workoutEngine.IsActive,
                Workout = (_workoutEngine.IsActive || _workoutEngine.State == "Finished") ? GetWorkoutSnapshot() : null
            };
        }

        public void PushCurrentSnapshot()
        {
            try
            {
                var snapshot = GetCurrentSnapshot();
                OnStateUpdated?.Invoke(snapshot);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PushCurrentSnapshotErr] {ex.Message}");
            }
        }

        private void Log(string message)
        {
            OnLogMessage?.Invoke(message);
        }

        public void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;

            _idleTimer?.Dispose();

            // アプリケーション終了時に有効な走行データがあれば自動保存
            try
            {
                if (_sessionManager.PointCount > 0 || _elevationTracker.TotalDistanceMeters > 0)
                {
                    var summary = _sessionManager.StopAndExport(ActivitiesDirectory, _elevationTracker.TotalDistanceMeters / 1000.0, _elevationTracker.ElevationGain, _config.RiderWeightKg, _config.Ftp, _config.CyclingOnlyMetricsEnabled, _config.MaxHeartRate, _config.RestingHeartRate);
                    if (!string.IsNullOrEmpty(summary.SavedFilePath))
                    {
                        Log($"[SESSION] Auto-saved on exit: {summary.SavedFilePath}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SESSION] Error saving on exit: {ex.Message}");
            }

            _udpReceiver.Stop();
            _vjoy.Dispose();
            _ftmsClient?.Dispose();
            _powerClient?.Dispose();
            _heartRateClient?.Dispose();
            _cadenceClient?.Dispose();
            _controllerClient?.Dispose();
        }
    }
}
