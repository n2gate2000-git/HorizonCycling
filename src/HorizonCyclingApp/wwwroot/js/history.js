/**
 * HorizonCycling Studio - Session History Controller
 * Manages saved activities, summary statistics, route map replay, and telemetry profile charts.
 */

class SessionHistoryController {
  constructor() {
    this.historyList = [];
    this.selectedSession = null;
    this.pendingSelectFileName = null;
    this.map = null;
    this.trackPolyline = null;
    this.racePolyline = null;
    this.raceSegmentLatLngs = new Map();
    this.currentRaces = [];
    this.raceBands = [];
    this.histMapRaceLegend = null;
    this.hoverMarker = null;
    this.hoverOuter = null;
    this.hoverDot = null;
    this.chart = null;
    this.currentPoints = null;
    this.chartPoints = [];
    this.followPoint = true;
    this.btnFollowHistoryPoint = null;

    // グラフ横軸表示モード ('distance' | 'time')
    this.chartAxisMode = 'distance';
    try {
      const savedMode = localStorage.getItem('horizon_history_axis_mode');
      if (savedMode === 'time' || savedMode === 'distance') {
        this.chartAxisMode = savedMode;
      }
    } catch (e) { }
    this.btnHistAxisDist = null;
    this.btnHistAxisTime = null;
    this.maxSessionSec = 0;

    // マップ座標変換パラメータ (リアルタイム追跡・キャリブレーションと完全一致)
    this.mapOriginX = -86.5;
    this.mapOriginZ = 149.1;
    this.mapScale = 0.252;
    this.invertZ = true;

    // DOM 要素
    this.listContainer = null;
    this.mainPane = null;
    this.emptyState = null;
    this.detailPane = null;

    this.histTitleDate = null;
    this.histSessionIdBadge = null;
    this.histMovingTime = null;
    this.histTotalTime = null;
    this.histDistance = null;
    this.histAvgSpeed = null;
    this.histElevationGain = null;
    this.histMaxSpeed = null;
    this.histAvgPower = null;
    this.histMaxPower = null;
    this.histCalories = null;
    this.histAvgCadence = null;
    this.histAvgHr = null;
    this.histMaxHr = null;
    this.histTss = null;
    this.histIf = null;

    this.histHrZoneSection = null;
    this.histHrZoneSummary = null;
    this.histHrZoneDistBar = null;
    this.histHrZoneDistLegend = null;

    this.histPowerZoneSection = null;
    this.histPowerZoneSummary = null;
    this.histPowerZoneDistBar = null;
    this.histPowerZoneDistLegend = null;

    this.maxHeartRate = 190;
    this.restingHeartRate = 60;
    this.ftp = 200;
    this.currentDetailSummary = null;

    this.btnRefreshHistory = null;
    this.btnOpenActivitiesDir = null;
    this.btnOpenSelectedGpx = null;
    this.btnDeleteSelectedSession = null;
  }

  init() {
    this.listContainer = document.getElementById('historyListContainer');
    this.mainPane = document.getElementById('historyMainPane');
    this.emptyState = document.getElementById('historyEmptyState');
    this.detailPane = document.getElementById('historyDetailPane');

    this.histTitleDate = document.getElementById('histTitleDate');
    this.histSessionIdBadge = document.getElementById('histSessionIdBadge');
    this.histMovingTime = document.getElementById('histMovingTime');
    this.histTotalTime = document.getElementById('histTotalTime');
    this.histDistance = document.getElementById('histDistance');
    this.histAvgSpeed = document.getElementById('histAvgSpeed');
    this.histElevationGain = document.getElementById('histElevationGain');
    this.histMaxSpeed = document.getElementById('histMaxSpeed');
    this.histAvgPower = document.getElementById('histAvgPower');
    this.histMaxPower = document.getElementById('histMaxPower');
    this.histCalories = document.getElementById('histCalories');
    this.histAvgCadence = document.getElementById('histAvgCadence');
    this.histAvgHr = document.getElementById('histAvgHr');
    this.histMaxHr = document.getElementById('histMaxHr');
    this.histTss = document.getElementById('histTss');
    this.histIf = document.getElementById('histIf');

    this.histHrZoneSection = document.getElementById('histHrZoneSection');
    this.histHrZoneSummary = document.getElementById('histHrZoneSummary');
    this.histHrZoneDistBar = document.getElementById('histHrZoneDistBar');
    this.histHrZoneDistLegend = document.getElementById('histHrZoneDistLegend');

    this.histPowerZoneSection = document.getElementById('histPowerZoneSection');
    this.histPowerZoneSummary = document.getElementById('histPowerZoneSummary');
    this.histPowerZoneDistBar = document.getElementById('histPowerZoneDistBar');
    this.histPowerZoneDistLegend = document.getElementById('histPowerZoneDistLegend');

    this.btnRefreshHistory = document.getElementById('btnRefreshHistory');
    this.btnOpenActivitiesDir = document.getElementById('btnOpenActivitiesDir');
    this.btnOpenSelectedGpx = document.getElementById('btnOpenSelectedGpx');
    this.btnDeleteSelectedSession = document.getElementById('btnDeleteSelectedSession');
    this.histMapRaceLegend = document.getElementById('histMapRaceLegend');

    // ボタンリスナー
    if (this.btnRefreshHistory) {
      this.btnRefreshHistory.addEventListener('click', () => this.refreshList());
    }
    if (this.btnOpenActivitiesDir) {
      this.btnOpenActivitiesDir.addEventListener('click', () => {
        this.postMessage('openActivitiesFolder');
      });
    }
    if (this.btnOpenSelectedGpx) {
      this.btnOpenSelectedGpx.addEventListener('click', () => {
        if (this.selectedSession && this.selectedSession.GpxFileName) {
          this.postMessage('openLogFolder', { path: this.selectedSession.GpxFileName });
        }
      });
    }
    if (this.btnDeleteSelectedSession) {
      this.btnDeleteSelectedSession.addEventListener('click', () => {
        if (!this.selectedSession) return;
        const isEn = window.i18n && window.i18n.getLanguage() === 'en';
        const msg = isEn
          ? `Delete selected activity log (${this.selectedSession.FileName})?`
          : `選択中の走行ログ (${this.selectedSession.FileName}) を削除しますか？`;
        if (confirm(msg)) {
          this.postMessage('deleteHistory', { fileName: this.selectedSession.FileName });
        }
      });
    }

    // Leaflet マップ初期化
    this.mapSize = 8192;
    this.initMap();

    // Chart.js チャート初期化
    this.initChart();

    // 詳細表示モード (標準 / 拡張) 切替
    this.historyContainer = document.getElementById('historyContainer');
    this.btnToggleHistoryWide = document.getElementById('btnToggleHistoryWide');
    this.viewMode = localStorage.getItem('horizon_history_view_mode') === 'wide' ? 'wide' : 'normal';
    if (this.btnToggleHistoryWide) {
      this.btnToggleHistoryWide.addEventListener('click', () => {
        this.setViewMode(this.viewMode === 'wide' ? 'normal' : 'wide');
      });
    }
    this.applyViewMode(false);

    // ルート全体表示ボタン
    const btnFitRoute = document.getElementById('btnFitHistoryRoute');
    if (btnFitRoute) {
      btnFitRoute.addEventListener('click', () => {
        this.fitRouteBounds();
      });
    }

    // 自動追従ON/OFFボタン (リアルタイムマップ追跡と同様の操作感)
    this.btnFollowHistoryPoint = document.getElementById('btnFollowHistoryPoint');
    if (this.btnFollowHistoryPoint) {
      this.btnFollowHistoryPoint.addEventListener('click', () => {
        this.followPoint = !this.followPoint;
        this.updateFollowButton();
      });
      this.updateFollowButton();
    }

    // 横軸（距離 / 時間）切替ボタン
    this.btnHistAxisDist = document.getElementById('btnHistAxisDist');
    this.btnHistAxisTime = document.getElementById('btnHistAxisTime');
    if (this.btnHistAxisDist) {
      this.btnHistAxisDist.addEventListener('click', () => {
        this.setChartAxisMode('distance');
      });
    }
    if (this.btnHistAxisTime) {
      this.btnHistAxisTime.addEventListener('click', () => {
        this.setChartAxisMode('time');
      });
    }
    this.updateAxisButtons();

    window.addEventListener('languageChanged', () => {
      this.updateViewModeButton();
      this.updateFollowButton();
      this.updateChartLanguage();
      if (this.historyList) {
        this.handleHistoryList(this.historyList);
      }
      if (this.selectedSession) {
        this.updateSessionStats();
      }
      if (this.currentPoints && this.currentPoints.length > 0) {
        this.renderHrZoneDistribution(this.currentPoints);
        this.renderPowerZoneDistribution(this.currentPoints, this.currentDetailSummary);
        this.renderRaceSummary(this.currentRaces);
        this.updateMapRaceLegend(this.raceSegmentLatLngs.size > 0);
        this.renderChartData(this.currentPoints);
      }
    });

    // 初回履歴読み込み
    this.refreshList();
  }

  setViewMode(mode) {
    const next = mode === 'wide' ? 'wide' : 'normal';
    if (this.viewMode === next) return;
    this.viewMode = next;
    localStorage.setItem('horizon_history_view_mode', next);
    this.applyViewMode(true);
  }

  applyViewMode(resize) {
    if (this.historyContainer) {
      this.historyContainer.classList.toggle('history-wide', this.viewMode === 'wide');
    }
    this.updateViewModeButton();
    if (resize) {
      // レイアウト確定後に地図・グラフのサイズを再計算
      requestAnimationFrame(() => {
        if (this.map) {
          this.map.invalidateSize();
          if (this.trackPolyline && this.followPoint !== false) this.fitRouteBounds();
        }
        if (this.chart) this.chart.resize();
      });
    }
  }

  updateViewModeButton() {
    if (!this.btnToggleHistoryWide) return;
    const isWide = this.viewMode === 'wide';
    const key = isWide ? 'history.normalModeBtn' : 'history.wideModeBtn';
    const fallback = isWide ? '⤡ 標準表示' : '⤢ 拡張表示';
    const t = window.i18n && window.i18n.t ? window.i18n.t(key) : null;
    this.btnToggleHistoryWide.textContent = t && t !== key ? t : fallback;
    const tkey = key + 'Title';
    const tt = window.i18n && window.i18n.t ? window.i18n.t(tkey) : null;
    if (tt && tt !== tkey) this.btnToggleHistoryWide.title = tt;
    this.btnToggleHistoryWide.setAttribute('aria-pressed', String(isWide));
  }

  setChartAxisMode(mode) {
    if (this.chartAxisMode === mode) return;
    this.chartAxisMode = mode;
    try {
      localStorage.setItem('horizon_history_axis_mode', mode);
    } catch (e) { }
    this.updateAxisButtons();
    if (this.currentPoints && this.currentPoints.length > 0) {
      this.renderChartData(this.currentPoints);
    }
  }

  updateAxisButtons() {
    if (this.btnHistAxisDist) {
      this.btnHistAxisDist.classList.toggle('active', this.chartAxisMode === 'distance');
    }
    if (this.btnHistAxisTime) {
      this.btnHistAxisTime.classList.toggle('active', this.chartAxisMode === 'time');
    }
  }

