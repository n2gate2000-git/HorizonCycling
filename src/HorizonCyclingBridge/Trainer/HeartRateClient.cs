using System;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading;
using System.Threading.Tasks;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Enumeration;
using Windows.Storage.Streams;

namespace HorizonCyclingBridge.Trainer
{
    /// <summary>
    /// Bluetooth LE Heart Rate Service (0x180D) / Measurement (0x2A37) クライアント
    /// </summary>
    public class HeartRateClient : IDisposable
    {
        public static readonly Guid HEART_RATE_SERVICE_UUID = Guid.Parse("0000180d-0000-1000-8000-00805f9b34fb");
        public static readonly Guid HEART_RATE_MEASUREMENT_CHAR_UUID = Guid.Parse("00002a37-0000-1000-8000-00805f9b34fb");

        private BluetoothLEDevice? _device;
        private GattSession? _gattSession;
        private GattDeviceService? _heartRateService;
        private GattCharacteristic? _heartRateMeasurementChar;
        private BluetoothLEAdvertisementWatcher? _watcher;
        private TaskCompletionSource<bool>? _connectTcs;
        private ulong _targetAddress = 0;
        private string _targetName = string.Empty;
        private int _isConnecting = 0;
        private volatile bool _isCancelled = false;

        public event Action<int>? OnHeartRateReceived;
        public event Action<string>? OnStatusMessage;
        public event Action<bool>? OnConnectionStateChanged;

        public bool IsConnected => _device != null && (_device.ConnectionStatus == BluetoothConnectionStatus.Connected || _heartRateMeasurementChar != null);
        public string DeviceName => _device != null ? (!string.IsNullOrEmpty(_device.Name) ? _device.Name : (!string.IsNullOrEmpty(_targetName) ? _targetName : "Heart Rate Monitor")) : "None";
        public ulong BluetoothAddress => _device?.BluetoothAddress ?? 0;

