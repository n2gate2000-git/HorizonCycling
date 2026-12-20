/**
 * HorizonCycling Studio - Frontend Controller & C# Bridge Interop
 */

document.addEventListener('DOMContentLoaded', () => {
  // マップとチャートの初期化
  const mapTracker = new LiveMapTracker('mapView');
  mapTracker.init();

  const elevationChart = new ElevationProfileChart('elevationChart');
  elevationChart.init();

  const historyController = new SessionHistoryController();
  historyController.init();
  window.historyController = historyController;

  const calendarController = new ActivityCalendarController();
  calendarController.init();
  window.calendarController = calendarController;

  // DOM要素の参照
  const powerVal = document.getElementById('powerVal');
  const wkgVal = document.getElementById('wkgVal');
  const powerZoneIndicator = document.getElementById('powerZoneIndicator');
  const carSpeedVal = document.getElementById('carSpeedVal');
  const targetSpeedVal = document.getElementById('targetSpeedVal');
  const gradeVal = document.getElementById('gradeVal');
  const sentGradeSub = document.getElementById('sentGradeSub');
  const elevationVal = document.getElementById('elevationVal');
  const gainSub = document.getElementById('gainSub');
  const hrVal = document.getElementById('hrVal');
  const hrSub = document.getElementById('hrSub');
  const hrIcon = document.getElementById('hrIcon');
  const hrZoneBadge = document.getElementById('hrZoneBadge');
  const hrZoneBars = document.getElementById('hrZoneBars');
  const profHrZoneBadge = document.getElementById('profHrZoneBadge');
  const cadenceVal = document.getElementById('cadenceVal');
  const gearVal = document.getElementById('gearVal');
  const distVal = document.getElementById('distVal');
  const calSub = document.getElementById('calSub');
  const throttleBar = document.getElementById('throttleBar');
  const throttleVal = document.getElementById('throttleVal');
  const brakeBar = document.getElementById('brakeBar');
  const brakeVal = document.getElementById('brakeVal');

  // ヘッダー / セッション
  const btnRecord = document.getElementById('btnRecord');
  const recText = document.getElementById('recText');
  const sessionTimer = document.getElementById('sessionTimer');
  const autoPauseBadge = document.getElementById('autoPauseBadge');
  const modeSelect = document.getElementById('modeSelect');
  const btnFinishSession = document.getElementById('btnFinishSession');

  // マップコントロール
  const btnFollowCar = document.getElementById('btnFollowCar');
  const btnTogglePins = document.getElementById('btnTogglePins');
  const btnCalibrate = document.getElementById('btnCalibrate');
  const calibrationBanner = document.getElementById('calibrationBanner');
  const btnCancelCalibrate = document.getElementById('btnCancelCalibrate');
  const btnResetView = document.getElementById('btnResetView');
  const btnClearTrack = document.getElementById('btnClearTrack');
  const coordDisplay = document.getElementById('coordDisplay');

  // プロファイル統計・コントロール
  const profCurEle = document.getElementById('profCurEle');
  const profSpeed = document.getElementById('profSpeed');
  const profPower = document.getElementById('profPower');
  const profHr = document.getElementById('profHr');
  const profEleGain = document.getElementById('profEleGain');
  const profEleLoss = document.getElementById('profEleLoss');
  const profDist = document.getElementById('profDist');
  const profCal = document.getElementById('profCal');
  const profTss = document.getElementById('profTss');
  const btnProfileRecent = document.getElementById('btnProfileRecent');
  const btnProfileAll = document.getElementById('btnProfileAll');
  const profileRecentGroup = document.getElementById('profileRecentGroup');
  const selectProfileRecentDistance = document.getElementById('selectProfileRecentDistance');
  const settingProfileRecentDistance = document.getElementById('settingProfileRecentDistance');

  // ステータスフッター
  const bleDot = document.getElementById('bleDot');
  const bleText = document.getElementById('bleText');
  const cadDot = document.getElementById('cadDot');
  const cadText = document.getElementById('cadText');
  const cadStatusContainer = document.getElementById('cadStatusContainer');
  const hrDot = document.getElementById('hrDot');
  const hrText = document.getElementById('hrText');
  const hrStatusContainer = document.getElementById('hrStatusContainer');
  const ctrlDot = document.getElementById('ctrlDot');
  const ctrlText = document.getElementById('ctrlText');
  const ctrlStatusContainer = document.getElementById('ctrlStatusContainer');
  const udpDot = document.getElementById('udpDot');
  const udpText = document.getElementById('udpText');
  const vjoyDot = document.getElementById('vjoyDot');
  const vjoyText = document.getElementById('vjoyText');
  const saveToast = document.getElementById('saveToast');
  const btnOpenFolder = document.getElementById('btnOpenFolder');
  const appVersion = document.getElementById('appVersion');

  // ログ
  const logConsole = document.getElementById('logConsole');
  const btnClearLogs = document.getElementById('btnClearLogs');

  // 設定モーダル & 言語
  const btnLangToggle = document.getElementById('btnLangToggle');
  const settingLanguage = document.getElementById('settingLanguage');
  const btnSettings = document.getElementById('btnSettings');
  const settingsModal = document.getElementById('settingsModal');
  const btnCloseSettings = document.getElementById('btnCloseSettings');
  const btnSaveSettings = document.getElementById('btnSaveSettings');
  const settingDifficulty = document.getElementById('settingDifficulty');
  const settingDifficultyVal = document.getElementById('settingDifficultyVal');
  const diffPresetBtns = document.querySelectorAll('.btn-diff-preset');
  const settingFtp = document.getElementById('settingFtp');
  const settingWeight = document.getElementById('settingWeight');
  const settingPedalBrake = document.getElementById('settingPedalBrake');
  const settingFreerideOverlay = document.getElementById('settingFreerideOverlay');
  const settingCyclingOnlyMetrics = document.getElementById('settingCyclingOnlyMetrics');
  const settingAutoSwitchProfile = document.getElementById('settingAutoSwitchProfile');
  const settingWorkoutTargetPowerThrottle = document.getElementById('settingWorkoutTargetPowerThrottle');
  window.isAutoSwitchProfileEnabled = () => settingAutoSwitchProfile ? settingAutoSwitchProfile.checked : false;
  let lastIsWorkoutActive = false;
  const settingMapScale = document.getElementById('settingMapScale');
  const settingMapScaleVal = document.getElementById('settingMapScaleVal');
  const settingInvertZ = document.getElementById('settingInvertZ');
  const btnResetMapOrigin = document.getElementById('btnResetMapOrigin');

  // x360ce コントローラー設定要素
  const settingAutoLaunchX360ce = document.getElementById('settingAutoLaunchX360ce');
  const settingX360cePath = document.getElementById('settingX360cePath');
  const btnBrowseX360ce = document.getElementById('btnBrowseX360ce');
  const btnTestLaunchX360ce = document.getElementById('btnTestLaunchX360ce');
  const x360ceStatusText = document.getElementById('x360ceStatusText');

  // Forza Horizon 設定要素
  const settingAutoLaunchForza = document.getElementById('settingAutoLaunchForza');
  const settingForzaPath = document.getElementById('settingForzaPath');
  const btnBrowseForza = document.getElementById('btnBrowseForza');
  const btnTestLaunchForza = document.getElementById('btnTestLaunchForza');
  const forzaStatusText = document.getElementById('forzaStatusText');

  // BLE センサー設定要素 (スマートローラー)
  const bleStatusContainer = document.getElementById('bleStatusContainer');
  const btnScanBle = document.getElementById('btnScanBle');
  const currentDeviceText = document.getElementById('currentDeviceText');
  const bleScanningIndicator = document.getElementById('bleScanningIndicator');
  const bleDeviceList = document.getElementById('bleDeviceList');
  const btnConnectBle = document.getElementById('btnConnectBle');
  const bleConnectStatus = document.getElementById('bleConnectStatus');

  // ケイデンス / パワーメーター設定要素 (Magene PES-P505 等)
  const btnScanCad = document.getElementById('btnScanCad');
  const currentCadDeviceText = document.getElementById('currentCadDeviceText');
  const btnDisconnectCad = document.getElementById('btnDisconnectCad');
  const cadScanningIndicator = document.getElementById('cadScanningIndicator');
  const cadDeviceList = document.getElementById('cadDeviceList');
  const btnConnectCad = document.getElementById('btnConnectCad');
  const cadConnectStatus = document.getElementById('cadConnectStatus');
  const settingPreferPowerMeter = document.getElementById('settingPreferPowerMeter');

  // 心拍計設定要素
  const btnScanHr = document.getElementById('btnScanHr');
  const currentHrDeviceText = document.getElementById('currentHrDeviceText');
  const btnDisconnectHr = document.getElementById('btnDisconnectHr');
  const hrScanningIndicator = document.getElementById('hrScanningIndicator');
  const hrDeviceList = document.getElementById('hrDeviceList');
  const btnConnectHr = document.getElementById('btnConnectHr');
  const hrConnectStatus = document.getElementById('hrConnectStatus');
  const settingMaxHr = document.getElementById('settingMaxHr');

  // OpenBikeControl コントローラー設定要素
  const btnScanCtrl = document.getElementById('btnScanCtrl');
  const currentCtrlDeviceText = document.getElementById('currentCtrlDeviceText');
  const btnDisconnectCtrl = document.getElementById('btnDisconnectCtrl');
  const ctrlScanningIndicator = document.getElementById('ctrlScanningIndicator');
  const ctrlDeviceList = document.getElementById('ctrlDeviceList');
  const btnConnectCtrl = document.getElementById('btnConnectCtrl');
  const ctrlConnectStatus = document.getElementById('ctrlConnectStatus');
  const settingRestingHr = document.getElementById('settingRestingHr');

  let currentFtp = 200;
  let currentRiderWeight = 70.0;
  let currentMaxHr = 190;
  let currentRestingHr = 60;
  let lastSavedFilePath = '';
  let selectedBleDevice = null;
  let selectedCadDevice = null;
  let selectedHrDevice = null;
  let selectedCtrlDevice = null;

  // 心拍ゾーン判定共通ヘルパー (カルボーネン法 / HRR 予備心拍数基準)
  window.getHrZone = function(hr, maxHr = currentMaxHr, restingHr = currentRestingHr) {
    if (!hr || hr <= 0) {
      return { zone: 0, pct: 0, name: '未計測', shortName: 'Z0', color: '#64748b' };
    }
    let pct = 0;
    if (restingHr > 0 && maxHr > restingHr) {
      const hrr = maxHr - restingHr;
      pct = ((hr - restingHr) / hrr) * 100;
    } else {
      pct = (hr / maxHr) * 100;
    }

    const isEn = window.i18n && window.i18n.getLanguage() === 'en';
    if (pct >= 90) {
      return { zone: 5, pct: Math.round(pct), name: isEn ? 'Anaerobic' : '無酸素/最大', shortName: 'Z5', color: '#ef4444' };
    } else if (pct >= 80) {
      return { zone: 4, pct: Math.round(pct), name: isEn ? 'Threshold' : '乳酸閾値', shortName: 'Z4', color: '#f97316' };
    } else if (pct >= 70) {
      return { zone: 3, pct: Math.round(pct), name: isEn ? 'Tempo' : 'テンポ', shortName: 'Z3', color: '#eab308' };
    } else if (pct >= 60) {
      return { zone: 2, pct: Math.round(pct), name: isEn ? 'Endurance' : '有酸素', shortName: 'Z2', color: '#22c55e' };
    } else {
      return { zone: 1, pct: Math.max(0, Math.round(pct)), name: isEn ? 'Recovery' : '回復', shortName: 'Z1', color: '#38bdf8' };
    }
  };

  // 各ゾーンの心拍数範囲 (bpm) 取得ヘルパー
  window.getHrZoneRanges = function(maxHr = currentMaxHr, restingHr = currentRestingHr) {
    const isEn = window.i18n && window.i18n.getLanguage() === 'en';
    const calc = (pct) => {
      if (restingHr > 0 && maxHr > restingHr) {
        return Math.round(restingHr + (maxHr - restingHr) * (pct / 100));
      }
      return Math.round(maxHr * (pct / 100));
    };
    return [
      { zone: 1, name: isEn ? 'Recovery' : '回復', shortName: 'Z1', min: restingHr > 0 ? restingHr : calc(50), max: calc(60) - 1, color: '#38bdf8' },
      { zone: 2, name: isEn ? 'Endurance' : '有酸素', shortName: 'Z2', min: calc(60), max: calc(70) - 1, color: '#22c55e' },
      { zone: 3, name: isEn ? 'Tempo' : 'テンポ', shortName: 'Z3', min: calc(70), max: calc(80) - 1, color: '#eab308' },
      { zone: 4, name: isEn ? 'Threshold' : '乳酸閾値', shortName: 'Z4', min: calc(80), max: calc(90) - 1, color: '#f97316' },
      { zone: 5, name: isEn ? 'Anaerobic' : '無酸素/最大', shortName: 'Z5', min: calc(90), max: maxHr, color: '#ef4444' }
    ];
  };

  // パワーゾーン判定共通ヘルパー (コーガン方式 7段階パワーゾーン / FTP基準)
  window.getPowerZone = function(power, ftp = currentFtp) {
    const isEn = window.i18n && window.i18n.getLanguage() === 'en';
    if (!power || power <= 0) {
      return { zone: 0, pct: 0, name: isEn ? 'No Power' : '未出力', shortName: 'Z0', color: '#64748b' };
    }
    const safeFtp = (ftp && ftp > 0) ? ftp : 200;
    const ratio = power / safeFtp;
    const pct = Math.round(ratio * 100);

    if (ratio >= 1.50) {
      return { zone: 7, pct, name: isEn ? 'Neuromuscular' : '神経筋', shortName: 'Z7', color: '#a855f7' };
    } else if (ratio >= 1.20) {
      return { zone: 6, pct, name: isEn ? 'Anaerobic' : '無酸素', shortName: 'Z6', color: '#ef4444' };
    } else if (ratio >= 1.05) {
      return { zone: 5, pct, name: 'VO2Max', shortName: 'Z5', color: '#f97316' };
    } else if (ratio >= 0.90) {
      return { zone: 4, pct, name: isEn ? 'Threshold' : '乳酸閾値', shortName: 'Z4', color: '#eab308' };
    } else if (ratio >= 0.75) {
      return { zone: 3, pct, name: isEn ? 'Tempo' : 'テンポ', shortName: 'Z3', color: '#10b981' };
    } else if (ratio >= 0.55) {
      return { zone: 2, pct, name: isEn ? 'Endurance' : '有酸素', shortName: 'Z2', color: '#3b82f6' };
    } else {
      return { zone: 1, pct, name: isEn ? 'Recovery' : '回復', shortName: 'Z1', color: '#64748b' };
    }
  };

  // 各パワーゾーンのワット範囲 (W) 取得ヘルパー (コーガン方式 7段階)
  window.getPowerZoneRanges = function(ftp = currentFtp) {
    const isEn = window.i18n && window.i18n.getLanguage() === 'en';
    const safeFtp = (ftp && ftp > 0) ? ftp : 200;
    const calc = (pct) => Math.round(safeFtp * (pct / 100));
    return [
      { zone: 1, name: isEn ? 'Recovery' : '回復', shortName: 'Z1', min: 1, max: Math.max(1, calc(55) - 1), thresholdWatts: calc(55), pctText: '<55%', color: '#64748b' },
      { zone: 2, name: isEn ? 'Endurance' : '有酸素', shortName: 'Z2', min: calc(55), max: Math.max(calc(55), calc(75) - 1), pctText: '55-74%', color: '#3b82f6' },
      { zone: 3, name: isEn ? 'Tempo' : 'テンポ', shortName: 'Z3', min: calc(75), max: Math.max(calc(75), calc(90) - 1), pctText: '75-89%', color: '#10b981' },
      { zone: 4, name: isEn ? 'Threshold' : '乳酸閾値', shortName: 'Z4', min: calc(90), max: Math.max(calc(90), calc(105) - 1), pctText: '90-104%', color: '#eab308' },
      { zone: 5, name: 'VO2Max', shortName: 'Z5', min: calc(105), max: Math.max(calc(105), calc(120) - 1), pctText: '105-119%', color: '#f97316' },
      { zone: 6, name: isEn ? 'Anaerobic' : '無酸素', shortName: 'Z6', min: calc(120), max: Math.max(calc(120), calc(150) - 1), pctText: '120-149%', color: '#ef4444' },
      { zone: 7, name: isEn ? 'Neuromuscular' : '神経筋', shortName: 'Z7', min: calc(150), max: null, pctText: '150%+', color: '#a855f7' }
    ];
  };

  // タブ切り替え処理
  const tabButtons = document.querySelectorAll('.tab-btn');
  const tabContents = document.querySelectorAll('.tab-content');

  tabButtons.forEach(btn => {
    btn.addEventListener('click', () => {
      const targetTabId = btn.dataset.tab;

      tabButtons.forEach(b => b.classList.remove('active'));
      tabContents.forEach(c => c.classList.remove('active'));

      btn.classList.add('active');
      const targetContent = document.getElementById(targetTabId);
      if (targetContent) {
        targetContent.classList.add('active');
      }

      // マップタブが表示されたらリサイズを通知
      if (targetTabId === 'tabMap' && mapTracker.map) {
        setTimeout(() => mapTracker.map.invalidateSize(), 50);
      }
      // 走行プロファイルタブが表示されたらリサイズと再描画
      if (targetTabId === 'tabElevation' && elevationChart.chart) {
        setTimeout(() => {
          elevationChart.chart.resize();
          elevationChart.renderChart();
        }, 50);
      }
      // 走行履歴タブが表示されたらリサイズと最新一覧の更新
      if (targetTabId === 'tabHistory') {
        const curScale = parseFloat(settingMapScale.value);
        if (curScale) {
          historyController.setMapConfig({
            mapScale: curScale,
            invertZ: settingInvertZ.checked
          });
        }
        historyController.invalidateSize();
        historyController.refreshList();
      }
      // カレンダータブが表示されたら再描画と最新一覧取得
      if (targetTabId === 'tabCalendar') {
        calendarController.render();
        historyController.refreshList();
      }
    });
  });

  function switchToTab(tabId) {
    const btn = document.querySelector(`.tab-btn[data-tab="${tabId}"]`);
    if (btn) {
      btn.click();
    }
  }
  window.switchToTab = switchToTab;

  // C# へのメッセージ送信ヘルパー
  function postMessageToHost(action, payload = {}) {
    if (window.chrome && window.chrome.webview) {
      window.chrome.webview.postMessage({ action, ...payload });
    } else {
      console.log('[DevWebMessage]', action, payload);
    }
  }

  // UI イベントリスナー
  modeSelect.addEventListener('change', (e) => {
    postMessageToHost('setMode', { mode: parseInt(e.target.value) });
  });

  // 難易度 (Trainer Difficulty) UI更新ヘルパー
  function updateDifficultyUI(val, sendToHost = true) {
    if (settingDifficulty) settingDifficulty.value = val;
    if (settingDifficultyVal) settingDifficultyVal.textContent = `${val}%`;
    if (diffPresetBtns) {
      diffPresetBtns.forEach(btn => {
        const btnVal = parseInt(btn.dataset.diff);
        btn.classList.toggle('active', btnVal === val);
      });
    }
    if (sendToHost) {
      postMessageToHost('setDifficulty', { difficulty: val / 100.0 });
    }
  }

  if (settingDifficulty) {
    settingDifficulty.addEventListener('input', (e) => {
      const val = parseInt(e.target.value);
      updateDifficultyUI(val, true);
    });
  }

  if (diffPresetBtns) {
    diffPresetBtns.forEach(btn => {
      btn.addEventListener('click', () => {
        const val = parseInt(btn.dataset.diff);
        updateDifficultyUI(val, true);
      });
    });
  }

  btnRecord.addEventListener('click', () => {
    const isRecording = btnRecord.classList.contains('recording');
    if (!isRecording) {
      postMessageToHost('startSession');
    } else {
      postMessageToHost('pauseSession');
    }
  });

  btnFinishSession.addEventListener('click', () => {
    if (confirm('現在の走行セッションを終了し、GPXログを保存しますか？')) {
      postMessageToHost('stopSession');
    }
  });

  // 走行プロファイル表示切り替え（直近 / 全走行距離）
  if (profileRecentGroup && btnProfileAll) {
    profileRecentGroup.addEventListener('click', (e) => {
      if (e.target === selectProfileRecentDistance) return;
      profileRecentGroup.classList.add('active');
      if (btnProfileRecent) btnProfileRecent.classList.add('active');
      btnProfileAll.classList.remove('active');
      elevationChart.setViewMode('recent');
    });

    btnProfileAll.addEventListener('click', () => {
      profileRecentGroup.classList.remove('active');
      if (btnProfileRecent) btnProfileRecent.classList.remove('active');
      btnProfileAll.classList.add('active');
      elevationChart.setViewMode('all');
    });
  }

  // 直近距離セレクト変更 (100m〜1000m)
  if (selectProfileRecentDistance) {
    selectProfileRecentDistance.addEventListener('change', (e) => {
      const dist = parseInt(e.target.value) || 200;
      elevationChart.setRecentDistance(dist);
      elevationChart.setViewMode('recent');
      if (profileRecentGroup) profileRecentGroup.classList.add('active');
      if (btnProfileRecent) btnProfileRecent.classList.add('active');
      if (btnProfileAll) btnProfileAll.classList.remove('active');
      if (settingProfileRecentDistance) settingProfileRecentDistance.value = dist.toString();
      postMessageToHost('setProfileRecentDistance', { distance: dist });
    });
  }

  function updateMapButtonsText() {
    if (btnFollowCar) {
      btnFollowCar.textContent = window.i18n.t('map.followCar', { state: mapTracker.followCar ? 'ON' : 'OFF' });
    }
    if (btnTogglePins) {
      btnTogglePins.textContent = window.i18n.t('map.pins', { state: mapTracker.showPins ? 'ON' : 'OFF' });
    }
  }

  btnFollowCar.addEventListener('click', () => {
    mapTracker.followCar = !mapTracker.followCar;
    btnFollowCar.classList.toggle('active', mapTracker.followCar);
    updateMapButtonsText();
  });

  btnTogglePins.addEventListener('click', () => {
    const isVisible = mapTracker.togglePins();
    btnTogglePins.classList.toggle('active', isVisible);
    updateMapButtonsText();
  });

  // 言語切り替えボタン (ヘッダー)
  if (btnLangToggle) {
    btnLangToggle.addEventListener('click', () => {
      const current = window.i18n.getLanguage();
      const next = current === 'en' ? 'ja' : 'en';
      window.i18n.setLanguage(next);
      if (settingLanguage) settingLanguage.value = next;
      postMessageToHost('setLanguage', { language: next });
    });
  }

  // 言語選択セレクトボックス (設定モーダル)
  if (settingLanguage) {
    settingLanguage.addEventListener('change', () => {
      const next = settingLanguage.value;
      window.i18n.setLanguage(next);
      postMessageToHost('setLanguage', { language: next });
    });
  }

  window.addEventListener('languageChanged', () => {
    updateMapButtonsText();
    if (window.calendarController) {
      window.calendarController.render();
    }
  });

  // キャリブレーション（位置合わせモード）
  function endCalibration() {
    btnCalibrate.classList.remove('calibrating');
    calibrationBanner.classList.add('hidden');
    mapTracker.setCalibrationMode(false, null);
  }

  btnCalibrate.addEventListener('click', () => {
    const isCalibrating = btnCalibrate.classList.contains('calibrating');
    if (isCalibrating) {
      endCalibration();
    } else {
      btnCalibrate.classList.add('calibrating');
      calibrationBanner.classList.remove('hidden');
      mapTracker.setCalibrationMode(true, (px, py) => {
        postMessageToHost('calibrateMap', { pixelX: px, pixelY: py });
        appendLog(`[MAP] 🎯 位置合わせ実行: 地図位置 (${Math.round(px)}, ${Math.round(py)}) に自車を吸着しました`);
        endCalibration();
      });
    }
  });

  btnCancelCalibrate.addEventListener('click', () => {
    endCalibration();
  });

  btnResetView.addEventListener('click', () => {
    mapTracker.resetView();
  });

  btnClearTrack.addEventListener('click', () => {
    mapTracker.clearTrack();
    elevationChart.reset();
    gainSub.textContent = '獲得標高: +0 m';
    if (profEleGain) profEleGain.textContent = '+0 m';
    if (profDist) profDist.textContent = '0.00 km';
    postMessageToHost('clearTrack');
    appendLog('[TRACK] 🧹 軌跡をクリアし、前セッションを保存して新しい記録を開始しました');
  });

  btnClearLogs.addEventListener('click', () => {
    logConsole.innerHTML = '';
  });

  // 設定モーダル
  btnSettings.addEventListener('click', () => {
    if (settingProfileRecentDistance && selectProfileRecentDistance) {
      settingProfileRecentDistance.value = selectProfileRecentDistance.value;
    }
    settingsModal.classList.remove('hidden');
  });

  btnCloseSettings.addEventListener('click', () => {
    settingsModal.classList.add('hidden');
  });

  // スライダー変更時の数値表示更新
  function updatePresetButtons(scaleVal) {
    document.querySelectorAll('.btn-preset').forEach(btn => {
      const pScale = parseFloat(btn.dataset.scale);
      btn.classList.toggle('active', Math.abs(pScale - scaleVal) < 0.0015);
    });
  }

  settingMapScale.addEventListener('input', (e) => {
    const val = parseFloat(e.target.value);
    settingMapScaleVal.textContent = val.toFixed(3);
    updatePresetButtons(val);
  });

  document.querySelectorAll('.btn-preset').forEach(btn => {
    btn.addEventListener('click', () => {
      const pScale = parseFloat(btn.dataset.scale);
      settingMapScale.value = pScale;
      settingMapScaleVal.textContent = pScale.toFixed(3);
      updatePresetButtons(pScale);
    });
  });

  // 原点リセットボタン
  btnResetMapOrigin.addEventListener('click', () => {
    if (confirm('マップ原点を初期位置 (X=0, Z=0) にリセットしますか？')) {
      postMessageToHost('updateMapConfig', {
        scale: 0.263,
        invertZ: true,
        originX: 0.0,
        originZ: 0.0
      });
      settingMapScale.value = 0.263;
      settingMapScaleVal.textContent = '0.263';
      updatePresetButtons(0.263);
      settingInvertZ.checked = true;
      appendLog('[MAP] 原点を初期位置 (0.0, 0.0, 縮尺 0.263) にリセットしました');
    }
  });

  // フッターのBLEステータスをクリックしたときも設定を開く
  if (bleStatusContainer) {
    bleStatusContainer.addEventListener('click', () => {
      settingsModal.classList.remove('hidden');
    });
  }
  if (hrStatusContainer) {
    hrStatusContainer.addEventListener('click', () => {
      settingsModal.classList.remove('hidden');
    });
  }

  // BLE デバイススキャン開始 (トレーナー用)
  btnScanBle.addEventListener('click', () => {
    bleScanningIndicator.classList.remove('hidden');
    btnScanBle.disabled = true;
    btnConnectBle.disabled = true;
    bleConnectStatus.textContent = '';
    bleDeviceList.innerHTML = '<div class="device-list-empty">周囲のスマートローラー・パワーメーターを検索中...</div>';
    selectedBleDevice = null;
    postMessageToHost('scanBle');
  });

  // 選択デバイスへの接続 (トレーナー用)
  btnConnectBle.addEventListener('click', () => {
    if (!selectedBleDevice) return;
    btnConnectBle.disabled = true;
    bleConnectStatus.textContent = `接続中: ${selectedBleDevice.Name}...`;
    postMessageToHost('connectSensor', {
      type: selectedBleDevice.SensorTypeInt,
      mac: selectedBleDevice.Address,
      name: selectedBleDevice.Name
    });
  });

  // フッターのケイデンスインジケータークリックで設定を開く
  if (cadStatusContainer) {
    cadStatusContainer.addEventListener('click', () => {
      settingsModal.classList.remove('hidden');
    });
  }

  // ケイデンス / パワーメーター スキャン開始
  if (btnScanCad) {
    btnScanCad.addEventListener('click', () => {
      if (cadScanningIndicator) cadScanningIndicator.classList.remove('hidden');
      btnScanCad.disabled = true;
      if (btnConnectCad) btnConnectCad.disabled = true;
      if (cadConnectStatus) cadConnectStatus.textContent = '';
      if (cadDeviceList) cadDeviceList.innerHTML = '<div class="device-list-empty">周囲のケイデンス/パワーメーターを検索中...</div>';
      selectedCadDevice = null;
      postMessageToHost('scanBle');
    });
  }

  // 選択したケイデンス / パワーメーターへの接続
  if (btnConnectCad) {
    btnConnectCad.addEventListener('click', () => {
      if (!selectedCadDevice) return;
      btnConnectCad.disabled = true;
      if (cadConnectStatus) cadConnectStatus.textContent = `接続中: ${selectedCadDevice.Name}...`;
      postMessageToHost('connectCadence', {
        mac: selectedCadDevice.Address,
        name: selectedCadDevice.Name
      });
    });
  }

  // ケイデンス / パワーメーター切断
  if (btnDisconnectCad) {
    btnDisconnectCad.addEventListener('click', () => {
      postMessageToHost('disconnectCadence');
      if (currentCadDeviceText) currentCadDeviceText.textContent = 'None';
      btnDisconnectCad.classList.add('hidden');
      if (cadConnectStatus) cadConnectStatus.textContent = 'センサーを切断しました。';
      if (btnConnectCad) btnConnectCad.disabled = true;

      if (cadDot) cadDot.className = 'status-dot disconnected';
      if (cadText) cadText.textContent = 'CAD: 切断';
    });
  }

  // パワー値優先チェックボックス
  if (settingPreferPowerMeter) {
    settingPreferPowerMeter.addEventListener('change', (e) => {
      postMessageToHost('setPreferPowerMeterWatts', { prefer: e.target.checked });
    });
  }

  // 心拍計スキャン開始
  if (btnScanHr) {
    btnScanHr.addEventListener('click', () => {
      hrScanningIndicator.classList.remove('hidden');
      btnScanHr.disabled = true;
      btnConnectHr.disabled = true;
      hrConnectStatus.textContent = '';
      hrDeviceList.innerHTML = '<div class="device-list-empty">周囲のBluetooth心拍計を検索中...</div>';
      selectedHrDevice = null;
      postMessageToHost('scanBle');
    });
  }

  // 選択した心拍計への接続
  if (btnConnectHr) {
    btnConnectHr.addEventListener('click', () => {
      if (!selectedHrDevice) return;
      btnConnectHr.disabled = true;
      hrConnectStatus.textContent = `接続中: ${selectedHrDevice.Name}...`;
      postMessageToHost('connectHeartRate', {
        mac: selectedHrDevice.Address,
        name: selectedHrDevice.Name
      });
    });
  }

  // 心拍計切断
  if (btnDisconnectHr) {
    btnDisconnectHr.addEventListener('click', () => {
      postMessageToHost('disconnectHeartRate');
      currentHrDeviceText.textContent = 'None';
      btnDisconnectHr.classList.add('hidden');
      hrConnectStatus.textContent = '心拍計を切断しました。';
      btnConnectHr.disabled = true;

      // フッター及びメインHUDも即時更新
      if (hrDot) hrDot.className = 'status-dot disconnected';
      if (hrText) hrText.textContent = 'HR: 切断';
      if (hrVal) hrVal.textContent = '--';
      if (hrSub) hrSub.textContent = '未接続';
      if (hrIcon) hrIcon.classList.remove('beating');
    });
  }

  // フッターのコントローラーインジケータークリックで設定を開く
  if (ctrlStatusContainer) {
    ctrlStatusContainer.addEventListener('click', () => {
      settingsModal.classList.remove('hidden');
    });
  }

  // OpenBikeControl コントローラースキャン開始
  if (btnScanCtrl) {
    btnScanCtrl.addEventListener('click', () => {
      ctrlScanningIndicator.classList.remove('hidden');
      btnScanCtrl.disabled = true;
      btnConnectCtrl.disabled = true;
      ctrlConnectStatus.textContent = '';
      ctrlDeviceList.innerHTML = '<div class="device-list-empty">周囲のOpenBikeControlコントローラーを検索中...</div>';
      selectedCtrlDevice = null;
      postMessageToHost('scanBle');
    });
  }

  // 選択したコントローラーへの接続
  if (btnConnectCtrl) {
    btnConnectCtrl.addEventListener('click', () => {
      if (!selectedCtrlDevice) return;
      btnConnectCtrl.disabled = true;
      ctrlConnectStatus.textContent = `接続中: ${selectedCtrlDevice.Name}...`;
      postMessageToHost('connectController', {
        mac: selectedCtrlDevice.Address,
        name: selectedCtrlDevice.Name
      });
    });
  }

  // コントローラー切断
  if (btnDisconnectCtrl) {
    btnDisconnectCtrl.addEventListener('click', () => {
      postMessageToHost('disconnectController');
      currentCtrlDeviceText.textContent = 'None';
      btnDisconnectCtrl.classList.add('hidden');
      ctrlConnectStatus.textContent = 'コントローラーを切断しました。';
      btnConnectCtrl.disabled = true;

      if (ctrlDot) ctrlDot.className = 'status-dot disconnected';
      if (ctrlText) ctrlText.textContent = 'CTRL: 切断';
    });
  }

  // x360ce ファイル参照ダイアログ
  if (btnBrowseX360ce) {
    btnBrowseX360ce.addEventListener('click', () => {
      postMessageToHost('selectX360ceFileDialog');
    });
  }

  // x360ce テスト起動
  if (btnTestLaunchX360ce) {
    btnTestLaunchX360ce.addEventListener('click', () => {
      if (x360ceStatusText) x360ceStatusText.textContent = '起動テスト実行中...';
      const autoLaunch = settingAutoLaunchX360ce ? settingAutoLaunchX360ce.checked : false;
      const path = settingX360cePath ? settingX360cePath.value.trim() : '';
      postMessageToHost('updateSettings', {
        autoLaunchX360ce: autoLaunch,
        x360cePath: path
      });
      postMessageToHost('launchX360ceTest');
    });
  }

  // Forza Horizon ファイル参照ダイアログ
  if (btnBrowseForza) {
    btnBrowseForza.addEventListener('click', () => {
      postMessageToHost('selectForzaFileDialog');
    });
  }

  // Forza Horizon テスト起動
  if (btnTestLaunchForza) {
    btnTestLaunchForza.addEventListener('click', () => {
      if (forzaStatusText) forzaStatusText.textContent = '起動テスト実行中...';
      const autoLaunch = settingAutoLaunchForza ? settingAutoLaunchForza.checked : false;
      const path = settingForzaPath ? settingForzaPath.value.trim() : '';
      postMessageToHost('updateSettings', {
        autoLaunchForza: autoLaunch,
        forzaPath: path
      });
      postMessageToHost('launchForzaTest');
    });
  }

  btnSaveSettings.addEventListener('click', () => {
    const ftp = parseInt(settingFtp.value) || 200;
    const weight = parseFloat(settingWeight ? settingWeight.value : 70.0) || 70.0;
    const maxHr = parseInt(settingMaxHr ? settingMaxHr.value : 190) || 190;
    const restingHr = parseInt(settingRestingHr ? settingRestingHr.value : 60) || 60;
    const pedalBrake = settingPedalBrake.checked;
    const freerideOverlay = settingFreerideOverlay ? settingFreerideOverlay.checked : false;
    const cyclingOnlyMetrics = settingCyclingOnlyMetrics ? settingCyclingOnlyMetrics.checked : true;
    const autoSwitchProfile = settingAutoSwitchProfile ? settingAutoSwitchProfile.checked : false;
    const workoutTargetPowerThrottle = settingWorkoutTargetPowerThrottle ? settingWorkoutTargetPowerThrottle.checked : false;
    const recentDist = parseInt(settingProfileRecentDistance ? settingProfileRecentDistance.value : 200) || 200;
    const lang = settingLanguage ? settingLanguage.value : window.i18n.getLanguage();
    currentFtp = ftp;
    currentRiderWeight = weight;
    currentMaxHr = maxHr;
    currentRestingHr = restingHr;
    window.i18n.setLanguage(lang);
    elevationChart.setRecentDistance(recentDist);
    if (elevationChart.setHrConfig) elevationChart.setHrConfig(maxHr, restingHr);
    if (window.historyController) {
      if (window.historyController.setHrConfig) window.historyController.setHrConfig(maxHr, restingHr);
      if (window.historyController.setFtpConfig) window.historyController.setFtpConfig(ftp);
    }
    if (selectProfileRecentDistance) selectProfileRecentDistance.value = recentDist.toString();
    const diffVal = settingDifficulty ? (parseInt(settingDifficulty.value) || 50) : 50;
    postMessageToHost('updateSettings', {
      ftp,
      weight,
      difficulty: diffVal / 100.0,
      pedalBrake,
      freerideOverlay,
      autoSwitchProfileOnWorkout: autoSwitchProfile,
      workoutUseTargetPowerForThrottle: workoutTargetPowerThrottle,
      cyclingOnlyMetrics,
      maxHeartRate: maxHr,
      restingHeartRate: restingHr,
      profileRecentDistance: recentDist,
      language: lang,
      autoLaunchX360ce: settingAutoLaunchX360ce ? settingAutoLaunchX360ce.checked : false,
      x360cePath: settingX360cePath ? settingX360cePath.value.trim() : '',
      autoLaunchForza: settingAutoLaunchForza ? settingAutoLaunchForza.checked : false,
      forzaPath: settingForzaPath ? settingForzaPath.value.trim() : ''
    });

    // マップ設定も保存
    const mapScale = parseFloat(settingMapScale.value) || 0.70;
    const invertZ = settingInvertZ.checked;
    postMessageToHost('updateMapConfig', { scale: mapScale, invertZ: invertZ });
    historyController.refreshList();

    settingsModal.classList.add('hidden');
  });

  btnOpenFolder.addEventListener('click', (e) => {
    e.preventDefault();
    postMessageToHost('openLogFolder', { path: lastSavedFilePath });
  });

  // 秒数を HH:MM:SS にフォーマット
  function formatSeconds(totalSec) {
    const s = Math.floor(totalSec);
    const hrs = Math.floor(s / 3600).toString().padStart(2, '0');
    const mins = Math.floor((s % 3600) / 60).toString().padStart(2, '0');
    const secs = (s % 60).toString().padStart(2, '0');
    return `${hrs}:${mins}:${secs}`;
  }

  // ログ出力ヘルパー
  function appendLog(message) {
    const line = document.createElement('div');
    line.className = 'log-line';
    const timestamp = new Date().toLocaleTimeString();
    line.textContent = `[${timestamp}] ${message}`;
    logConsole.appendChild(line);
    logConsole.scrollTop = logConsole.scrollHeight;
  }

  // C# (WebView2) からのメッセージ受信ハンドラ
  if (window.chrome && window.chrome.webview) {
    window.chrome.webview.addEventListener('message', (event) => {
      const data = event.data;
      if (!data) return;

      if (data.type === 'state') {
        handleStateUpdate(data.payload);
      } else if (data.type === 'switchToTab') {
        if (data.payload && data.payload.tabId) {
          switchToTab(data.payload.tabId);
        }
      } else if (data.type === 'log') {
        appendLog(data.payload);
      } else if (data.type === 'sessionSaved') {
        handleSessionSaved(data.payload);
      } else if (data.type === 'historyList') {
        historyController.handleHistoryList(data.payload);
        calendarController.setSessions(data.payload);
      } else if (data.type === 'historyDetail') {
        historyController.handleHistoryDetail(data.payload, data);
      } else if (data.type === 'historyDeleted') {
        historyController.handleHistoryDeleted(data.fileName, data.success);
      } else if (data.type === 'initPins') {
        mapTracker.setPins(data.payload);
      } else if (data.type === 'bleScanResult') {
        renderBleDevices(data.payload);
      } else if (data.type === 'bleConnectResult') {
        if (data.payload.success) {
          bleConnectStatus.textContent = `✅ 接続完了: ${data.payload.name}`;
          currentDeviceText.textContent = data.payload.name;
          bleDot.className = 'status-dot connected';
          bleText.textContent = `BLE: Connected (${data.payload.name})`;
        } else {
          bleConnectStatus.textContent = `❌ 接続失敗: ${data.payload.name}`;
          btnConnectBle.disabled = false;
        }
      } else if (data.type === 'cadenceConnectResult') {
        if (data.payload.success) {
          if (cadConnectStatus) cadConnectStatus.textContent = `✅ 接続完了: ${data.payload.name}`;
          if (currentCadDeviceText) currentCadDeviceText.textContent = data.payload.name;
          if (btnDisconnectCad) btnDisconnectCad.classList.remove('hidden');
          if (cadDot) cadDot.className = 'status-dot connected';
          if (cadText) cadText.textContent = `CAD: Connected (${data.payload.name})`;
        } else {
          if (cadConnectStatus) cadConnectStatus.textContent = `❌ 接続失敗: ${data.payload.name}`;
          if (btnConnectCad) btnConnectCad.disabled = false;
        }
      } else if (data.type === 'hrConnectResult') {
        if (data.payload.success) {
          hrConnectStatus.textContent = `✅ 接続完了: ${data.payload.name}`;
          currentHrDeviceText.textContent = data.payload.name;
          if (btnDisconnectHr) btnDisconnectHr.classList.remove('hidden');
          if (hrDot) hrDot.className = 'status-dot connected';
          if (hrText) hrText.textContent = `HR: Connected (${data.payload.name})`;
          if (hrSub) hrSub.textContent = '0 bpm';
        } else {
          hrConnectStatus.textContent = `❌ 接続失敗: ${data.payload.name}`;
          btnConnectHr.disabled = false;
          if (hrDot) hrDot.className = 'status-dot disconnected';
          if (hrText) hrText.textContent = 'HR: 切断';
          if (hrSub) hrSub.textContent = '未接続';
        }
      } else if (data.type === 'controllerConnectResult') {
        if (data.payload.success) {
          ctrlConnectStatus.textContent = `✅ 接続完了: ${data.payload.name}`;
          currentCtrlDeviceText.textContent = data.payload.name;
          if (btnDisconnectCtrl) btnDisconnectCtrl.classList.remove('hidden');
          if (ctrlDot) ctrlDot.className = 'status-dot connected';
          if (ctrlText) ctrlText.textContent = `CTRL: Connected (${data.payload.name})`;
        } else {
          ctrlConnectStatus.textContent = `❌ 接続失敗: ${data.payload.name}`;
          btnConnectCtrl.disabled = false;
          if (ctrlDot) ctrlDot.className = 'status-dot disconnected';
          if (ctrlText) ctrlText.textContent = 'CTRL: 切断';
        }
      } else if (data.type === 'x360cePathSelected') {
        if (data.payload && data.payload.path && settingX360cePath) {
          settingX360cePath.value = data.payload.path;
          if (x360ceStatusText) x360ceStatusText.textContent = `選択完了: ${data.payload.path}`;
        }
      } else if (data.type === 'x360ceLaunchResult') {
        if (x360ceStatusText && data.payload) {
          x360ceStatusText.textContent = (data.payload.success ? '✅ ' : '❌ ') + (data.payload.message || '');
        }
      } else if (data.type === 'forzaPathSelected') {
        if (data.payload && data.payload.path && settingForzaPath) {
          settingForzaPath.value = data.payload.path;
          if (forzaStatusText) forzaStatusText.textContent = `選択完了: ${data.payload.path}`;
        }
      } else if (data.type === 'forzaLaunchResult') {
        if (forzaStatusText && data.payload) {
          forzaStatusText.textContent = (data.payload.success ? '✅ ' : '❌ ') + (data.payload.message || '');
        }
      } else if (data.type === 'config') {
        if (data.payload.appVersion && appVersion) {
          appVersion.textContent = `v${data.payload.appVersion}`;
        }
        historyController.setMapConfig(data.payload);
        if (data.payload.defaultMode) {
          modeSelect.value = data.payload.defaultMode.toString();
        }
        if (typeof data.payload.difficulty !== 'undefined') {
          const diffPct = Math.round(data.payload.difficulty * 100);
          updateDifficultyUI(diffPct, false);
        }
        if (data.payload.ftp) {
          currentFtp = data.payload.ftp;
          settingFtp.value = currentFtp;
        }
        if (typeof data.payload.weight !== 'undefined') {
          currentRiderWeight = data.payload.weight;
          if (settingWeight) {
            settingWeight.value = currentRiderWeight;
          }
        }
        if (typeof data.payload.pedalBrake !== 'undefined' && settingPedalBrake) {
          settingPedalBrake.checked = data.payload.pedalBrake;
        }
        if (typeof data.payload.freerideOverlay !== 'undefined' && settingFreerideOverlay) {
          settingFreerideOverlay.checked = data.payload.freerideOverlay;
        }
        if (typeof data.payload.autoSwitchProfileOnWorkout !== 'undefined' && settingAutoSwitchProfile) {
          settingAutoSwitchProfile.checked = data.payload.autoSwitchProfileOnWorkout;
        }
        if (typeof data.payload.workoutUseTargetPowerForThrottle !== 'undefined' && settingWorkoutTargetPowerThrottle) {
          settingWorkoutTargetPowerThrottle.checked = data.payload.workoutUseTargetPowerForThrottle;
        }
        if (typeof data.payload.cyclingOnlyMetrics !== 'undefined' && settingCyclingOnlyMetrics) {
          settingCyclingOnlyMetrics.checked = data.payload.cyclingOnlyMetrics;
        }
        if (data.payload.maxHeartRate && settingMaxHr) {
          currentMaxHr = data.payload.maxHeartRate;
          settingMaxHr.value = currentMaxHr;
        }
        if (data.payload.restingHeartRate && settingRestingHr) {
          currentRestingHr = data.payload.restingHeartRate;
          settingRestingHr.value = currentRestingHr;
        }
        if (elevationChart.setHrConfig) {
          elevationChart.setHrConfig(currentMaxHr, currentRestingHr);
        }
        if (window.historyController) {
          if (window.historyController.setHrConfig) window.historyController.setHrConfig(currentMaxHr, currentRestingHr);
          if (window.historyController.setFtpConfig) window.historyController.setFtpConfig(currentFtp);
        }
        if (data.payload.powerSourceName && currentDeviceText) {
          currentDeviceText.textContent = data.payload.powerSourceName;
        }
        if (data.payload.language) {
          window.i18n.setLanguage(data.payload.language, false);
          if (settingLanguage) {
            settingLanguage.value = data.payload.language;
          }
        }
        if (data.payload.cadenceSourceName && currentCadDeviceText) {
          currentCadDeviceText.textContent = data.payload.cadenceSourceName;
          if (btnDisconnectCad) btnDisconnectCad.classList.remove('hidden');
        }
        if (typeof data.payload.preferPowerMeterWatts !== 'undefined' && settingPreferPowerMeter) {
          settingPreferPowerMeter.checked = data.payload.preferPowerMeterWatts;
        }
        if (data.payload.heartRateSourceName && currentHrDeviceText) {
          currentHrDeviceText.textContent = data.payload.heartRateSourceName;
          if (btnDisconnectHr) btnDisconnectHr.classList.remove('hidden');
        }
        if (data.payload.controllerSourceName && currentCtrlDeviceText) {
          currentCtrlDeviceText.textContent = data.payload.controllerSourceName;
          if (btnDisconnectCtrl) btnDisconnectCtrl.classList.remove('hidden');
        }
        if (typeof data.payload.pedalBrake !== 'undefined') {
          settingPedalBrake.checked = data.payload.pedalBrake;
        }
        if (typeof data.payload.profileRecentDistance !== 'undefined') {
          const dist = parseInt(data.payload.profileRecentDistance) || 200;
          elevationChart.setRecentDistance(dist);
          if (selectProfileRecentDistance) selectProfileRecentDistance.value = dist.toString();
          if (settingProfileRecentDistance) settingProfileRecentDistance.value = dist.toString();
        }
        if (data.payload.mapScale) {
          settingMapScale.value = data.payload.mapScale;
          settingMapScaleVal.textContent = parseFloat(data.payload.mapScale).toFixed(3);
          updatePresetButtons(parseFloat(data.payload.mapScale));
        }
        if (typeof data.payload.invertZ !== 'undefined') {
          settingInvertZ.checked = data.payload.invertZ;
        }
        if (typeof data.payload.autoLaunchX360ce !== 'undefined' && settingAutoLaunchX360ce) {
          settingAutoLaunchX360ce.checked = !!data.payload.autoLaunchX360ce;
        }
        if (typeof data.payload.x360cePath !== 'undefined' && settingX360cePath) {
          settingX360cePath.value = data.payload.x360cePath || '';
        }
        if (typeof data.payload.autoLaunchForza !== 'undefined' && settingAutoLaunchForza) {
          settingAutoLaunchForza.checked = !!data.payload.autoLaunchForza;
        }
        if (typeof data.payload.forzaPath !== 'undefined' && settingForzaPath) {
          settingForzaPath.value = data.payload.forzaPath || '';
        }
      }
    });
  }

  // BLEデバイス一覧の描画 (トレーナー、ケイデンス/パワーメーター、心拍計に分別)
  function renderBleDevices(devices) {
    bleScanningIndicator.classList.add('hidden');
    if (cadScanningIndicator) cadScanningIndicator.classList.add('hidden');
    if (hrScanningIndicator) hrScanningIndicator.classList.add('hidden');
    btnScanBle.disabled = false;
    if (btnScanCad) btnScanCad.disabled = false;
    if (btnScanHr) btnScanHr.disabled = false;
    if (ctrlScanningIndicator) ctrlScanningIndicator.classList.add('hidden');
    if (btnScanCtrl) btnScanCtrl.disabled = false;

    if (!devices || devices.length === 0) {
      bleDeviceList.innerHTML = '<div class="device-list-empty">デバイスが見つかりませんでした。電源やBluetoothがONになっているか確認してください。</div>';
      if (cadDeviceList) cadDeviceList.innerHTML = '<div class="device-list-empty">ケイデンス/パワーメーターが見つかりませんでした。</div>';
      if (hrDeviceList) hrDeviceList.innerHTML = '<div class="device-list-empty">心拍計が見つかりませんでした。</div>';
      if (ctrlDeviceList) ctrlDeviceList.innerHTML = '<div class="device-list-empty">OpenBikeControlコントローラーが見つかりませんでした。</div>';
      return;
    }

    const trainerDevices = devices.filter(d => d.Category === 'trainer' || d.SensorTypeInt === 1 || d.SensorTypeInt === 2 || d.Category === 'other');
    const cadenceDevices = devices.filter(d => d.Category === 'cadence' || d.SensorTypeInt === 2 || d.SensorTypeInt === 1 || d.Category === 'other');
    const hrDevices = devices.filter(d => d.Category === 'heartrate' || d.SensorTypeInt === 3 || d.Category === 'other');
    // コントローラーは OpenBikeControl サービスUUIDを持つデバイスのみ (名前による推測は行わない)
    const ctrlDevices = devices.filter(d => d.HasOpenBikeControl);

    // 1. トレーナー一覧描画
    if (trainerDevices.length === 0) {
      bleDeviceList.innerHTML = '<div class="device-list-empty">スマートローラーが見つかりませんでした。</div>';
    } else {
      bleDeviceList.innerHTML = '';
      trainerDevices.forEach(dev => {
        const item = document.createElement('div');
        item.className = 'device-item';
        const isPower = dev.SensorTypeInt === 2;
        const isOther = dev.Category === 'other';
        const isWattbike = (dev.Name && (dev.Name.toUpperCase().includes('WATTBIKE') || dev.Name.toUpperCase().includes('WPM'))) || (dev.TypeName && dev.TypeName.includes('Wattbike'));
        const badgeText = isWattbike ? 'Wattbike' : (isOther ? 'Bluetooth' : dev.TypeName);
        const badgeClass = isWattbike ? 'wattbike' : (isPower ? 'power' : '');
        item.innerHTML = `
          <div class="device-item-left">
            <span class="device-item-name">🚴 ${dev.Name}</span>
            <span class="device-item-sub">MAC: ${dev.FormattedMac} ${dev.IsPaired ? '[ペアリング済]' : ''}</span>
          </div>
          <span class="device-item-badge ${badgeClass}">${badgeText}</span>
        `;
        item.addEventListener('click', () => {
          bleDeviceList.querySelectorAll('.device-item').forEach(el => el.classList.remove('selected'));
          item.classList.add('selected');
          selectedBleDevice = dev;
          btnConnectBle.disabled = false;
          bleConnectStatus.textContent = `選択中: ${dev.Name}`;
        });
        bleDeviceList.appendChild(item);
      });
    }

    // 2. ケイデンス / パワーメーター一覧描画 (Magene PES-P505 等)
    if (cadDeviceList) {
      if (cadenceDevices.length === 0) {
        cadDeviceList.innerHTML = '<div class="device-list-empty">ケイデンス/パワーメーターが見つかりませんでした。</div>';
      } else {
        cadDeviceList.innerHTML = '';
        cadenceDevices.forEach(dev => {
          const item = document.createElement('div');
          item.className = 'device-item';
          const isMageneOrP505 = dev.Name.toUpperCase().includes('PES') || dev.Name.toUpperCase().includes('P505') || dev.Name.toUpperCase().includes('MAGENE');
          const badgeText = isMageneOrP505 ? 'P505 / Power' : dev.TypeName;
          item.innerHTML = `
            <div class="device-item-left">
              <span class="device-item-name">⚡ ${dev.Name}</span>
              <span class="device-item-sub">MAC: ${dev.FormattedMac} ${dev.IsPaired ? '[ペアリング済]' : ''}</span>
            </div>
            <span class="device-item-badge power">${badgeText}</span>
          `;
          item.addEventListener('click', () => {
            cadDeviceList.querySelectorAll('.device-item').forEach(el => el.classList.remove('selected'));
            item.classList.add('selected');
            selectedCadDevice = dev;
            if (btnConnectCad) btnConnectCad.disabled = false;
            if (cadConnectStatus) cadConnectStatus.textContent = `選択中: ${dev.Name}`;
          });
          cadDeviceList.appendChild(item);
        });
      }
    }

    // 3. 心拍計一覧描画
    if (hrDeviceList) {
      if (hrDevices.length === 0) {
        hrDeviceList.innerHTML = '<div class="device-list-empty">周囲にBluetooth心拍計が見つかりませんでした。</div>';
      } else {
        hrDeviceList.innerHTML = '';
        hrDevices.forEach(dev => {
          const item = document.createElement('div');
          item.className = 'device-item';
          const isKnownHr = dev.Category === 'heartrate' || dev.SensorTypeInt === 3;
          const iconPrefix = isKnownHr ? '❤️ ' : '🔍 ';
          const badgeStyle = isKnownHr 
            ? 'background: rgba(244, 63, 94, 0.2); color: #f43f5e; border-color: rgba(244, 63, 94, 0.4);'
            : 'background: rgba(148, 163, 184, 0.2); color: #cbd5e1; border-color: rgba(148, 163, 184, 0.4);';
          const badgeText = isKnownHr ? 'Heart Rate' : 'Bluetooth';
          item.innerHTML = `
            <div class="device-item-left">
              <span class="device-item-name">${iconPrefix}${dev.Name}</span>
              <span class="device-item-sub">MAC: ${dev.FormattedMac} ${dev.IsPaired ? '[ペアリング済]' : ''}</span>
            </div>
            <span class="device-item-badge" style="${badgeStyle}">${badgeText}</span>
          `;
          item.addEventListener('click', () => {
            hrDeviceList.querySelectorAll('.device-item').forEach(el => el.classList.remove('selected'));
            item.classList.add('selected');
            selectedHrDevice = dev;
            btnConnectHr.disabled = false;
            hrConnectStatus.textContent = `選択中: ${dev.Name}`;
          });
          hrDeviceList.appendChild(item);
        });
      }
    }

    // 4. OpenBikeControl コントローラー一覧描画
    if (ctrlDeviceList) {
      if (ctrlDevices.length === 0) {
        ctrlDeviceList.innerHTML = '<div class="device-list-empty">周囲にOpenBikeControlコントローラーが見つかりませんでした。</div>';
      } else {
        ctrlDeviceList.innerHTML = '';
        ctrlDevices.forEach(dev => {
          const item = document.createElement('div');
          item.className = 'device-item';
          // Device names come from Bluetooth advertisements, so they are set as text, not HTML.
          item.innerHTML = `
            <div class="device-item-left">
              <span class="device-item-name"></span>
              <span class="device-item-sub"></span>
            </div>
            <span class="device-item-badge">OpenBikeControl</span>
          `;
          item.querySelector('.device-item-name').textContent = `🎮 ${dev.Name}`;
          item.querySelector('.device-item-sub').textContent = `MAC: ${dev.FormattedMac} ${dev.IsPaired ? '[ペアリング済]' : ''}`;
          item.addEventListener('click', () => {
            ctrlDeviceList.querySelectorAll('.device-item').forEach(el => el.classList.remove('selected'));
            item.classList.add('selected');
            selectedCtrlDevice = dev;
            btnConnectCtrl.disabled = false;
            ctrlConnectStatus.textContent = `選択中: ${dev.Name}`;
          });
          ctrlDeviceList.appendChild(item);
        });
      }
    }
  }

  // 状態スナップショットのUI反映
  function handleStateUpdate(s) {
    // ワークアウト開始の検知 (false -> true 遷移時に走行プロファイル画面へ自動切替)
    const isNowWorkoutActive = !!s.IsWorkoutActive;
    if (!lastIsWorkoutActive && isNowWorkoutActive) {
      if (settingAutoSwitchProfile && settingAutoSwitchProfile.checked) {
        switchToTab('tabElevation');
      }
    }
    lastIsWorkoutActive = isNowWorkoutActive;

    // 1. パワー
    if (s.Ftp && s.Ftp > 0) {
      currentFtp = s.Ftp;
    }
    if (s.RiderWeightKg && s.RiderWeightKg > 0) {
      currentRiderWeight = s.RiderWeightKg;
    }
    const power = Math.round(s.Power);
    powerVal.textContent = power;
    const wkg = (s.Wkg && s.Wkg > 0) ? s.Wkg.toFixed(1) : (power / currentRiderWeight).toFixed(1);
    wkgVal.textContent = `${wkg} W/kg`;
    const zonePercent = Math.min(100, (power / (currentFtp * 1.5)) * 100);
    powerZoneIndicator.style.width = `${zonePercent}%`;

    // 2. 速度
    carSpeedVal.textContent = s.CarSpeedKmh.toFixed(1);
    targetSpeedVal.textContent = s.TargetSpeedKmh.toFixed(1);

    // 3. 勾配・標高・心拍
    const gradeSign = s.RawGrade >= 0 ? '+' : '';
    gradeVal.textContent = `${gradeSign}${s.RawGrade.toFixed(1)}`;
    sentGradeSub.textContent = window.i18n.t('metrics.sentGrade', { grade: s.SentGrade.toFixed(1) });

    elevationVal.textContent = Math.round(s.ElevationMeters);
    gainSub.textContent = window.i18n.t('metrics.gain', { gain: Math.round(s.ElevationGainMeters) });

    if (hrVal) {
      if (s.HeartRate && s.HeartRate > 0) {
        hrVal.textContent = Math.round(s.HeartRate);
        if (hrIcon) hrIcon.classList.add('beating');

        const zInfo = window.getHrZone(s.HeartRate, currentMaxHr, currentRestingHr);
        if (hrZoneBadge) {
          hrZoneBadge.className = `hr-zone-badge zone-${zInfo.zone}`;
          hrZoneBadge.textContent = `${zInfo.shortName} ${zInfo.name}`;
        }
        if (hrZoneBars) {
          const segments = hrZoneBars.querySelectorAll('.hr-zone-segment');
          segments.forEach(seg => {
            const zNum = parseInt(seg.getAttribute('data-zone')) || 0;
            seg.classList.toggle('active', zNum <= zInfo.zone);
          });
        }
        if (hrSub) {
          hrSub.textContent = `${zInfo.pct}% HRR (${currentRestingHr}-${currentMaxHr}bpm)`;
        }
      } else {
        hrVal.textContent = '--';
        if (hrIcon) hrIcon.classList.remove('beating');
        if (hrZoneBadge) {
          hrZoneBadge.className = 'hr-zone-badge';
          hrZoneBadge.textContent = 'Z0 --';
        }
        if (hrZoneBars) {
          const segments = hrZoneBars.querySelectorAll('.hr-zone-segment');
          segments.forEach(seg => seg.classList.remove('active'));
        }
        if (hrSub) {
          hrSub.textContent = s.IsHrConnected ? '0 bpm' : '未接続';
        }
      }
    }

    // 4. ケイデンス・ギア・距離・カロリー
    cadenceVal.textContent = s.Cadence > 0 ? Math.round(s.Cadence) : '--';
    gearVal.textContent = s.IsTelemetryActive ? (s.Gear === 0 ? 'R' : `${s.Gear}`) : '--';
    distVal.textContent = s.TotalDistanceKm.toFixed(2);
    if (calSub) {
      calSub.textContent = `${Math.round(s.CaloriesKcal || 0)} kcal`;
    }

    // 5. スロットル・ブレーキ
    const throttlePct = Math.round(s.Throttle * 100);
    const brakePct = Math.round(s.Brake * 100);
    throttleVal.textContent = `${throttlePct}%`;
    throttleBar.style.width = `${throttlePct}%`;
    brakeVal.textContent = `${brakePct}%`;
    brakeBar.style.width = `${brakePct}%`;

    // 6. ヘッダー / セッション
    sessionTimer.textContent = formatSeconds(s.ElapsedSeconds);
    if (s.SessionState === 'AutoPaused') {
      if (autoPauseBadge) autoPauseBadge.classList.remove('hidden');
      btnRecord.classList.add('recording');
      recText.textContent = 'REC';
    } else if (s.SessionState === 'Recording') {
      if (autoPauseBadge) autoPauseBadge.classList.add('hidden');
      btnRecord.classList.add('recording');
      recText.textContent = 'REC';
    } else if (s.SessionState === 'Paused') {
      if (autoPauseBadge) autoPauseBadge.classList.add('hidden');
      btnRecord.classList.remove('recording');
      recText.textContent = 'RESUME';
    } else {
      if (autoPauseBadge) autoPauseBadge.classList.add('hidden');
      btnRecord.classList.remove('recording');
      recText.textContent = 'REC';
    }

    // 7. マップ更新
    mapTracker.updateCar(s.MapPixelX, s.MapPixelY, s.Yaw, s.PositionX, s.PositionZ, s.IsPositionValid, s.IsTeleport);
    coordDisplay.textContent = `World: (X:${s.PositionX.toFixed(0)}, Y:${s.PositionY.toFixed(0)}, Z:${s.PositionZ.toFixed(0)}) | Map: (${Math.round(s.MapPixelX)}, ${Math.round(s.MapPixelY)})`;

    // 8. 走行プロファイル更新 (標高・速度・目標速度・パワー・心拍)
    if (profCurEle) profCurEle.textContent = `${Math.round(s.ElevationMeters)} m`;
    if (profSpeed) profSpeed.innerHTML = `${s.CarSpeedKmh.toFixed(1)} / ${s.TargetSpeedKmh.toFixed(1)} <span style="font-size:12px; font-weight:normal; color:var(--text-dim);">km/h</span>`;
    if (profPower) profPower.innerHTML = `${Math.round(s.Power)} <span style="font-size:12px; font-weight:normal; color:var(--text-dim);">W</span>`;
    if (profHr) {
      if (s.HeartRate > 0) {
        profHr.innerHTML = `${Math.round(s.HeartRate)} <span style="font-size:12px; font-weight:normal; color:var(--text-dim);">bpm</span>`;
        if (profHrZoneBadge) {
          const zInfo = window.getHrZone(s.HeartRate, currentMaxHr, currentRestingHr);
          profHrZoneBadge.className = `hr-zone-badge hr-zone-badge-mini zone-${zInfo.zone}`;
          profHrZoneBadge.textContent = zInfo.shortName;
          profHrZoneBadge.classList.remove('hidden');
        }
      } else {
        profHr.innerHTML = `-- <span style="font-size:12px; font-weight:normal; color:var(--text-dim);">bpm</span>`;
        if (profHrZoneBadge) profHrZoneBadge.classList.add('hidden');
      }
    }
    if (profEleGain) profEleGain.textContent = `+${Math.round(s.ElevationGainMeters)} m`;
    if (profDist) profDist.textContent = `${s.TotalDistanceKm.toFixed(2)} km`;
    if (profCal) profCal.textContent = `${Math.round(s.CaloriesKcal || 0)} kcal`;
    if (profTss) {
      const tssVal = typeof s.Tss === 'number' ? s.Tss : 0;
      profTss.textContent = tssVal.toFixed(1);
      const npVal = Math.round(s.NormalizedPowerWatts || 0);
      const ifVal = (s.IntensityFactor || 0).toFixed(2);
      profTss.title = `TSS: ${tssVal.toFixed(1)} | NP: ${npVal}W | IF: ${ifVal}`;
    }
    const wkTarget = (s.IsWorkoutActive && s.Workout && s.Workout.State === 'Running') ? (s.Workout.TargetWatts || 0) : 0;
    elevationChart.update(s.ElevationMeters, s.TotalDistanceKm, s.CarSpeedKmh, s.TargetSpeedKmh, s.Power, s.HeartRate, wkTarget);

    // 9. ステータスインジケーター
    bleDot.className = `status-dot ${s.IsBleConnected ? 'connected' : 'disconnected'}`;
    bleText.textContent = `BLE: ${s.BleStatus}`;
    if (s.ConnectedDeviceName && s.ConnectedDeviceName !== 'None') {
      currentDeviceText.textContent = s.ConnectedDeviceName;
    }

    if (hrDot) {
      hrDot.className = `status-dot ${s.IsHrConnected ? 'connected' : 'disconnected'}`;
    }
    if (hrText) {
      hrText.textContent = `HR: ${s.HrStatus || (s.IsHrConnected ? '接続' : '切断')}`;
    }
    if (s.ConnectedHrDeviceName && s.ConnectedHrDeviceName !== 'None' && currentHrDeviceText) {
      currentHrDeviceText.textContent = s.ConnectedHrDeviceName;
      if (btnDisconnectHr) btnDisconnectHr.classList.remove('hidden');
      if (hrConnectStatus && (!hrScanningIndicator || hrScanningIndicator.classList.contains('hidden')) && !selectedHrDevice) {
        if (s.IsHrConnected) {
          hrConnectStatus.textContent = `✅ 接続中: ${s.ConnectedHrDeviceName}`;
        } else if (s.HrStatus && (s.HrStatus.startsWith('Connecting') || s.HrStatus.startsWith('Waiting'))) {
          hrConnectStatus.textContent = `⏳ 自動接続待機中: ${s.ConnectedHrDeviceName}`;
        }
      }
    }

    if (cadDot) {
      cadDot.className = `status-dot ${s.IsCadenceConnected ? 'connected' : 'disconnected'}`;
    }
    if (cadText) {
      cadText.textContent = `CAD: ${s.CadenceStatus || (s.IsCadenceConnected ? '接続' : '切断')}`;
    }
    if (s.ConnectedCadenceDeviceName && s.ConnectedCadenceDeviceName !== 'None' && currentCadDeviceText) {
      currentCadDeviceText.textContent = s.ConnectedCadenceDeviceName;
      if (btnDisconnectCad) btnDisconnectCad.classList.remove('hidden');
    }

    if (ctrlDot) {
      ctrlDot.className = `status-dot ${s.IsControllerConnected ? 'connected' : 'disconnected'}`;
    }
    if (ctrlText) {
      ctrlText.textContent = `CTRL: ${s.ControllerStatus || (s.IsControllerConnected ? '接続' : '切断')}`;
    }
    if (s.ConnectedControllerDeviceName && s.ConnectedControllerDeviceName !== 'None' && currentCtrlDeviceText) {
      currentCtrlDeviceText.textContent = s.ConnectedControllerDeviceName;
      if (btnDisconnectCtrl) btnDisconnectCtrl.classList.remove('hidden');
    }

    // コントローラーの難易度ボタンによる変更をスライダーに反映
    if (typeof s.Difficulty === 'number' && settingDifficulty) {
      const diffPct = Math.round(s.Difficulty * 100);
      if (parseInt(settingDifficulty.value) !== diffPct) {
        updateDifficultyUI(diffPct, false);
      }
    }

    udpDot.className = `status-dot ${s.IsTelemetryActive ? 'connected' : 'disconnected'}`;
    udpText.textContent = `Forza UDP: ${s.IsTelemetryActive ? '60Hz 受信中' : '待機中'}`;

    vjoyDot.className = `status-dot ${s.IsVJoyActive ? 'connected' : 'disconnected'}`;
    vjoyText.textContent = `vJoy: ${s.IsVJoyActive ? 'Active' : '未検出'}`;
  }

  function handleSessionSaved(summary) {
    if (summary && summary.SavedFilePath) {
      lastSavedFilePath = summary.SavedFilePath;
      saveToast.innerHTML = `<span>💾 走行ログ保存完了: </span><a id="btnOpenFolderDynamic" href="#">[フォルダを開く]</a>`;
      const btnOpen = saveToast.querySelector('#btnOpenFolderDynamic');
      if (btnOpen) {
        btnOpen.addEventListener('click', (e) => {
          e.preventDefault();
          postMessageToHost('openLogFolder', { path: lastSavedFilePath });
        });
      }
      saveToast.classList.remove('hidden');
      setTimeout(() => saveToast.classList.add('hidden'), 6000);
      appendLog(`[SESSION] 走行ログ保存完了: ${summary.SavedFilePath}`);
    } else {
      saveToast.innerHTML = `<span>⚠️ 走行データがなかったため保存をスキップしました</span>`;
      saveToast.classList.remove('hidden');
      setTimeout(() => saveToast.classList.add('hidden'), 4000);
      appendLog('[SESSION] 走行データがないため保存をスキップしました');
    }
    if (historyController) {
      historyController.refreshList();
    }
  }

  // 初期化完了をC#ホストに通知
  postMessageToHost('ready');
});