  getChartXAxisTitle(isEn) {
    if (this.chartAxisMode === 'time') {
      return isEn ? 'Time (Elapsed)' : '経過時間';
    }
    return isEn ? 'Distance (km)' : '走行距離 (km)';
  }

  formatElapsed(sec, forceHours = false) {
    if (!sec || sec < 0) return forceHours ? '00:00:00' : '00:00';
    const s = Math.floor(sec);
    const hrs = Math.floor(s / 3600);
    const mins = Math.floor((s % 3600) / 60);
    const secs = s % 60;
    if (hrs > 0 || forceHours) {
      return `${hrs.toString().padStart(2, '0')}:${mins.toString().padStart(2, '0')}:${secs.toString().padStart(2, '0')}`;
    }
    return `${mins.toString().padStart(2, '0')}:${secs.toString().padStart(2, '0')}`;
  }

  getNiceTimeStep(totalSec) {
    if (!totalSec || totalSec <= 0) return 60;
    if (totalSec <= 90) return 15;        // 1.5分以下: 15秒刻み
    if (totalSec <= 180) return 30;       // 3分以下: 30秒刻み
    if (totalSec <= 420) return 60;       // 7分以下: 1分刻み (0:00, 1:00...)
    if (totalSec <= 840) return 120;      // 14分以下: 2分刻み (0:00, 2:00...)
    if (totalSec <= 2100) return 300;     // 35分以下: 5分刻み (0:00, 5:00, 10:00...)
    if (totalSec <= 4500) return 600;     // 75分以下: 10分刻み (0:00, 10:00, 20:00...)
    if (totalSec <= 7200) return 900;     // 2時間以下: 15分刻み (0:00, 15:00, 30:00, 45:00, 1:00:00...)
    if (totalSec <= 10800) return 1200;   // 3時間以下: 20分刻み (0:00, 20:00, 40:00, 1:00:00...)
    if (totalSec <= 18000) return 1800;   // 5時間以下: 30分刻み (0:00, 30:00, 1:00:00, 1:30:00...)
    return 3600;                          // 5時間超: 1時間刻み
  }

  getNiceDistanceStep(totalKm) {
    if (!totalKm || totalKm <= 0) return 1.0;
    if (totalKm <= 1.5) return 0.2;     // 1.5km以下: 0.2km刻み
    if (totalKm <= 3.5) return 0.5;     // 3.5km以下: 0.5km刻み
    if (totalKm <= 8.0) return 1.0;     // 8km以下: 1km刻み
    if (totalKm <= 16.0) return 2.0;    // 16km以下: 2km刻み
    if (totalKm <= 35.0) return 5.0;    // 35km以下: 5km刻み
    if (totalKm <= 75.0) return 10.0;   // 75km以下: 10km刻み
    if (totalKm <= 150.0) return 20.0;  // 150km以下: 20km刻み
    return 50.0;                        // 150km超: 50km刻み
  }

  formatDistanceTick(val) {
    if (val === null || val === undefined) return '';
    if (val === 0) return '0 km';
    if (Math.abs(val - Math.round(val)) < 0.001) {
      return `${Math.round(val)} km`;
    }
    return `${Number(val.toFixed(2))} km`;
  }

  updateFollowButton() {
    if (!this.btnFollowHistoryPoint) return;
    const isEn = window.i18n && window.i18n.getLanguage() === 'en';
    this.btnFollowHistoryPoint.classList.toggle('active', this.followPoint);
    this.btnFollowHistoryPoint.textContent = isEn
      ? (this.followPoint ? '📍 Auto-follow: ON' : '📍 Auto-follow: OFF')
      : (this.followPoint ? '📍 自動追従: ON' : '📍 自動追従: OFF');
  }

  setHrConfig(maxHr, restingHr) {
    if (maxHr) this.maxHeartRate = maxHr;
    if (restingHr) this.restingHeartRate = restingHr;
    if (this.currentPoints && this.currentPoints.length > 0) {
      this.renderHrZoneDistribution(this.currentPoints);
    }
  }

  setFtpConfig(ftp) {
    if (ftp && ftp > 0) this.ftp = ftp;
    if (this.currentPoints && this.currentPoints.length > 0) {
      this.renderPowerZoneDistribution(this.currentPoints, this.currentDetailSummary);
    }
  }

  getEffectiveFtp(detailSummary = this.currentDetailSummary) {
    const sumFtp = detailSummary && (detailSummary.ftp ?? detailSummary.Ftp);
    if (sumFtp && sumFtp > 0) return sumFtp;
    const sessFtp = this.selectedSession && (this.selectedSession.Ftp ?? this.selectedSession.ftp);
    if (sessFtp && sessFtp > 0) return sessFtp;
    return (this.ftp && this.ftp > 0) ? this.ftp : 200;
  }

  postMessage(action, payload = {}) {
    if (window.chrome && window.chrome.webview) {
      window.chrome.webview.postMessage({ action, ...payload });
    } else {
      console.log('[DevWebMessage]', action, payload);
    }
  }

  initMap() {
    const mapEl = document.getElementById('historyMapView');
    if (!mapEl) return;

    // Forza Horizon 6 8192x8192 マップ (Leaflet CRS.Simple 平面直交座標系)
    this.map = L.map('historyMapView', {
      crs: L.CRS.Simple,
      minZoom: -3,
      maxZoom: 3,
      zoomControl: true,
      attributionControl: false
    });

    const fullBounds = [[0, 0], [this.mapSize, this.mapSize]];
    const fullMapUrl = 'https://maps.local/fh6_japan_map_full_8192x8192.jpg';
    const imageOverlay = L.imageOverlay(fullMapUrl, fullBounds, {
      errorOverlayUrl: 'https://maps.local/fh6_japan_map_cropped_4608x5632.jpg'
    });
    imageOverlay.addTo(this.map);

    this.map.fitBounds(fullBounds);
    this.map.setMaxBounds([[-1000, -1000], [this.mapSize + 1000, this.mapSize + 1000]]);

    // コンテナリサイズ監視 (大画面やリサイズ時に即座に地図描画領域を更新)
    if (window.ResizeObserver) {
      const resizeObserver = new ResizeObserver(() => {
        if (this.map) {
          this.map.invalidateSize();
        }
      });
      resizeObserver.observe(mapEl);
    }
  }

  // リアルタイム追跡・キャリブレーションで設定された原点・スケール・Z反転の反映
  setMapConfig(config) {
    if (!config) return;
    let changed = false;
    if (typeof config.mapOriginX !== 'undefined') {
      const val = typeof config.mapOriginX === 'number' ? config.mapOriginX : (parseFloat(config.mapOriginX) || 0.0);
      if (Math.abs(this.mapOriginX - val) > 0.001) { this.mapOriginX = val; changed = true; }
    }
    if (typeof config.mapOriginZ !== 'undefined') {
      const val = typeof config.mapOriginZ === 'number' ? config.mapOriginZ : (parseFloat(config.mapOriginZ) || 0.0);
      if (Math.abs(this.mapOriginZ - val) > 0.001) { this.mapOriginZ = val; changed = true; }
    }
    if (typeof config.mapScale !== 'undefined') {
      const val = typeof config.mapScale === 'number' ? config.mapScale : (parseFloat(config.mapScale) || 0.252);
      if (Math.abs(this.mapScale - val) > 0.0005) { this.mapScale = val; changed = true; }
    }
    if (typeof config.invertZ !== 'undefined') {
      const val = Boolean(config.invertZ);
      if (this.invertZ !== val) { this.invertZ = val; changed = true; }
    }
    // リアルタイム追跡の設定が更新されたら、表示中の軌跡も最新の縮尺・位置に即座に追従再描画
    if (changed && this.currentPoints && this.currentPoints.length > 0) {
      this.redrawTrack(false);
    }
  }

  // 軌跡の再描画 (縮尺やオフセットの微調整時に即座に反映)
  redrawTrack(shouldFitBounds = false) {
    if (!this.map || !this.currentPoints || this.currentPoints.length === 0) return;

    if (this.trackPolyline) this.map.removeLayer(this.trackPolyline);
    if (this.racePolyline) {
      this.map.removeLayer(this.racePolyline);
      this.racePolyline = null;
    }
    this.raceSegmentLatLngs.clear();
    this.hideHoverPointOnMap();

    const segments = [];
    let currentSeg = [];
    const raceSegments = [];
    let currentRaceSeg = [];
    let currentRaceIdx = 0;

    for (let i = 0; i < this.currentPoints.length; i++) {
      const pt = this.currentPoints[i];
      const lat = pt.Latitude ?? pt.lat;
      const lon = pt.Longitude ?? pt.lon;

      let px, py;
      if (lat !== undefined && lon !== undefined && (lat !== 0 || lon !== 0)) {
        const pixel = this.gpsToPixel(lat, lon);
        px = pixel.px;
        py = pixel.py;
      } else {
        px = pt.PixelX ?? pt.pixelX ?? 4096;
        py = pt.PixelY ?? pt.pixelY ?? 4096;
      }

      const latLng = this.pixelToLatLng(px, py);
      const isTeleportFlag = (pt.IsTeleport === true || pt.isTeleport === true);

      let isJump = false;
      if (currentSeg.length > 0) {
        const last = currentSeg[currentSeg.length - 1];
        const dist = Math.hypot(latLng.lat - last.lat, latLng.lng - last.lng);

        // リアルタイム追跡(map.js)と同一のファストトラベル判定 (45px以上のジャンプまたはテレポートフラグ)
        isJump = isTeleportFlag || (dist >= 45.0);

        if (isJump) {
          // 移動前の軌跡セグメントを保存し、新しいセグメントを開始（直線を描かない）
          segments.push(currentSeg);
          currentSeg = [latLng];
        } else {
          currentSeg.push(latLng);
        }
      } else {
        currentSeg.push(latLng);
      }

      if (pt.IsInRace === true) {
        const rIdx = pt.RaceIndex || 1;
        if (!this.raceSegmentLatLngs.has(rIdx)) {
          this.raceSegmentLatLngs.set(rIdx, []);
        }
        this.raceSegmentLatLngs.get(rIdx).push(latLng);

        if (currentRaceSeg.length === 0) {
          currentRaceSeg = [latLng];
          currentRaceIdx = rIdx;
        } else if (isJump || rIdx !== currentRaceIdx) {
          raceSegments.push(currentRaceSeg);
          currentRaceSeg = [latLng];
          currentRaceIdx = rIdx;
        } else {
          currentRaceSeg.push(latLng);
        }
      } else if (currentRaceSeg.length > 0) {
        raceSegments.push(currentRaceSeg);
        currentRaceSeg = [];
        currentRaceIdx = 0;
      }
    }

    if (currentSeg.length > 0) {
      segments.push(currentSeg);
    }
    if (currentRaceSeg.length > 0) {
      raceSegments.push(currentRaceSeg);
    }

    if (segments.length === 0) {
      this.updateMapRaceLegend(false);
      return;
    }

    // Leaflet L.polyline は配列の配列（セグメントリスト）を渡すとセグメント間を繋がずに描画
    this.trackPolyline = L.polyline(segments, {
      color: '#06b6d4',
      weight: 4,
      opacity: 0.95,
      lineJoin: 'round',
      smoothFactor: 1.0
    }).addTo(this.map);

    if (raceSegments.length > 0) {
      this.racePolyline = L.polyline(raceSegments, {
        color: '#ef4444',
        weight: 5,
        opacity: 0.95,
        lineJoin: 'round',
        smoothFactor: 1.0
      }).addTo(this.map);
    }

    this.updateMapRaceLegend(raceSegments.length > 0);

    if (shouldFitBounds) {
      setTimeout(() => {
        this.fitRouteBounds();
      }, 80);
    }
  }