        /// <summary>
        /// 設定済みの心拍計（直接接続・ペアリング済み検索・Advertisementスキャン）へ接続
        /// </summary>
        public async Task<bool> ScanAndConnectAsync(int timeoutMs = 20000, ulong targetAddress = 0, string? targetName = null)
        {
            if (IsConnected)
            {
                OnStatusMessage?.Invoke("[HRM] Already connected.");
                return true;
            }

            _isCancelled = false;
            _targetAddress = targetAddress;
            _targetName = targetName?.Trim() ?? string.Empty;
            Interlocked.Exchange(ref _isConnecting, 0);
            _connectTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            string targetStr = _targetAddress != 0
                ? (!string.IsNullOrEmpty(_targetName) ? $"{_targetName} ({_targetAddress:X})" : $"{_targetAddress:X}")
                : (!string.IsNullOrEmpty(_targetName) ? _targetName : "any");

            // 1. ターゲットMACアドレスが指定されている場合、まずは直接アドレス指定で即時オープンを試みる
            if (_targetAddress != 0 && !_isCancelled)
            {
                try
                {
                    OnStatusMessage?.Invoke($"[HRM] Probing direct connection to Heart Rate Monitor: {targetStr}...");
                    var directTask = BluetoothLEDevice.FromBluetoothAddressAsync(_targetAddress).AsTask();
                    var completedDirect = await Task.WhenAny(directTask, Task.Delay(3500));
                    if (completedDirect == directTask && !_isCancelled)
                    {
                        var directDevice = await directTask;
                        if (directDevice != null)
                        {
                            bool directSuccess = await SetupServicesAsync(directDevice);
                            if (directSuccess)
                            {
                                return true;
                            }
                            CleanupDeviceOnly();
                        }
                    }
                }
                catch (Exception ex)
                {
                    OnStatusMessage?.Invoke($"[HRM] Direct probe notice: {ex.Message}");
                    CleanupDeviceOnly();
                }
            }

            // 2. OSペアリング済み / 既知の Heart Rate Service デバイス一覧から一致する心拍計を検索して接続試行
            if (!_isCancelled && (_targetAddress != 0 || !string.IsNullOrEmpty(_targetName)))
            {
                try
                {
                    var hrSelector = GattDeviceService.GetDeviceSelectorFromUuid(HEART_RATE_SERVICE_UUID);
                    var hrDevices = await DeviceInformation.FindAllAsync(hrSelector);
                    foreach (var d in hrDevices)
                    {
                        if (_isCancelled) break;
                        try
                        {
                            var bleDevice = await BluetoothLEDevice.FromIdAsync(d.Id);
                            if (bleDevice == null) continue;

                            bool addressMatch = _targetAddress != 0 && bleDevice.BluetoothAddress == _targetAddress;
                            bool nameMatch = !string.IsNullOrEmpty(_targetName) &&
                                             ((!string.IsNullOrEmpty(bleDevice.Name) && string.Equals(bleDevice.Name.Trim(), _targetName, StringComparison.OrdinalIgnoreCase)) ||
                                              (!string.IsNullOrEmpty(d.Name) && string.Equals(d.Name.Trim(), _targetName, StringComparison.OrdinalIgnoreCase)));

                            if (addressMatch || nameMatch)
                            {
                                OnStatusMessage?.Invoke($"[HRM] Found paired/known HRM '{bleDevice.Name}' ({bleDevice.BluetoothAddress:X}). Connecting...");
                                bool pairedSuccess = await SetupServicesAsync(bleDevice);
                                if (pairedSuccess)
                                {
                                    return true;
                                }
                                CleanupDeviceOnly();
                            }
                            else
                            {
                                bleDevice.Dispose();
                            }
                        }
                        catch { }
                    }
                }
                catch (Exception ex)
                {
                    OnStatusMessage?.Invoke($"[HRM] Paired device probe notice: {ex.Message}");
                }
            }

            if (_isCancelled)
            {
                return false;
            }

            // 3. BLE Advertisement Watcher によるアクティブスキャン
            _watcher = new BluetoothLEAdvertisementWatcher
            {
                ScanningMode = BluetoothLEScanningMode.Active
            };

            _watcher.Received += Watcher_Received;
            _watcher.Stopped += Watcher_Stopped;

            OnStatusMessage?.Invoke($"[HRM] Scanning for Heart Rate Monitor (Target: {targetStr})...");
            try
            {
                _watcher.Start();
            }
            catch (Exception ex)
            {
                OnStatusMessage?.Invoke($"[HRM] Failed to start BLE watcher: {ex.Message}");
                StopScanning();
                return false;
            }

            var timeoutTask = Task.Delay(timeoutMs);
            var completedTask = await Task.WhenAny(_connectTcs.Task, timeoutTask);

            if (completedTask == timeoutTask)
            {
                OnStatusMessage?.Invoke("[HRM] Scanning timed out. No Heart Rate Monitor found.");
                StopScanning();
                return false;
            }

            return await _connectTcs.Task;
        }

        private void StopScanning()
        {
            if (_watcher != null)
            {
                try
                {
                    _watcher.Received -= Watcher_Received;
                    _watcher.Stopped -= Watcher_Stopped;
                    _watcher.Stop();
                }
                catch { }
                _watcher = null;
            }
        }

        public static bool IsHeartRateDeviceName(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return false;
            string upperName = name.ToUpperInvariant();
            return upperName.Contains("HR") ||
                   upperName.Contains("HEART") ||
                   upperName.Contains("PULSE") ||
                   upperName.Contains("POLAR") ||
                   upperName.Contains("TICKR") ||
                   upperName.Contains("COOSPO") ||
                   upperName.Contains("MAGENE") ||
                   upperName.Contains("XOSS") ||
                   upperName.Contains("GARMIN") ||
                   upperName.Contains("H10") ||
                   upperName.Contains("H9") ||
                   upperName.Contains("H7") ||
                   upperName.Contains("H64") ||
                   upperName.Contains("H303") ||
                   upperName.Contains("H808") ||
                   upperName.Contains("H603") ||
                   upperName.Contains("OH1") ||
                   upperName.Contains("VERITY") ||
                   upperName.Contains("COROS");
        }