  updateMapRaceLegend(hasRace) {
    if (!this.histMapRaceLegend) return;
    if (!hasRace) {
      this.histMapRaceLegend.classList.add('hidden');
      this.histMapRaceLegend.innerHTML = '';
      return;
    }
    const isEn = window.i18n && window.i18n.getLanguage() === 'en';
    const frLabel = (window.i18n && window.i18n.t) ? window.i18n.t('history.mapLegendFreeroam') : (isEn ? 'Freeroam' : 'フリーライド');
    const raceLabel = (window.i18n && window.i18n.t) ? window.i18n.t('history.mapLegendRace') : (isEn ? 'Race Segment' : 'レース区間');
    this.histMapRaceLegend.innerHTML = `
      <span class="hist-map-legend-item"><span class="hist-map-legend-line freeroam"></span>${this.escapeHtml(frLabel)}</span>
      <span class="hist-map-legend-item"><span class="hist-map-legend-line race"></span>${this.escapeHtml(raceLabel)}</span>
    `;
    this.histMapRaceLegend.classList.remove('hidden');
  }

  focusRaceSegmentOnMap(raceIndex) {
    if (!this.map) return;
    const pts = this.raceSegmentLatLngs.get(raceIndex);
    if (!pts || pts.length === 0) return;
    const bounds = L.latLngBounds(pts);
    if (bounds.isValid()) {
      this.map.invalidateSize();
      this.map.fitBounds(bounds, { padding: [45, 45], maxZoom: 2 });
    }
  }

  // 擬似GPS座標 (緯度, 経度) をリアルタイム追跡と完全に同じ計算式で 8192ピクセル座標にマッピング
  gpsToPixel(lat, lon) {
    const worldX = (lon - 138.7274) * 91287.0;
    const worldZ = (35.3606 - lat) * 111139.0;
    const px = (this.mapSize / 2.0) + (worldX - this.mapOriginX) * this.mapScale;
    const py = this.invertZ
      ? (this.mapSize / 2.0) - (worldZ - this.mapOriginZ) * this.mapScale
      : (this.mapSize / 2.0) + (worldZ - this.mapOriginZ) * this.mapScale;
    return {
      px: Math.max(0, Math.min(this.mapSize, px)),
      py: Math.max(0, Math.min(this.mapSize, py))
    };
  }

  // 8192ピクセル座標 (左上 0,0 〜 右下 8192,8192) を Leaflet CRS.Simple に変換
  pixelToLatLng(px, py) {
    const lat = this.mapSize - py;
    const lng = px;
    return L.latLng(lat, lng);
  }

  fitRouteBounds() {
    if (this.map && this.trackPolyline) {
      const bounds = this.trackPolyline.getBounds();
      if (bounds.isValid()) {
        this.map.invalidateSize();
        this.map.fitBounds(bounds, { padding: [40, 40], maxZoom: 2 });
      }
    }
  }

  initChart() {
    const ctx = document.getElementById('historyChart');
    if (!ctx) return;

    const isEn = window.i18n && window.i18n.getLanguage() === 'en';

    const eleGradient = ctx.getContext('2d').createLinearGradient(0, 0, 0, 240);
    eleGradient.addColorStop(0, 'rgba(16, 185, 129, 0.28)');
    eleGradient.addColorStop(1, 'rgba(16, 185, 129, 0.0)');

    const self = this;
    const raceBandPlugin = {
      id: 'raceBands',
      beforeDatasetsDraw(chart) {
        const bands = self.raceBands;
        if (!bands || bands.length === 0) return;
        const xScale = chart.scales.x;
        const area = chart.chartArea;
        if (!xScale || !area) return;
        const hasWorkout = self.workoutBands && self.workoutBands.length > 0;
        const c = chart.ctx;
        c.save();
        c.beginPath();
        c.rect(area.left, area.top, area.right - area.left, area.bottom - area.top);
        c.clip();
        bands.forEach((b) => {
          let px0 = xScale.getPixelForValue(b.x0);
          let px1 = xScale.getPixelForValue(b.x1);
          if (px1 - px0 < 6) {
            px0 = Math.max(area.left, px0 - 3);
            px1 = Math.min(area.right, px0 + 6);
          }
          px0 = Math.max(area.left, px0);
          px1 = Math.min(area.right, px1);
          if (!(px1 > px0)) return;
          c.fillStyle = 'rgba(239, 68, 68, 0.14)';
          c.fillRect(px0, area.top, px1 - px0, area.bottom - area.top);
          c.fillStyle = 'rgba(239, 68, 68, 0.85)';
          c.fillRect(px0, area.top, px1 - px0, 3);
          const w = px1 - px0;
          if (w >= 24) {
            c.fillStyle = '#fca5a5';
            c.font = 'bold 10px Roboto Mono, monospace';
            const label = w >= 76 ? `🏁 RACE #${b.index}` : `🏁 R${b.index}`;
            const labelY = hasWorkout ? (area.bottom - 6) : (area.top + 14);
            c.fillText(label, px0 + 4, labelY);
          }
        });
        c.restore();
      }
    };

    const workoutBandPlugin = {
      id: 'workoutBands',
      beforeDatasetsDraw(chart) {
        const bands = self.workoutBands;
        if (!bands || bands.length === 0) return;
        const xScale = chart.scales.x;
        const area = chart.chartArea;
        if (!xScale || !area) return;
        const c = chart.ctx;
        c.save();
        c.beginPath();
        c.rect(area.left, area.top, area.right - area.left, area.bottom - area.top);
        c.clip();
        bands.forEach((b) => {
          const px0 = Math.max(area.left, xScale.getPixelForValue(b.x0));
          const px1 = Math.min(area.right, xScale.getPixelForValue(b.x1));
          if (!(px1 > px0)) return;
          c.globalAlpha = 0.13;
          c.fillStyle = b.color;
          c.fillRect(px0, area.top, px1 - px0, area.bottom - area.top);
          c.globalAlpha = 0.55;
          c.fillRect(px0, area.top, px1 - px0, 3);
          if (px1 - px0 > 22) {
            c.globalAlpha = 0.85;
            c.fillStyle = '#cbd5e1';
            c.font = '10px Roboto Mono, monospace';
            c.fillText(String(b.index + 1), px0 + 4, area.top + 14);
          }
        });
        c.restore();
      }
    };

    this.chart = new Chart(ctx, {
      type: 'line',
      data: {
        labels: [],
        datasets: [
          {
            label: isEn ? 'Elevation (m)' : '標高 (m)',
            data: [],
            yAxisID: 'yElevation',
            borderColor: '#10b981',
            borderWidth: 2,
            fill: true,
            backgroundColor: eleGradient,
            tension: 0.2,
            pointRadius: 0,
            pointHoverRadius: 4,
            order: 4
          },
          {
            label: isEn ? 'Speed (km/h)' : '速度 (km/h)',
            data: [],
            yAxisID: 'ySpeed',
            borderColor: '#06b6d4',
            borderWidth: 1.8,
            fill: false,
            tension: 0.2,
            pointRadius: 0,
            pointHoverRadius: 4,
            order: 2
          },
          {
            label: isEn ? 'Target Speed (km/h)' : '目標速度 (km/h)',
            data: [],
            yAxisID: 'ySpeed',
            borderColor: '#a855f7',
            borderWidth: 1.5,
            borderDash: [4, 4],
            fill: false,
            tension: 0.2,
            pointRadius: 0,
            pointHoverRadius: 4,
            order: 3
          },
          {
            label: isEn ? 'Power (W)' : 'パワー (W)',
            data: [],
            yAxisID: 'yPower',
            borderColor: '#f59e0b',
            borderWidth: 1.8,
            fill: false,
            tension: 0.2,
            pointRadius: 0,
            pointHoverRadius: 4,
            order: 1
          },
          {
            label: isEn ? 'Heart Rate (bpm)' : '心拍数 (bpm)',
            data: [],
            yAxisID: 'yHeartRate',
            borderColor: '#f43f5e',
            borderWidth: 1.8,
            fill: false,
            tension: 0.2,
            pointRadius: 0,
            pointHoverRadius: 4,
            order: 4
          },
          {
            label: isEn ? 'Target Power (W)' : '目標パワー (W)',
            data: [],
            yAxisID: 'yPower',
            borderColor: '#e879f9',
            borderWidth: 2,
            borderDash: [6, 3],
            fill: false,
            stepped: true,
            spanGaps: false,
            pointRadius: 0,
            pointHoverRadius: 4,
            order: 1
          }
        ]
      },
      plugins: [raceBandPlugin, workoutBandPlugin],
      options: {
        responsive: true,
        maintainAspectRatio: false,
        animation: { duration: 250 },
        interaction: {
          mode: 'index',
          axis: 'x',
          intersect: false
        },
        onHover: (event, elements) => {
          if (elements && elements.length > 0) {
            const index = elements[0].index;
            this.showHoverPointOnMap(index);
          } else {
            this.hideHoverPointOnMap();
          }
        },
        scales: {
          x: {
            type: 'linear',
            min: 0,
            grid: { color: 'rgba(255, 255, 255, 0.05)' },
            ticks: {
              color: '#94a3b8',
              font: { family: 'Roboto Mono', size: 10 },
              maxTicksLimit: 12,
              callback: (val) => {
                if (this.chartAxisMode === 'time') {
                  return this.formatElapsed(val, (this.maxSessionSec || 0) >= 3600);
                }
                return this.formatDistanceTick(val);
              }
            },
            title: {
              display: true,
              text: this.getChartXAxisTitle(isEn),
              color: '#64748b',
              font: { size: 11, weight: 'bold' }
            }
          },
          yElevation: {
            type: 'linear',
            display: true,
            position: 'left',
            grid: { color: 'rgba(255, 255, 255, 0.05)' },
            ticks: {
              color: '#10b981',
              font: { family: 'Roboto Mono', size: 10 }
            },
            title: {
              display: true,
              text: isEn ? 'Elevation (m)' : '標高 (m)',
              color: '#10b981',
              font: { size: 11, weight: 'bold' }
            }
          },
          ySpeed: {
            type: 'linear',
            display: true,
            position: 'right',
            min: 0,
            suggestedMax: 60,
            grid: { drawOnChartArea: false },
            ticks: {
              color: '#06b6d4',
              font: { family: 'Roboto Mono', size: 10 }
            },
            title: {
              display: true,
              text: isEn ? 'Speed (km/h)' : '速度 (km/h)',
              color: '#06b6d4',
              font: { size: 11, weight: 'bold' }
            }
          },
          yPower: {
            type: 'linear',
            display: true,
            position: 'right',
            min: 0,
            suggestedMax: 300,
            grid: { drawOnChartArea: false },
            ticks: {
              color: '#f59e0b',
              font: { family: 'Roboto Mono', size: 10 }
            },
            title: {
              display: true,
              text: isEn ? 'Power (W)' : 'パワー (W)',
              color: '#f59e0b',
              font: { size: 11, weight: 'bold' }
            }
          },
          yHeartRate: {
            type: 'linear',
            display: true,
            position: 'right',
            min: 40,
            suggestedMax: 200,
            grid: { drawOnChartArea: false },
            ticks: {
              color: '#f43f5e',
              font: { family: 'Roboto Mono', size: 10 }
            },
            title: {
              display: true,
              text: isEn ? 'Heart Rate (bpm)' : '心拍 (bpm)',
              color: '#f43f5e',
              font: { size: 11, weight: 'bold' }
            }
          }
        },
        plugins: {
          legend: {
            display: true,
            position: 'top',
            align: 'end',
            labels: {
              color: '#cbd5e1',
              font: { family: 'Inter, sans-serif', size: 11, weight: '600' },
              usePointStyle: true,
              boxWidth: 8,
              padding: 12,
              filter: (legendItem) => legendItem.datasetIndex !== 5 || !!this.hasWorkoutData
            }
          },
          tooltip: {
            backgroundColor: 'rgba(18, 24, 36, 0.95)',
            titleFont: { family: 'Roboto Mono', size: 11, weight: 'bold' },
            bodyFont: { family: 'Roboto Mono', size: 10 },
            borderColor: 'rgba(255, 255, 255, 0.12)',
            borderWidth: 1,
            padding: 8,
            callbacks: {
              title: (items) => {
                if (!items.length) return '';
                const isEnNow = window.i18n && window.i18n.getLanguage() === 'en';
                const idx = items[0].dataIndex;
                const pt = this.chartPoints && this.chartPoints[idx];
                if (pt) {
                  const distStr = `${(pt.DistanceKm ?? pt.distKm ?? 0).toFixed(2)} km`;
                  const timeStr = this.formatElapsed(pt._elapsedSec ?? 0, (this.maxSessionSec ?? 0) >= 3600);
                  if (this.chartAxisMode === 'time') {
                    return isEnNow ? `Time: ${timeStr} (${distStr})` : `時間: ${timeStr} (${distStr})`;
                  } else {
                    return isEnNow ? `Distance: ${distStr} (${timeStr})` : `距離: ${distStr} (${timeStr})`;
                  }
                }
                return items[0].label;
              },
              afterTitle: (items) => {
                if (!items.length) return '';
                const isEnNow = window.i18n && window.i18n.getLanguage() === 'en';
                const idx = items[0].dataIndex;
                const pt = this.chartPoints && this.chartPoints[idx];
                if (!pt || pt.IsInRace !== true) return '';
                const parts = [`🏁 ${isEnNow ? 'RACE' : 'レース'} #${pt.RaceIndex || 1}`];
                if (pt.RacePosition > 0) parts.push(isEnNow ? `P${pt.RacePosition}` : `${pt.RacePosition}位`);
                if (pt.LapNumber > 0) parts.push(`Lap ${pt.LapNumber + 1}`);
                if (pt.RaceTimeSec > 0) parts.push(this.formatElapsed(pt.RaceTimeSec));
                return parts.join(' | ');
              },
              label: (context) => {
                const isEnNow = window.i18n && window.i18n.getLanguage() === 'en';
                const val = context.parsed.y;
                if (val === null || val === undefined) return '';
                if (context.datasetIndex === 0) return isEnNow ? ` Elevation: ${val.toFixed(1)} m` : ` 標高: ${val.toFixed(1)} m`;
                if (context.datasetIndex === 1) return isEnNow ? ` Speed: ${val.toFixed(1)} km/h` : ` 速度: ${val.toFixed(1)} km/h`;
                if (context.datasetIndex === 2) return isEnNow ? ` Target Speed: ${val.toFixed(1)} km/h` : ` 目標速度: ${val.toFixed(1)} km/h`;
                if (context.datasetIndex === 3) {
                  const pwrVal = Math.round(val);
                  let zText = '';
                  if (pwrVal > 0 && window.getPowerZone) {
                    const effFtp = this.getEffectiveFtp();
                    const z = window.getPowerZone(pwrVal, effFtp);
                    if (z && z.zone > 0) zText = ` (${z.shortName} ${z.name})`;
                  }
                  return isEnNow ? ` Power: ${pwrVal} W${zText}` : ` パワー: ${pwrVal} W${zText}`;
                }
                if (context.datasetIndex === 5) {
                  const idxW = context.dataIndex;
                  const ptW = this.chartPoints && this.chartPoints[idxW];
                  let segText = '';
                  if (ptW && ptW.WorkoutSegmentIndex !== undefined && ptW.WorkoutSegmentIndex !== null) {
                    const segs = (this.currentWorkout && this.currentWorkout.segments) || [];
                    const sg = segs.find(x => x.Index === ptW.WorkoutSegmentIndex);
                    segText = ` [#${ptW.WorkoutSegmentIndex + 1}${sg ? ' ' + sg.Type : ''}]`;
                  }
                  return isEnNow ? ` Target Power: ${Math.round(val)} W${segText}` : ` 目標パワー: ${Math.round(val)} W${segText}`;
                }
                if (context.datasetIndex === 4) {
                  const hrVal = Math.round(val);
                  let zText = '';
                  if (hrVal > 0 && window.getHrZone) {
                    const z = window.getHrZone(hrVal, this.maxHeartRate, this.restingHeartRate);
                    if (z && z.zone > 0) zText = ` (${z.shortName} ${z.name})`;
                  }
                  return isEnNow ? ` Heart Rate: ${hrVal} bpm${zText}` : ` 心拍数: ${hrVal} bpm${zText}`;
                }
                return ` ${context.dataset.label}: ${val}`;
              }
            }
          }
        }
      }
    });

    ctx.addEventListener('mouseleave', () => {
      this.hideHoverPointOnMap();
    });
  }

  updateChartLanguage() {
    if (!this.chart) return;
    const isEn = window.i18n && window.i18n.getLanguage() === 'en';

    if (this.chart.data && this.chart.data.datasets && this.chart.data.datasets.length >= 5) {
      this.chart.data.datasets[0].label = isEn ? 'Elevation (m)' : '標高 (m)';
      this.chart.data.datasets[1].label = isEn ? 'Speed (km/h)' : '速度 (km/h)';
      this.chart.data.datasets[2].label = isEn ? 'Target Speed (km/h)' : '目標速度 (km/h)';
      this.chart.data.datasets[3].label = isEn ? 'Power (W)' : 'パワー (W)';
      this.chart.data.datasets[4].label = isEn ? 'Heart Rate (bpm)' : '心拍数 (bpm)';
      if (this.chart.data.datasets[5]) this.chart.data.datasets[5].label = isEn ? 'Target Power (W)' : '目標パワー (W)';
    }

    if (this.chart.options && this.chart.options.scales) {
      const s = this.chart.options.scales;
      if (s.x && s.x.title) s.x.title.text = this.getChartXAxisTitle(isEn);
      if (s.yElevation && s.yElevation.title) s.yElevation.title.text = isEn ? 'Elevation (m)' : '標高 (m)';
      if (s.ySpeed && s.ySpeed.title) s.ySpeed.title.text = isEn ? 'Speed (km/h)' : '速度 (km/h)';
      if (s.yPower && s.yPower.title) s.yPower.title.text = isEn ? 'Power (W)' : 'パワー (W)';
      if (s.yHeartRate && s.yHeartRate.title) s.yHeartRate.title.text = isEn ? 'Heart Rate (bpm)' : '心拍 (bpm)';
    }

    this.chart.update('none');
  }

  refreshList(selectFileName = null) {
    if (selectFileName) {
      this.pendingSelectFileName = selectFileName;
    }
    if (this.listContainer) {
      const isEn = window.i18n && window.i18n.getLanguage() === 'en';
      this.listContainer.innerHTML = `<div class="history-loading">${isEn ? 'Loading history...' : '履歴を読み込み中...'}</div>`;
    }
    this.postMessage('getHistoryList');
  }

  handleHistoryList(list) {
    this.historyList = list || [];
    if (!this.listContainer) return;

    if (this.historyList.length === 0) {
      const isEn = window.i18n && window.i18n.getLanguage() === 'en';
      this.listContainer.innerHTML = `<div class="history-empty">${isEn ? 'No saved activity logs' : '保存された走行ログはありません'}</div>`;
      this.showEmptyState();
      return;
    }

    this.listContainer.innerHTML = '';
    this.historyList.forEach((item, index) => {
      const card = document.createElement('div');
      card.className = 'history-card';
      if (this.selectedSession && this.selectedSession.FileName === item.FileName) {
        card.classList.add('active');
      }

      // 日時フォーマット
      const dateStr = this.formatDate(item.StartTime);
      const movingTimeStr = this.formatSeconds(item.MovingDurationSec);
      const isEn = window.i18n && window.i18n.getLanguage() === 'en';

      const itemTss = typeof item.Tss === 'number' && item.Tss > 0
        ? item.Tss
        : (item.MovingDurationSec > 0 && (item.NormalizedPowerWatts > 0 || item.AvgPowerWatts > 0)
          ? ((item.MovingDurationSec * Math.pow(item.NormalizedPowerWatts || item.AvgPowerWatts, 2)) / (Math.pow(item.Ftp || 200, 2) * 3600)) * 100
          : 0);

      card.innerHTML = `
        <div class="h-card-header">
          <span class="h-card-date">${dateStr}</span>
          <span class="h-card-time">⏱ ${movingTimeStr}</span>
        </div>
        ${item.WorkoutTitle ? `<div class="h-card-workout" title="${this.escapeHtml(item.WorkoutTitle)}">🏋 ${this.escapeHtml(item.WorkoutTitle)}</div>` : ''}
        ${item.RaceCount > 0 ? `<div class="h-card-race">🏁 ${isEn ? `${item.RaceCount} Race${item.RaceCount > 1 ? 's' : ''}` : `レース ${item.RaceCount}区間`} (${(item.RaceDistanceKm || 0).toFixed(1)} km / ${this.formatSeconds(item.RaceDurationSec || 0)})</div>` : ''}
        <div class="h-card-stats">
          <div class="h-stat-mini">
            <span class="h-stat-mini-label">${isEn ? 'Distance' : '距離'}</span>
            <span class="h-stat-mini-val text-orange">${item.DistanceKm.toFixed(2)} km</span>
          </div>
          <div class="h-stat-mini">
            <span class="h-stat-mini-label">${isEn ? 'Elev Gain' : '獲得標高'}</span>
            <span class="h-stat-mini-val text-green">+${Math.round(item.ElevationGainM)} m</span>
          </div>
          <div class="h-stat-mini">
            <span class="h-stat-mini-label">${isEn ? 'Avg Power' : '平均パワー'}</span>
            <span class="h-stat-mini-val text-amber">${Math.round(item.AvgPowerWatts)} W</span>
          </div>
          <div class="h-stat-mini">
            <span class="h-stat-mini-label">TSS</span>
            <span class="h-stat-mini-val text-amber">${Math.round(itemTss)}</span>
          </div>
        </div>
      `;

      card.addEventListener('click', () => {
        this.selectSession(item);
      });

      this.listContainer.appendChild(card);
    });

    // 保存直後など自動選択が予約されている場合は該当セッションを優先選択
    if (this.pendingSelectFileName) {
      const pendingTarget = this.historyList.find(
        x => x.FileName && x.FileName.toLowerCase() === this.pendingSelectFileName.toLowerCase()
      );
      if (pendingTarget) {
        this.pendingSelectFileName = null;
        this.selectSession(pendingTarget);
        return;
      }
    }

    // 選択されていない場合、先頭（最新）を自動選択
    if (this.selectedSession) {
      const updated = this.historyList.find(x => x.FileName === this.selectedSession.FileName);
      if (updated) {
        this.selectedSession = updated;
        this.updateSessionStats();
      } else if (this.historyList.length > 0) {
        this.selectSession(this.historyList[0]);
      }
    } else if (this.historyList.length > 0) {
      this.selectSession(this.historyList[0]);
    }
  }