        private bool IsTargetMatch(BluetoothLEAdvertisementReceivedEventArgs args)
        {
            string localName = (args.Advertisement.LocalName ?? string.Empty).Trim();

            if (_targetAddress != 0 || !string.IsNullOrEmpty(_targetName))
            {
                if (_targetAddress != 0 && args.BluetoothAddress == _targetAddress)
                {
                    return true;
                }
                if (!string.IsNullOrEmpty(_targetName) &&
                    !string.IsNullOrEmpty(localName) &&
                    string.Equals(localName, _targetName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                return false;
            }
            else
            {
                bool hasHr = args.Advertisement.ServiceUuids.Any(u => u == HEART_RATE_SERVICE_UUID || u.ToString().StartsWith("0000180d", StringComparison.OrdinalIgnoreCase));
                bool isHrByName = IsHeartRateDeviceName(localName);
                return hasHr || isHrByName;
            }
        }

        private async void Watcher_Received(BluetoothLEAdvertisementWatcher sender, BluetoothLEAdvertisementReceivedEventArgs args)
        {
            if (_isCancelled || IsConnected) return;

            if (!IsTargetMatch(args))
            {
                return;
            }

            // ADV_IND と SCAN_RSP の連続受信による多重接続競合を防止
            if (Interlocked.CompareExchange(ref _isConnecting, 1, 0) != 0)
            {
                return;
            }

            try
            {
                try { _watcher?.Stop(); } catch { }

                string deviceName = !string.IsNullOrEmpty(args.Advertisement.LocalName)
                    ? args.Advertisement.LocalName
                    : (!string.IsNullOrEmpty(_targetName) ? _targetName : "Heart Rate Monitor");
                OnStatusMessage?.Invoke($"[HRM] Found HRM: '{deviceName}' Address: {args.BluetoothAddress:X}");

                var device = await BluetoothLEDevice.FromBluetoothAddressAsync(args.BluetoothAddress);
                if (device != null && !_isCancelled)
                {
                    bool success = await SetupServicesAsync(device);
                    if (success)
                    {
                        StopScanning();
                        _connectTcs?.TrySetResult(true);
                        return;
                    }
                }
                else
                {
                    OnStatusMessage?.Invoke("[HRM] Failed to open Bluetooth device mapping.");
                }
            }
            catch (Exception ex)
            {
                OnStatusMessage?.Invoke($"[HRM] Connection attempt notice: {ex.Message}");
            }

            // 接続試行が失敗した場合でも、タイムアウト時間内であればクリーンアップしてスキャンを再開しリトライする
            CleanupDeviceOnly();

            if (!_isCancelled && _connectTcs != null && !_connectTcs.Task.IsCompleted)
            {
                await Task.Delay(500);
                Interlocked.Exchange(ref _isConnecting, 0);
                if (!_isCancelled && _watcher != null && _connectTcs != null && !_connectTcs.Task.IsCompleted)
                {
                    try
                    {
                        _watcher.Start();
                    }
                    catch { }
                }
            }
            else
            {
                Interlocked.Exchange(ref _isConnecting, 0);
            }
        }

        private void Watcher_Stopped(BluetoothLEAdvertisementWatcher sender, BluetoothLEAdvertisementWatcherStoppedEventArgs args)
        {
            // スキャン一時停止または終了
        }

        private async Task<bool> SetupServicesAsync(BluetoothLEDevice device)
        {
            _device = device;
            string devDisplayName = !string.IsNullOrEmpty(_device.Name)
                ? _device.Name
                : (!string.IsNullOrEmpty(_targetName) ? _targetName : $"{_device.BluetoothAddress:X}");
            OnStatusMessage?.Invoke($"[HRM] Querying GATT Services from {devDisplayName}...");

            try
            {
                // GATT セッションをフィールドで保持し、OSによる自動切断やGCファイナライズによる切断を防止
                _gattSession?.Dispose();
                _gattSession = await GattSession.FromDeviceIdAsync(_device.BluetoothDeviceId);
                if (_gattSession != null)
                {
                    _gattSession.MaintainConnection = true;
                }
            }
            catch { /* non-fatal */ }

            _device.ConnectionStatusChanged -= Device_ConnectionStatusChanged;
            _device.ConnectionStatusChanged += Device_ConnectionStatusChanged;

            GattDeviceService? service = null;
            int serviceRetryCount = 3;
            for (int i = 0; i < serviceRetryCount; i++)
            {
                if (_isCancelled) return false;

                try
                {
                    // Uncached を優先して実機との物理BLEリンク確立とGATTサービス取得を確実に行う
                    var uncachedResult = await _device.GetGattServicesForUuidAsync(HEART_RATE_SERVICE_UUID, BluetoothCacheMode.Uncached);
                    if (uncachedResult.Status == GattCommunicationStatus.Success && uncachedResult.Services.Count > 0)
                    {
                        service = uncachedResult.Services.FirstOrDefault();
                        if (service != null) break;
                    }

                    var cachedResult = await _device.GetGattServicesForUuidAsync(HEART_RATE_SERVICE_UUID, BluetoothCacheMode.Cached);
                    if (cachedResult.Status == GattCommunicationStatus.Success && cachedResult.Services.Count > 0)
                    {
                        service = cachedResult.Services.FirstOrDefault();
                        if (service != null) break;
                    }

                    var allServices = await _device.GetGattServicesAsync(BluetoothCacheMode.Uncached);
                    if (allServices.Status == GattCommunicationStatus.Success)
                    {
                        service = allServices.Services.FirstOrDefault(s =>
                            s.Uuid == HEART_RATE_SERVICE_UUID ||
                            s.Uuid.ToString().StartsWith("0000180d", StringComparison.OrdinalIgnoreCase));
                        if (service != null) break;
                    }
                }
                catch (Exception ex)
                {
                    OnStatusMessage?.Invoke($"[HRM] Service query retry ({i + 1}/{serviceRetryCount}): {ex.Message}");
                }

                if (i < serviceRetryCount - 1)
                {
                    await Task.Delay(350);
                }
            }

            if (service == null)
            {
                OnStatusMessage?.Invoke("[HRM] Failed to acquire Heart Rate GATT service (0x180D).");
                return false;
            }

            // GCによるGattDeviceService解放・自動切断を防ぐためフィールドに保持
            _heartRateService = service;

            GattCharacteristic? hrChar = null;
            int charRetryCount = 3;
            for (int i = 0; i < charRetryCount; i++)
            {
                if (_isCancelled) return false;

                try
                {
                    var charByUuid = await _heartRateService.GetCharacteristicsForUuidAsync(HEART_RATE_MEASUREMENT_CHAR_UUID, BluetoothCacheMode.Uncached);
                    if (charByUuid.Status == GattCommunicationStatus.Success && charByUuid.Characteristics.Count > 0)
                    {
                        hrChar = charByUuid.Characteristics.FirstOrDefault();
                        if (hrChar != null) break;
                    }

                    var charResult = await _heartRateService.GetCharacteristicsAsync(BluetoothCacheMode.Uncached);
                    if (charResult.Status == GattCommunicationStatus.Success && charResult.Characteristics.Count > 0)
                    {
                        hrChar = charResult.Characteristics.FirstOrDefault(c =>
                            c.Uuid == HEART_RATE_MEASUREMENT_CHAR_UUID ||
                            c.Uuid.ToString().StartsWith("00002a37", StringComparison.OrdinalIgnoreCase));
                        if (hrChar != null) break;
                    }

                    var cachedCharResult = await _heartRateService.GetCharacteristicsAsync(BluetoothCacheMode.Cached);
                    if (cachedCharResult.Status == GattCommunicationStatus.Success && cachedCharResult.Characteristics.Count > 0)
                    {
                        hrChar = cachedCharResult.Characteristics.FirstOrDefault(c =>
                            c.Uuid == HEART_RATE_MEASUREMENT_CHAR_UUID ||
                            c.Uuid.ToString().StartsWith("00002a37", StringComparison.OrdinalIgnoreCase));
                        if (hrChar != null) break;
                    }
                }
                catch (Exception ex)
                {
                    OnStatusMessage?.Invoke($"[HRM] Querying characteristics retry ({i + 1}/{charRetryCount}): {ex.Message}");
                }

                OnStatusMessage?.Invoke($"[HRM] Querying characteristics failed. Retrying... ({i + 1}/{charRetryCount})");
                await Task.Delay(350);
            }

            if (hrChar == null)
            {
                OnStatusMessage?.Invoke("[HRM] Heart Rate Measurement characteristic (0x2A37) not found.");
                return false;
            }

            _heartRateMeasurementChar = hrChar;
            _heartRateMeasurementChar.ValueChanged -= HeartRateMeasurementChar_ValueChanged;
            _heartRateMeasurementChar.ValueChanged += HeartRateMeasurementChar_ValueChanged;

            GattCommunicationStatus notifyStatus = GattCommunicationStatus.Unreachable;
            for (int i = 0; i < 3; i++)
            {
                if (_isCancelled) return false;
                try
                {
                    notifyStatus = await _heartRateMeasurementChar.WriteClientCharacteristicConfigurationDescriptorAsync(
                        GattClientCharacteristicConfigurationDescriptorValue.Notify);
                    if (notifyStatus == GattCommunicationStatus.Success)
                    {
                        break;
                    }
                }
                catch (Exception ex)
                {
                    OnStatusMessage?.Invoke($"[HRM] Notify descriptor write retry ({i + 1}/3): {ex.Message}");
                }
                await Task.Delay(300);
            }

            if (notifyStatus == GattCommunicationStatus.Success)
            {
                OnStatusMessage?.Invoke("[HRM] Subscribed to Heart Rate Measurement notifications.");
                OnConnectionStateChanged?.Invoke(true);
                OnStatusMessage?.Invoke($"[HRM] Heart Rate Monitor '{devDisplayName}' connected successfully!");
                return true;
            }
            else
            {
                _heartRateMeasurementChar.ValueChanged -= HeartRateMeasurementChar_ValueChanged;
                _heartRateMeasurementChar = null;
                OnStatusMessage?.Invoke($"[HRM] Failed to enable Notify on Heart Rate Measurement (Status: {notifyStatus}).");
                return false;
            }
        }

        private void HeartRateMeasurementChar_ValueChanged(GattCharacteristic sender, GattValueChangedEventArgs args)
        {
            var reader = DataReader.FromBuffer(args.CharacteristicValue);
            byte[] data = new byte[reader.UnconsumedBufferLength];
            reader.ReadBytes(data);

            int hr = ParseHeartRate(data);
            if (hr > 0)
            {
                OnHeartRateReceived?.Invoke(hr);
            }
        }

        /// <summary>
        /// GATT 0x2A37 Heart Rate Measurement パケットから心拍数(BPM)を解析
        /// </summary>
        public static int ParseHeartRate(byte[] data)
        {
            if (data == null || data.Length < 2) return 0;

            byte flags = data[0];
            bool is16Bit = (flags & 0x01) != 0;

            if (is16Bit)
            {
                if (data.Length < 3) return 0;
                return BitConverter.ToUInt16(data, 1);
            }
            else
            {
                return data[1];
            }
        }

        private void Device_ConnectionStatusChanged(BluetoothLEDevice sender, object args)
        {
            bool connected = sender.ConnectionStatus == BluetoothConnectionStatus.Connected;
            OnStatusMessage?.Invoke($"[HRM] Connection status changed: {sender.ConnectionStatus}");
            OnConnectionStateChanged?.Invoke(connected);
        }

        private void CleanupDeviceOnly()
        {
            if (_heartRateMeasurementChar != null)
            {
                try { _heartRateMeasurementChar.ValueChanged -= HeartRateMeasurementChar_ValueChanged; } catch { }
                _heartRateMeasurementChar = null;
            }

            if (_heartRateService != null)
            {
                try { _heartRateService.Dispose(); } catch { }
                _heartRateService = null;
            }

            if (_gattSession != null)
            {
                try { _gattSession.Dispose(); } catch { }
                _gattSession = null;
            }

            if (_device != null)
            {
                try
                {
                    _device.ConnectionStatusChanged -= Device_ConnectionStatusChanged;
                    _device.Dispose();
                }
                catch { }
                _device = null;
            }
        }

        public void Disconnect()
        {
            _isCancelled = true;
            StopScanning();
            _connectTcs?.TrySetResult(false);
            CleanupDeviceOnly();
            OnConnectionStateChanged?.Invoke(false);
            OnStatusMessage?.Invoke("[HRM] Disconnected and cleaned up Heart Rate sessions.");
        }

        public void Dispose()
        {
            Disconnect();
        }
    }
}