  updateSessionStats() {
    if (!this.selectedSession) return;
    const item = this.selectedSession;
    const isEn = window.i18n && window.i18n.getLanguage() === 'en';

    if (this.histTitleDate) this.histTitleDate.textContent = this.formatDate(item.StartTime);
    if (this.histSessionIdBadge) this.histSessionIdBadge.textContent = `ID: ${item.SessionId || item.FileName.replace('.json', '')}`;
    if (this.histMovingTime) this.histMovingTime.textContent = this.formatSeconds(item.MovingDurationSec);
    if (this.histTotalTime) this.histTotalTime.textContent = isEn ? `Total: ${this.formatSeconds(item.TotalDurationSec)}` : `総時間: ${this.formatSeconds(item.TotalDurationSec)}`;
    if (this.histDistance) this.histDistance.textContent = `${item.DistanceKm.toFixed(2)} km`;
    if (this.histAvgSpeed) this.histAvgSpeed.textContent = isEn ? `Avg: ${item.AvgSpeedKmh.toFixed(1)} km/h` : `平均: ${item.AvgSpeedKmh.toFixed(1)} km/h`;
    if (this.histElevationGain) this.histElevationGain.textContent = `+${Math.round(item.ElevationGainM)} m`;
    if (this.histMaxSpeed) this.histMaxSpeed.textContent = isEn ? `Max: ${item.MaxSpeedKmh.toFixed(1)} km/h` : `最高速: ${item.MaxSpeedKmh.toFixed(1)} km/h`;
    if (this.histAvgPower) this.histAvgPower.textContent = `${Math.round(item.AvgPowerWatts)} W`;
    if (this.histMaxPower) this.histMaxPower.textContent = `NP: ${Math.round(item.NormalizedPowerWatts)}W / Max: ${Math.round(item.MaxPowerWatts)}W`;
    if (this.histCalories) this.histCalories.textContent = `${Math.round(item.CaloriesKcal)} kcal`;
    if (this.histAvgCadence) this.histAvgCadence.textContent = isEn ? `Avg Cadence: ${Math.round(item.AvgCadence)} rpm` : `平均ケイデンス: ${Math.round(item.AvgCadence)} rpm`;

    // TSS & IF スタッツ
    const tssVal = typeof item.Tss === 'number' && item.Tss > 0
      ? item.Tss
      : (item.MovingDurationSec > 0 && (item.NormalizedPowerWatts > 0 || item.AvgPowerWatts > 0)
        ? ((item.MovingDurationSec * Math.pow(item.NormalizedPowerWatts || item.AvgPowerWatts, 2)) / (Math.pow(item.Ftp || 200, 2) * 3600)) * 100
        : 0);

    const ifVal = typeof item.IntensityFactor === 'number' && item.IntensityFactor > 0
      ? item.IntensityFactor
      : ((item.NormalizedPowerWatts || item.AvgPowerWatts || 0) > 0 && (item.Ftp || 200) > 0
        ? (item.NormalizedPowerWatts || item.AvgPowerWatts) / (item.Ftp || 200)
        : 0);

    if (this.histTss) this.histTss.textContent = tssVal.toFixed(1);
    if (this.histIf) {
      const ifText = ifVal > 0 ? ifVal.toFixed(2) : '--';
      const npVal = Math.round(item.NormalizedPowerWatts || item.AvgPowerWatts || 0);
      const npText = npVal > 0 ? `${npVal}W` : '--W';
      this.histIf.textContent = `IF: ${ifText} (NP: ${npText})`;
    }

    // 心拍スタッツ
    const avgHr = Math.round(item.AvgHeartRate || 0);
    const maxHr = Math.round(item.MaxHeartRate || 0);
    if (this.histAvgHr) {
      this.histAvgHr.textContent = avgHr > 0 ? `${avgHr} bpm` : '-- bpm';
    }
    if (this.histMaxHr) {
      if (maxHr > 0) {
        const z = window.getHrZone ? window.getHrZone(maxHr, this.maxHeartRate, this.restingHeartRate) : null;
        this.histMaxHr.textContent = `Max: ${maxHr} bpm${z && z.zone > 0 ? ` (${z.shortName})` : ''}`;
      } else {
        this.histMaxHr.textContent = 'Max: -- bpm';
      }
    }
  }

  selectSession(item) {
    if (
      this.pendingSelectFileName &&
      item &&
      item.FileName &&
      item.FileName.toLowerCase() !== this.pendingSelectFileName.toLowerCase()
    ) {
      this.pendingSelectFileName = null;
    }
    this.selectedSession = item;
    this.hideHoverPointOnMap();

    // リストの選択ハイライト更新
    if (this.listContainer) {
      const cards = this.listContainer.querySelectorAll('.history-card');
      cards.forEach((c, idx) => {
        if (this.historyList[idx] && this.historyList[idx].FileName === item.FileName) {
          c.classList.add('active');
          if (typeof c.scrollIntoView === 'function') {
            c.scrollIntoView({ block: 'nearest' });
          }
        } else {
          c.classList.remove('active');
        }
      });
    }

    // 詳細表示
    if (this.emptyState) this.emptyState.classList.add('hidden');
    if (this.detailPane) this.detailPane.classList.remove('hidden');

    // サマリースタッツの即時反映
    this.updateSessionStats();

    // 詳細データ（トラックポイント配列）を取得要求
    this.postMessage('getHistoryDetail', { fileName: item.FileName });
  }

  handleHistoryDetail(data, meta) {
    if (meta) {
      this.setMapConfig(meta);
    }
    if (!data || !data.points) return;
    const points = data.points;
    this.currentPoints = points;
    this.currentDetailSummary = data.summary || null;
    this.currentWorkout = data.workout || null;
    this.renderWorkoutSummary(this.currentWorkout);

    this.currentRaces = (Array.isArray(data.races) && data.races.length > 0)
      ? data.races
      : this.buildFallbackRaceRecords(points);
    this.renderRaceSummary(this.currentRaces);

    // 1. 地図にトラックポイント描画 (リアルタイムマップ追跡の位置合わせと完全に一致)
    this.redrawTrack(true);

    // 2. 心拍ゾーン分布およびパワーゾーン分布の計算・描画
    this.renderHrZoneDistribution(points);
    this.renderPowerZoneDistribution(points, this.currentDetailSummary);

    // 3. 過去グラフ（Chart.js）描画
    this.renderChartData(points);
  }

  renderChartData(points) {
    if (!this.chart || !points || points.length === 0) return;

    const isEn = window.i18n && window.i18n.getLanguage() === 'en';
    const dataElevation = [];
    const dataSpeed = [];
    const dataTargetSpeed = [];
    const dataPower = [];
    const dataHeartRate = [];
    const dataWorkoutTarget = [];
    this.hasWorkoutData = false;
    this.workoutBands = [];
    this.chartPoints = [];

    // 開始タイムスタンプの検証・取得
    let hasValidTimestamps = false;
    let startMs = null;
    if (points.length > 0) {
      const firstTime = points[0].Timestamp ?? points[0].timestamp ?? points[0].time;
      const lastTime = points[points.length - 1].Timestamp ?? points[points.length - 1].timestamp ?? points[points.length - 1].time;
      if (firstTime && lastTime) {
        const t0 = new Date(firstTime).getTime();
        const t1 = new Date(lastTime).getTime();
        if (!isNaN(t0) && !isNaN(t1) && t1 > t0) {
          startMs = t0;
          hasValidTimestamps = true;
        }
      }
    }

    // 全体の最大経過秒数を計算
    let maxSec = 0;
    if (this.selectedSession && this.selectedSession.TotalDurationSec && this.selectedSession.TotalDurationSec > 0) {
      maxSec = this.selectedSession.TotalDurationSec;
    } else if (this.selectedSession && this.selectedSession.MovingDurationSec && this.selectedSession.MovingDurationSec > 0) {
      maxSec = this.selectedSession.MovingDurationSec;
    }

    // 全体の最大距離を計算
    let maxDistKm = (this.selectedSession && this.selectedSession.DistanceKm) || 0;

    let lastElapsedSec = 0;
    let lastDistKm = 0;

    // 全ポイントの経過秒・距離を事前計算（レース帯をダウンサンプリングに依存せず正確に生成するため）
    for (let i = 0; i < points.length; i++) {
      const pt = points[i];
      let elapsedSec = 0;
      if (hasValidTimestamps && startMs !== null) {
        const ptTime = pt.Timestamp ?? pt.timestamp ?? pt.time;
        const t = ptTime ? new Date(ptTime).getTime() : NaN;
        if (!isNaN(t) && t >= startMs) {
          elapsedSec = Math.round((t - startMs) / 1000);
        } else {
          elapsedSec = i;
        }
      } else if (this.selectedSession && this.selectedSession.MovingDurationSec > 0) {
        elapsedSec = Math.round((i / (points.length - 1 || 1)) * this.selectedSession.MovingDurationSec);
      } else {
        elapsedSec = i;
      }
      elapsedSec = Math.max(lastElapsedSec, elapsedSec);
      lastElapsedSec = elapsedSec;
      pt._elapsedSec = elapsedSec;

      let distKm = Math.round((pt.DistanceKm ?? pt.distKm ?? 0) * 100) / 100;
      distKm = Math.max(lastDistKm, distKm);
      lastDistKm = distKm;
      pt._distKm = distKm;
    }

    // レース区間帯 (全ポイント基準で算出し、距離/時間軸切替に自動追従)
    this.raceBands = [];
    {
      const xOf = (p) => this.chartAxisMode === 'time' ? p._elapsedSec : p._distKm;
      let curBand = null;
      for (let i = 0; i < points.length; i++) {
        const p = points[i];
        if (p.IsInRace === true) {
          const rIdx = p.RaceIndex || 1;
          if (!curBand || curBand.index !== rIdx) {
            curBand = { index: rIdx, x0: xOf(p), x1: xOf(p) };
            this.raceBands.push(curBand);
          }
          curBand.x1 = xOf(p);
        } else {
          curBand = null;
        }
      }
    }

    // 350点程度にダウンサンプリング（高頻度記録でもスムーズ描画、レース境界点は必ず含める）
    const step = Math.max(1, Math.ceil(points.length / 350));

    const addChartPoint = (pt) => {
      const elapsedSec = pt._elapsedSec;
      const distKm = pt._distKm;

      this.chartPoints.push(pt);

      const xVal = this.chartAxisMode === 'time' ? elapsedSec : distKm;
      const ele = Math.round((pt.Elevation ?? pt.ele ?? 0) * 10) / 10;
      const spd = Math.round((pt.SpeedKmh ?? pt.speed ?? 0) * 10) / 10;
      const tgtSpd = Math.round((pt.TargetSpeedKmh ?? pt.targetSpeed ?? 0) * 10) / 10;
      const pwr = Math.round(pt.Power ?? pt.power ?? 0);
      const hr = Math.round(pt.HeartRate ?? pt.hr ?? 0);

      dataElevation.push({ x: xVal, y: ele });
      dataSpeed.push({ x: xVal, y: spd });
      dataTargetSpeed.push({ x: xVal, y: tgtSpd });
      dataPower.push({ x: xVal, y: pwr });
      dataHeartRate.push({ x: xVal, y: hr });
      const wTgt = pt.WorkoutTargetPower;
      if (wTgt !== undefined && wTgt !== null) {
        this.hasWorkoutData = true;
        dataWorkoutTarget.push({ x: xVal, y: Math.round(wTgt) });
      } else {
        dataWorkoutTarget.push({ x: xVal, y: null });
      }
    };

    for (let i = 0; i < points.length; i++) {
      const isFirst = i === 0;
      const isLast = i === points.length - 1;
      const isSample = (i % step === 0);
      const isRaceBoundary = i > 0 && (
        (points[i].IsInRace === true) !== (points[i - 1].IsInRace === true) ||
        (points[i].IsInRace === true && (points[i].RaceIndex || 1) !== (points[i - 1].RaceIndex || 1))
      );
      if (isFirst || isLast || isSample || isRaceBoundary) {
        addChartPoint(points[i]);
      }
    }

    // ワークアウトのブロック区間 (連続する同一ブロック番号を1帯とする)
    if (this.hasWorkoutData) {
      const xOf = (p) => this.chartAxisMode === 'time' ? p._elapsedSec : p._distKm;
      const wFtp = (this.currentWorkout && this.currentWorkout.ftp) || this.getEffectiveFtp();
      const runs = [];
      let cur = null;
      this.chartPoints.forEach((p) => {
        const si = p.WorkoutSegmentIndex;
        if (si === undefined || si === null) { cur = null; return; }
        if (!cur || cur.index !== si) {
          cur = { index: si, x0: xOf(p), x1: xOf(p), target: p.WorkoutTargetPower || 0 };
          runs.push(cur);
        }
        cur.x1 = xOf(p);
      });
      for (let i = 0; i < runs.length; i++) {
        if (i + 1 < runs.length && runs[i + 1].x0 >= runs[i].x1) runs[i].x1 = runs[i + 1].x0;
        const z = window.getPowerZone ? window.getPowerZone(runs[i].target, wFtp) : null;
        runs[i].color = (z && z.color) || '#e879f9';
      }
      this.workoutBands = runs;
    }

    maxSec = Math.max(maxSec, lastElapsedSec);
    if (maxSec <= 0) maxSec = 60;
    this.maxSessionSec = maxSec;

    maxDistKm = Math.max(maxDistKm, lastDistKm);
    if (maxDistKm <= 0) maxDistKm = 1.0;

    const forceHours = maxSec >= 3600;

    // X軸（linear）のレンジ・目盛り幅・コールバック設定
    if (this.chart.options && this.chart.options.scales && this.chart.options.scales.x) {
      const xScale = this.chart.options.scales.x;
      xScale.type = 'linear';
      xScale.min = 0;

      if (this.chartAxisMode === 'time') {
        const timeStep = this.getNiceTimeStep(maxSec);
        const chartMax = Math.ceil(maxSec / timeStep) * timeStep || timeStep;
        xScale.max = chartMax;
        if (!xScale.ticks) xScale.ticks = {};
        xScale.ticks.autoSkip = false;
        xScale.ticks.stepSize = timeStep;
        xScale.ticks.callback = (val) => this.formatElapsed(val, forceHours);
        if (xScale.title) xScale.title.text = isEn ? 'Time (Elapsed)' : '経過時間';

        xScale.afterBuildTicks = (axis) => {
          const ticks = [];
          for (let v = 0; v <= axis.max + 0.001; v += timeStep) {
            ticks.push({ value: Math.round(v) });
          }
          axis.ticks = ticks;
        };
      } else {
        const distStep = this.getNiceDistanceStep(maxDistKm);
        const chartMax = Math.ceil((maxDistKm * 1000) / (distStep * 1000)) * (distStep * 1000) / 1000 || distStep;
        xScale.max = chartMax;
        if (!xScale.ticks) xScale.ticks = {};
        xScale.ticks.autoSkip = false;
        xScale.ticks.stepSize = distStep;
        xScale.ticks.callback = (val) => this.formatDistanceTick(val);
        if (xScale.title) xScale.title.text = isEn ? 'Distance (km)' : '走行距離 (km)';

        xScale.afterBuildTicks = (axis) => {
          const ticks = [];
          for (let v = 0; v <= axis.max + 0.0001; v += distStep) {
            ticks.push({ value: Math.round(v * 1000) / 1000 });
          }
          axis.ticks = ticks;
        };
      }
    }

    this.chart.data.labels = []; // linear 軸では labels 配列は空にして各データ点の x 値を使用
    this.chart.data.datasets[0].data = dataElevation;
    this.chart.data.datasets[1].data = dataSpeed;
    this.chart.data.datasets[2].data = dataTargetSpeed;
    this.chart.data.datasets[3].data = dataPower;
    this.chart.data.datasets[4].data = dataHeartRate;
    if (this.chart.data.datasets[5]) this.chart.data.datasets[5].data = dataWorkoutTarget;
    this.chart.update();

    setTimeout(() => {
      if (this.chart) this.chart.resize();
    }, 50);
  }

  escapeHtml(str) {
    return String(str ?? '').replace(/[&<>"']/g, (ch) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[ch]));
  }

  // ワークアウト実施セッションの概要カードを描画 (未実施・旧ログでは非表示)
  renderWorkoutSummary(workout) {
    const section = document.getElementById('histWorkoutSection');
    const body = document.getElementById('histWorkoutBody');
    if (!section || !body) return;
    if (!workout) {
      section.classList.add('hidden');
      body.innerHTML = '';
      return;
    }
    const isEn = window.i18n && window.i18n.getLanguage() === 'en';
    const fmt = (sec) => this.formatSeconds(sec || 0);
    const status = workout.completed
      ? (isEn ? '✅ Completed' : '✅ 完了')
      : (isEn ? '⏹ Stopped early' : '⏹ 途中終了');
    const comp = (workout.complianceTimeInTargetPct ?? 0).toFixed(1);
    const rows = (workout.segments || []).map((s) => {
      const diff = Math.round(s.AvgWatts - s.TargetWatts);
      const diffCls = Math.abs(diff) <= s.TargetWatts * 0.05 ? 'wk-ok' : 'wk-ng';
      return `<tr>
        <td>${s.Index + 1}</td>
        <td>${this.escapeHtml(s.Type)}</td>
        <td>${fmt(s.StartSec)}</td>
        <td>${fmt(s.DurationSec)}</td>
        <td>${Math.round(s.TargetWatts)} W</td>
        <td>${Math.round(s.AvgWatts)} W</td>
        <td class="${diffCls}">${diff > 0 ? '+' : ''}${diff} W</td>
      </tr>`;
    }).join('');

    body.innerHTML = `
      <div class="hist-workout-head">
        <span class="hist-workout-title">🏋 ${this.escapeHtml(workout.title)}</span>
        <span class="hist-workout-status">${status}</span>
      </div>
      <div class="hist-workout-stats">
        <div><span class="lbl">${isEn ? 'Planned' : '計画時間'}</span><span class="val">${fmt(workout.plannedDurationSec)}</span></div>
        <div><span class="lbl">${isEn ? 'Actual' : '実施時間'}</span><span class="val">${fmt(workout.actualDurationSec)}</span></div>
        <div><span class="lbl">FTP</span><span class="val">${Math.round(workout.ftp || 0)} W</span></div>
        <div><span class="lbl">${isEn ? 'In target (±5%)' : '目標達成率 (±5%)'}</span><span class="val text-amber">${comp}%</span></div>
      </div>
      <table class="hist-workout-table">
        <thead><tr>
          <th>#</th><th>${isEn ? 'Type' : '種別'}</th><th>${isEn ? 'Start' : '開始'}</th><th>${isEn ? 'Length' : '長さ'}</th>
          <th>${isEn ? 'Target' : '目標'}</th><th>${isEn ? 'Avg' : '平均'}</th><th>${isEn ? 'Diff' : '差'}</th>
        </tr></thead>
        <tbody>${rows}</tbody>
      </table>`;
    section.classList.remove('hidden');
  }

  // data.races 未存在時のフォールバック集計
  buildFallbackRaceRecords(points) {
    if (!points || points.length === 0) return [];
    const t0 = points[0].Timestamp ? new Date(points[0].Timestamp).getTime() : NaN;
    const groups = [];
    let cur = null;
    for (const p of points) {
      if (p.IsInRace === true) {
        const idx = p.RaceIndex || 1;
        if (!cur || cur.index !== idx) {
          cur = { index: idx, pts: [] };
          groups.push(cur);
        }
        cur.pts.push(p);
      } else {
        cur = null;
      }
    }
    return groups.map(g => {
      const first = g.pts[0];
      const last = g.pts[g.pts.length - 1];
      const ft = first.Timestamp ? new Date(first.Timestamp).getTime() : NaN;
      const lt = last.Timestamp ? new Date(last.Timestamp).getTime() : NaN;
      const startElapsedSec = (!isNaN(t0) && !isNaN(ft)) ? Math.max(0, (ft - t0) / 1000) : 0;
      const durationSec = (!isNaN(ft) && !isNaN(lt) && lt > ft) ? (lt - ft) / 1000 : g.pts.length;
      const startDistanceKm = first.DistanceKm ?? first.distKm ?? 0;
      const endDistanceKm = last.DistanceKm ?? last.distKm ?? startDistanceKm;
      let sumSpd = 0, sumPwr = 0, elevGain = 0, bestPos = 0, finishPos = 0, maxLap = 0;
      g.pts.forEach((pt, i) => {
        sumSpd += pt.SpeedKmh ?? pt.speed ?? 0;
        sumPwr += pt.Power ?? pt.power ?? 0;
        if (pt.RacePosition > 0) {
          if (bestPos === 0 || pt.RacePosition < bestPos) bestPos = pt.RacePosition;
          finishPos = pt.RacePosition;
        }
        if ((pt.LapNumber || 0) > maxLap) maxLap = pt.LapNumber;
        if (i > 0 && !pt.IsTeleport) {
          const dEle = (pt.Elevation ?? 0) - (g.pts[i - 1].Elevation ?? 0);
          if (dEle > 0) elevGain += dEle;
        }
      });
      return {
        index: g.index,
        startElapsedSec,
        durationSec,
        startDistanceKm,
        endDistanceKm,
        distanceKm: Math.max(0, endDistanceKm - startDistanceKm),
        elevationGainM: elevGain,
        avgSpeedKmh: sumSpd / g.pts.length,
        avgPowerWatts: sumPwr / g.pts.length,
        bestPosition: bestPos,
        finishPosition: finishPos,
        maxLapNumber: maxLap
      };
    });
  }

  // レース区間サマリーカードを描画 (未実施・旧ログでは非表示)
  renderRaceSummary(races) {
    const section = document.getElementById('histRaceSection');
    const summaryEl = document.getElementById('histRaceSummary');
    const body = document.getElementById('histRaceBody');
    if (!section || !body) return;
    if (!races || races.length === 0) {
      section.classList.add('hidden');
      if (summaryEl) summaryEl.textContent = '';
      body.innerHTML = '';
      return;
    }

    const isEn = window.i18n && window.i18n.getLanguage() === 'en';
    const totalDur = races.reduce((s, r) => s + (r.durationSec || 0), 0);
    const totalDist = races.reduce((s, r) => s + (r.distanceKm || 0), 0);
    if (summaryEl) {
      summaryEl.textContent = isEn
        ? `${races.length} Race${races.length > 1 ? 's' : ''} | ${this.formatSeconds(totalDur)} | ${totalDist.toFixed(2)} km`
        : `計 ${races.length}区間 | ${this.formatSeconds(totalDur)} | ${totalDist.toFixed(2)} km`;
    }

    const rows = races.map((r) => {
      const posText = r.finishPosition > 0
        ? (isEn ? `P${r.finishPosition}` : `${r.finishPosition}位`) + (r.bestPosition > 0 && r.bestPosition < r.finishPosition ? (isEn ? ` (Best P${r.bestPosition})` : ` (最高${r.bestPosition}位)`) : '')
        : '--';
      const lapText = r.maxLapNumber > 0
        ? `${r.maxLapNumber + 1} ${isEn ? 'Laps' : '周'}`
        : (isEn ? 'Sprint / Race' : 'スプリント/レース');
      return `<tr class="hist-race-row" data-race-index="${r.index}" title="${isEn ? 'Click to focus on map' : 'クリックしてマップ上でこの区間を表示'}">
        <td><span class="hist-race-badge">🏁 #${r.index}</span></td>
        <td>${this.formatElapsed(r.startElapsedSec || 0, (this.maxSessionSec || 0) >= 3600)}</td>
        <td>${this.formatSeconds(r.durationSec || 0)}</td>
        <td>${(r.distanceKm || 0).toFixed(2)} km</td>
        <td>+${Math.round(r.elevationGainM || 0)} m</td>
        <td>${(r.avgSpeedKmh || 0).toFixed(1)} km/h</td>
        <td>${Math.round(r.avgPowerWatts || 0)} W</td>
        <td>${posText}</td>
        <td>${lapText}</td>
      </tr>`;
    }).join('');

    body.innerHTML = `
      <table class="hist-race-table">
        <thead><tr>
          <th>#</th>
          <th>${isEn ? 'Start' : '開始'}</th>
          <th>${isEn ? 'Duration' : '時間'}</th>
          <th>${isEn ? 'Distance' : '距離'}</th>
          <th>${isEn ? 'Elev Gain' : '獲得標高'}</th>
          <th>${isEn ? 'Avg Speed' : '平均速度'}</th>
          <th>${isEn ? 'Avg Power' : '平均パワー'}</th>
          <th>${isEn ? 'Rank' : '順位'}</th>
          <th>${isEn ? 'Type / Laps' : '種別/ラップ'}</th>
        </tr></thead>
        <tbody>${rows}</tbody>
      </table>`;

    body.querySelectorAll('.hist-race-row').forEach((row) => {
      row.addEventListener('click', () => {
        const idx = parseInt(row.getAttribute('data-race-index'), 10);
        if (!isNaN(idx)) this.focusRaceSegmentOnMap(idx);
      });
    });

    section.classList.remove('hidden');
  }

  // 走行プロファイル推移のホバー位置に対応するポイントをマップ上にハイライト表示
  showHoverPointOnMap(index) {
    if (!this.map || !this.chartPoints || !this.chartPoints[index]) return;
    const pt = this.chartPoints[index];
    const lat = pt.Latitude ?? pt.lat;
    const lon = pt.Longitude ?? pt.lon;

    let px, py;
    if (lat !== undefined && lon !== undefined && (lat !== 0 || lon !== 0)) {
      const pixel = this.gpsToPixel(lat, lon);
      px = pixel.px;
      py = pixel.py;
    } else {
      px = pt.PixelX ?? pt.pixelX ?? 4096;
      py = pt.PixelY ?? pt.pixelY ?? 4096;
    }
    const latLng = this.pixelToLatLng(px, py);

    if (!this.hoverMarker) {
      this.hoverMarker = L.layerGroup().addTo(this.map);
      this.hoverOuter = L.circleMarker(latLng, {
        radius: 13,
        fillColor: '#f59e0b',
        fillOpacity: 0.25,
        color: '#f59e0b',
        weight: 1.5,
        interactive: false
      });
      this.hoverDot = L.circleMarker(latLng, {
        radius: 6,
        fillColor: '#f59e0b',
        fillOpacity: 1.0,
        color: '#ffffff',
        weight: 2,
        interactive: false
      });
      this.hoverMarker.addLayer(this.hoverOuter);
      this.hoverMarker.addLayer(this.hoverDot);
    } else {
      this.hoverOuter.setLatLng(latLng);
      this.hoverDot.setLatLng(latLng);
      if (!this.map.hasLayer(this.hoverMarker)) {
        this.hoverMarker.addTo(this.map);
      }
    }

    const distKm = (pt.DistanceKm ?? pt.distKm ?? 0).toFixed(2);
    const ele = Math.round(pt.Elevation ?? pt.ele ?? 0);
    const spd = (pt.SpeedKmh ?? pt.speed ?? 0).toFixed(1);
    const pwr = Math.round(pt.Power ?? pt.power ?? 0);
    const hr = Math.round(pt.HeartRate ?? pt.hr ?? 0);
    const timeStr = this.formatElapsed(pt._elapsedSec ?? 0, (this.maxSessionSec ?? 0) >= 3600);
    let racePrefix = '';
    if (pt.IsInRace === true) {
      racePrefix = `🏁 R${pt.RaceIndex || 1}`;
      if (pt.RacePosition > 0) racePrefix += ` P${pt.RacePosition}`;
      racePrefix += ' | ';
    }
    let tooltipText = `${racePrefix}⏱ ${timeStr} | 📍 ${distKm}km | ${ele}m | ${spd}km/h | ${pwr}W`;
    if (hr > 0) {
      const z = window.getHrZone ? window.getHrZone(hr, this.maxHeartRate, this.restingHeartRate) : null;
      tooltipText += ` | ❤️${hr}${z && z.zone > 0 ? ` (${z.shortName})` : ''}`;
    }

    this.hoverDot.unbindTooltip();
    this.hoverDot.bindTooltip(tooltipText, {
      permanent: true,
      direction: 'top',
      offset: [0, -8],
      className: 'history-map-tooltip'
    }).openTooltip();

    // 自動追従が有効な場合、ホバー位置をマップの中心にスムーズに移動
    if (this.followPoint && this.map) {
      this.map.panTo(latLng, { animate: true, duration: 0.15 });
    }
  }

  // ホバーポイントの非表示
  hideHoverPointOnMap() {
    if (this.hoverMarker && this.map && this.map.hasLayer(this.hoverMarker)) {
      this.map.removeLayer(this.hoverMarker);
    }
  }

  handleHistoryDeleted(fileName, success) {
    if (success) {
      if (this.selectedSession && this.selectedSession.FileName === fileName) {
        this.selectedSession = null;
      }
      if (this.pendingSelectFileName && fileName && this.pendingSelectFileName.toLowerCase() === fileName.toLowerCase()) {
        this.pendingSelectFileName = null;
      }
      this.refreshList();
    } else {
      const isEn = window.i18n && window.i18n.getLanguage() === 'en';
      alert(isEn ? 'Failed to delete activity log.' : 'ファイルの削除に失敗しました。');
    }
  }

  showEmptyState() {
    this.hideHoverPointOnMap();
    if (this.emptyState) this.emptyState.classList.remove('hidden');
    if (this.detailPane) this.detailPane.classList.add('hidden');
  }

  invalidateSize() {
    if (this.map) {
      setTimeout(() => {
        this.map.invalidateSize();
        if (this.trackPolyline) {
          const bounds = this.trackPolyline.getBounds();
          if (bounds.isValid()) {
            this.map.fitBounds(bounds, { padding: [40, 40], maxZoom: 2 });
          }
        }
      }, 50);
    }
    if (this.chart) {
      setTimeout(() => {
        this.chart.resize();
      }, 50);
    }
  }

  renderHrZoneDistribution(points) {
    if (!this.histHrZoneSection) return;

    if (!points || points.length === 0) {
      this.histHrZoneSection.classList.add('hidden');
      return;
    }

    // ゾーンごとの滞在時間（秒数）を集計
    const zoneSeconds = { 1: 0, 2: 0, 3: 0, 4: 0, 5: 0 };
    let totalHrSec = 0;
    let sumHr = 0;
    let hrCount = 0;
    let maxHrFound = 0;

    for (let i = 0; i < points.length; i++) {
      const pt = points[i];
      const hr = pt.HeartRate ?? pt.hr ?? 0;
      if (hr > 0) {
        let dt = 1;
        if (i > 0 && points[i - 1].Timestamp && pt.Timestamp) {
          const tPrev = new Date(points[i - 1].Timestamp).getTime();
          const tCur = new Date(pt.Timestamp).getTime();
          const diffSec = (tCur - tPrev) / 1000;
          if (diffSec > 0 && diffSec <= 5) {
            dt = diffSec;
          }
        }
        sumHr += hr;
        hrCount++;
        if (hr > maxHrFound) maxHrFound = hr;

        const z = window.getHrZone ? window.getHrZone(hr, this.maxHeartRate, this.restingHeartRate) : null;
        if (z && z.zone >= 1 && z.zone <= 5) {
          zoneSeconds[z.zone] += dt;
          totalHrSec += dt;
        }
      }
    }

    // 心拍データが無い場合は非表示
    if (totalHrSec <= 0 || hrCount === 0) {
      this.histHrZoneSection.classList.add('hidden');
      return;
    }

    this.histHrZoneSection.classList.remove('hidden');

    const avgHrCalc = Math.round(sumHr / hrCount);
    // スタッツカードが未設定だった場合は補完
    if (this.histAvgHr && (this.histAvgHr.textContent === '-- bpm' || !this.selectedSession?.AvgHeartRate)) {
      this.histAvgHr.textContent = `${avgHrCalc} bpm`;
    }
    if (this.histMaxHr && (this.histMaxHr.textContent === 'Max: -- bpm' || !this.selectedSession?.MaxHeartRate)) {
      const zMax = window.getHrZone ? window.getHrZone(maxHrFound, this.maxHeartRate, this.restingHeartRate) : null;
      this.histMaxHr.textContent = `Max: ${Math.round(maxHrFound)} bpm${zMax && zMax.zone > 0 ? ` (${zMax.shortName})` : ''}`;
    }

    const isEn = window.i18n && window.i18n.getLanguage() === 'en';

    // サマリー表示
    if (this.histHrZoneSummary) {
      this.histHrZoneSummary.textContent = isEn
        ? `Duration: ${this.formatSeconds(totalHrSec)} | Avg: ${avgHrCalc} bpm | Max: ${Math.round(maxHrFound)} bpm`
        : `計測: ${this.formatSeconds(totalHrSec)} | 平均: ${avgHrCalc} bpm | 最大: ${Math.round(maxHrFound)} bpm`;
    }

    // ゾーン範囲一覧を取得
    const ranges = window.getHrZoneRanges ? window.getHrZoneRanges(this.maxHeartRate, this.restingHeartRate) : [
      { zone: 1, name: isEn ? 'Recovery' : '回復', shortName: 'Z1', min: 60, max: 113, color: '#38bdf8' },
      { zone: 2, name: isEn ? 'Aerobic' : '有酸素', shortName: 'Z2', min: 114, max: 132, color: '#22c55e' },
      { zone: 3, name: isEn ? 'Tempo' : 'テンポ', shortName: 'Z3', min: 133, max: 151, color: '#eab308' },
      { zone: 4, name: isEn ? 'Threshold' : '乳酸閾値', shortName: 'Z4', min: 152, max: 170, color: '#f97316' },
      { zone: 5, name: isEn ? 'Anaerobic/Max' : '無酸素/最大', shortName: 'Z5', min: 171, max: 190, color: '#ef4444' }
    ];

    // 1. スタックバー生成
    if (this.histHrZoneDistBar) {
      let barHtml = '';
      ranges.forEach(r => {
        const sec = zoneSeconds[r.zone] || 0;
        const pct = (sec / totalHrSec) * 100;
        if (pct > 0) {
          barHtml += `<div class="hr-zone-dist-bar-seg zone-${r.zone}" style="width: ${pct.toFixed(2)}%;" title="${r.shortName} ${r.name}: ${pct.toFixed(1)}% (${this.formatSeconds(sec)})"></div>`;
        }
      });
      this.histHrZoneDistBar.innerHTML = barHtml;
    }

    // 2. 凡例グリッド生成
    if (this.histHrZoneDistLegend) {
      let legendHtml = '';
      ranges.forEach(r => {
        const sec = zoneSeconds[r.zone] || 0;
        const pct = (sec / totalHrSec) * 100;
        const rangeText = r.zone === 1 ? `< ${r.max + 1} bpm` : (r.zone === 5 ? `≥ ${r.min} bpm` : `${r.min} - ${r.max} bpm`);
        legendHtml += `
          <div class="hr-zone-legend-item">
            <div class="hr-zone-legend-header">
              <span class="hr-zone-dot zone-${r.zone}"></span>
              <span>${r.shortName} ${r.name}</span>
            </div>
            <span class="hr-zone-range">${rangeText}</span>
            <div class="hr-zone-legend-val">
              <span class="hr-zone-time">${this.formatSeconds(sec)}</span>
              <span class="hr-zone-pct">${pct.toFixed(1)}%</span>
            </div>
          </div>
        `;
      });
      this.histHrZoneDistLegend.innerHTML = legendHtml;
    }
  }

  renderPowerZoneDistribution(points, detailSummary = this.currentDetailSummary) {
    if (!this.histPowerZoneSection) return;

    if (!points || points.length === 0) {
      this.histPowerZoneSection.classList.add('hidden');
      return;
    }

    const effectiveFtp = this.getEffectiveFtp(detailSummary);

    // コーガン方式 7段階パワーゾーンごとの滞在時間（秒数）を集計
    const zoneSeconds = { 1: 0, 2: 0, 3: 0, 4: 0, 5: 0, 6: 0, 7: 0 };
    let totalPowerSec = 0;
    let sumPower = 0;
    let powerCount = 0;
    let maxPowerFound = 0;

    for (let i = 0; i < points.length; i++) {
      const pt = points[i];
      const pwr = pt.Power ?? pt.power ?? 0;
      if (pwr > 0) {
        let dt = 1;
        const curTs = pt.Timestamp ?? pt.timestamp ?? pt.time;
        const prevTs = i > 0 ? (points[i - 1].Timestamp ?? points[i - 1].timestamp ?? points[i - 1].time) : null;
        if (i > 0 && prevTs && curTs) {
          const tPrev = new Date(prevTs).getTime();
          const tCur = new Date(curTs).getTime();
          const diffSec = (tCur - tPrev) / 1000;
          if (diffSec > 0 && diffSec <= 5) {
            dt = diffSec;
          }
        }
        sumPower += pwr;
        powerCount++;
        if (pwr > maxPowerFound) maxPowerFound = pwr;

        let zoneNum = 1;
        if (window.getPowerZone) {
          const z = window.getPowerZone(pwr, effectiveFtp);
          if (z && z.zone >= 1 && z.zone <= 7) zoneNum = z.zone;
        } else {
          const ratio = pwr / effectiveFtp;
          if (ratio >= 1.50) zoneNum = 7;
          else if (ratio >= 1.20) zoneNum = 6;
          else if (ratio >= 1.05) zoneNum = 5;
          else if (ratio >= 0.90) zoneNum = 4;
          else if (ratio >= 0.75) zoneNum = 3;
          else if (ratio >= 0.55) zoneNum = 2;
          else zoneNum = 1;
        }

        zoneSeconds[zoneNum] += dt;
        totalPowerSec += dt;
      }
    }

    // パワーデータが無い場合は非表示
    if (totalPowerSec <= 0 || powerCount === 0) {
      this.histPowerZoneSection.classList.add('hidden');
      return;
    }

    this.histPowerZoneSection.classList.remove('hidden');

    const avgPowerCalc = Math.round(sumPower / powerCount);
    const maxPowerDisp = Math.round(Math.max(maxPowerFound, this.selectedSession?.MaxPowerWatts || 0));
    const ftpDisp = Math.round(effectiveFtp);
    const isEn = window.i18n && window.i18n.getLanguage() === 'en';

    // サマリー表示
    if (this.histPowerZoneSummary) {
      this.histPowerZoneSummary.textContent = isEn
        ? `Duration: ${this.formatSeconds(totalPowerSec)} | FTP: ${ftpDisp} W | Avg: ${avgPowerCalc} W | Max: ${maxPowerDisp} W`
        : `計測: ${this.formatSeconds(totalPowerSec)} | FTP: ${ftpDisp} W | 平均: ${avgPowerCalc} W | 最大: ${maxPowerDisp} W`;
    }

    // 7つのパワーゾーン範囲一覧を取得
    const calc = (pct) => Math.round(effectiveFtp * (pct / 100));
    const ranges = window.getPowerZoneRanges ? window.getPowerZoneRanges(effectiveFtp) : [
      { zone: 1, name: isEn ? 'Recovery' : '回復', shortName: 'Z1', min: 1, max: Math.max(1, calc(55) - 1), thresholdWatts: calc(55), pctText: '<55%', color: '#64748b' },
      { zone: 2, name: isEn ? 'Endurance' : '有酸素', shortName: 'Z2', min: calc(55), max: Math.max(calc(55), calc(75) - 1), pctText: '55-74%', color: '#3b82f6' },
      { zone: 3, name: isEn ? 'Tempo' : 'テンポ', shortName: 'Z3', min: calc(75), max: Math.max(calc(75), calc(90) - 1), pctText: '75-89%', color: '#10b981' },
      { zone: 4, name: isEn ? 'Threshold' : '乳酸閾値', shortName: 'Z4', min: calc(90), max: Math.max(calc(90), calc(105) - 1), pctText: '90-104%', color: '#eab308' },
      { zone: 5, name: 'VO2Max', shortName: 'Z5', min: calc(105), max: Math.max(calc(105), calc(120) - 1), pctText: '105-119%', color: '#f97316' },
      { zone: 6, name: isEn ? 'Anaerobic' : '無酸素', shortName: 'Z6', min: calc(120), max: Math.max(calc(120), calc(150) - 1), pctText: '120-149%', color: '#ef4444' },
      { zone: 7, name: isEn ? 'Neuromuscular' : '神経筋', shortName: 'Z7', min: calc(150), max: null, pctText: '150%+', color: '#a855f7' }
    ];

    // 1. スタックバー生成
    if (this.histPowerZoneDistBar) {
      let barHtml = '';
      ranges.forEach(r => {
        const sec = zoneSeconds[r.zone] || 0;
        const pct = (sec / totalPowerSec) * 100;
        if (pct > 0) {
          barHtml += `<div class="power-zone-dist-bar-seg pzone-${r.zone}" style="width: ${pct.toFixed(2)}%;" title="${r.shortName} ${r.name} (${r.pctText}): ${pct.toFixed(1)}% (${this.formatSeconds(sec)})"></div>`;
        }
      });
      this.histPowerZoneDistBar.innerHTML = barHtml;
    }

    // 2. 凡例グリッド生成 (7ゾーン)
    if (this.histPowerZoneDistLegend) {
      let legendHtml = '';
      ranges.forEach(r => {
        const sec = zoneSeconds[r.zone] || 0;
        const pct = (sec / totalPowerSec) * 100;
        const z1Limit = r.thresholdWatts || (r.max + 1);
        const rangeText = r.zone === 1
          ? `< ${z1Limit} W (${r.pctText})`
          : (r.zone === 7 ? `≥ ${r.min} W (${r.pctText})` : `${r.min} - ${r.max} W (${r.pctText})`);
        legendHtml += `
          <div class="hr-zone-legend-item">
            <div class="hr-zone-legend-header">
              <span class="power-zone-dot pzone-${r.zone}"></span>
              <span>${r.shortName} ${r.name}</span>
            </div>
            <span class="hr-zone-range">${rangeText}</span>
            <div class="hr-zone-legend-val">
              <span class="hr-zone-time">${this.formatSeconds(sec)}</span>
              <span class="hr-zone-pct">${pct.toFixed(1)}%</span>
            </div>
          </div>
        `;
      });
      this.histPowerZoneDistLegend.innerHTML = legendHtml;
    }
  }

  formatDate(isoString) {
    const isEn = window.i18n && window.i18n.getLanguage() === 'en';
    if (!isoString) return isEn ? 'Unknown date' : '日付不明';
    try {
      const d = new Date(isoString);
      if (isNaN(d.getTime())) return isoString;
      const y = d.getFullYear();
      const m = String(d.getMonth() + 1).padStart(2, '0');
      const day = String(d.getDate()).padStart(2, '0');
      const h = String(d.getHours()).padStart(2, '0');
      const min = String(d.getMinutes()).padStart(2, '0');
      return `${y}/${m}/${day} ${h}:${min}`;
    } catch {
      return isoString;
    }
  }

  formatSeconds(sec) {
    if (!sec || sec < 0) return '00:00:00';
    const s = Math.floor(sec);
    const hrs = Math.floor(s / 3600);
    const mins = Math.floor((s % 3600) / 60);
    const secs = s % 60;
    return `${hrs.toString().padStart(2, '0')}:${mins.toString().padStart(2, '0')}:${secs.toString().padStart(2, '0')}`;
  }
}

window.SessionHistoryController = SessionHistoryController;
