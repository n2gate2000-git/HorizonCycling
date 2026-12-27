/**
 * HorizonCycling Studio - Realtime Ride Profile Chart (Chart.js)
 * Supports Dual View: Recent 200m Zoom & Full Route History
 * Metrics: Elevation, Speed, Target Speed, Power
 */

class ElevationProfileChart {
  constructor(canvasId) {
    this.canvasId = canvasId;
    this.chart = null;

    // 全走行履歴データ [{ distKm, distM, ele, speed, targetSpeed, power }]
    this.history = [];

    // 表示モード: 'recent' (直近指定距離) または 'all' (全走行距離)
    this.viewMode = 'recent';
    // 直近プロファイルの表示距離 (m) [100〜1000m、デフォルト200m]
    this.recentDistanceM = 200;

    // サンプリング制御
    this.lastRecordedDistM = -999.0;
    this.minSampleIntervalM = 3.0; // 3mごとに1点サンプリング

    this.currentElevation = 0.0;
    this.currentDistanceKm = 0.0;
    this.currentSpeed = 0.0;
    this.currentTargetSpeed = 0.0;
    this.currentPower = 0.0;
    this.currentHeartRate = 0.0;
    this.maxHeartRate = 190;
    this.restingHeartRate = 60;

    this.currentDisplayedPoints = [];
    this.lastRenderTimeMs = 0;
    this.currentRaceInfo = { isInRace: false, raceIndex: 0, racePos: 0, lapNum: 0, raceTimeSec: 0 };
    this.lastRecordedRaceKey = '0:0';
  }

  setHrConfig(maxHr, restingHr) {
    if (maxHr) this.maxHeartRate = maxHr;
    if (restingHr) this.restingHeartRate = restingHr;
  }

  init() {
    const ctx = document.getElementById(this.canvasId);
    if (!ctx) return;

    // 標高用グラデーション背景
    const eleGradient = ctx.getContext('2d').createLinearGradient(0, 0, 0, 300);
    eleGradient.addColorStop(0, 'rgba(16, 185, 129, 0.28)');
    eleGradient.addColorStop(1, 'rgba(16, 185, 129, 0.0)');

    const self = this;
    const raceBandPlugin = {
      id: 'liveRaceBands',
      beforeDatasetsDraw(chart) {
        const pts = self.currentDisplayedPoints;
        if (!pts || pts.length === 0) return;
        const xScale = chart.scales.x;
        const area = chart.chartArea;
        if (!xScale || !area) return;

        // 連続するレース区間 (raceIndex 単位) を抽出
        const runs = [];
        let cur = null;
        for (let i = 0; i < pts.length; i++) {
          const p = pts[i];
          if (p && p.isInRace) {
            const idx = p.raceIndex || 1;
            if (!cur || cur.index !== idx) {
              cur = { index: idx, i0: i, i1: i };
              runs.push(cur);
            }
            cur.i1 = i;
          } else {
            cur = null;
          }
        }
        if (runs.length === 0) return;

        const c = chart.ctx;
        c.save();
        c.beginPath();
        c.rect(area.left, area.top, area.right - area.left, area.bottom - area.top);
        c.clip();

        for (const r of runs) {
          let px0 = xScale.getPixelForValue(r.i0);
          let px1 = xScale.getPixelForValue(r.i1);
          if (px1 - px0 < 6) {
            px0 = Math.max(area.left, px0 - 3);
            px1 = Math.min(area.right, px0 + 6);
          }
          px0 = Math.max(area.left, px0);
          px1 = Math.min(area.right, px1);
          if (!(px1 > px0)) continue;

          c.fillStyle = 'rgba(239, 68, 68, 0.14)';
          c.fillRect(px0, area.top, px1 - px0, area.bottom - area.top);
          c.fillStyle = 'rgba(239, 68, 68, 0.85)';
          c.fillRect(px0, area.top, px1 - px0, 3);

          const w = px1 - px0;
          if (w >= 24) {
            c.fillStyle = '#fca5a5';
            c.font = 'bold 10px Roboto Mono, monospace';
            const label = w >= 76 ? `🏁 RACE #${r.index}` : `🏁 R${r.index}`;
            c.fillText(label, px0 + 4, area.top + 14);
          }
        }
        c.restore();
      }
    };

    this.chart = new Chart(ctx, {
      type: 'line',
      data: {
        labels: [],
        datasets: [
          {
            label: '標高 (m)',
            data: [],
            yAxisID: 'yElevation',
            borderColor: '#10b981',
            borderWidth: 2.2,
            fill: true,
            backgroundColor: eleGradient,
            tension: 0.25,
            pointRadius: 0,
            pointHoverRadius: 4,
            order: 5
          },
          {
            label: '速度 (km/h)',
            data: [],
            yAxisID: 'ySpeed',
            borderColor: '#06b6d4',
            borderWidth: 2.0,
            fill: false,
            tension: 0.2,
            pointRadius: 0,
            pointHoverRadius: 4,
            order: 2
          },
          {
            label: '目標速度 (km/h)',
            data: [],
            yAxisID: 'ySpeed',
            borderColor: '#a855f7',
            borderWidth: 1.8,
            borderDash: [5, 4],
            fill: false,
            tension: 0.2,
            pointRadius: 0,
            pointHoverRadius: 4,
            order: 3
          },
          {
            label: 'パワー (W)',
            data: [],
            yAxisID: 'yPower',
            borderColor: '#f59e0b',
            borderWidth: 2.0,
            fill: false,
            tension: 0.2,
            pointRadius: 0,
            pointHoverRadius: 4,
            order: 1
          },
          {
            label: '心拍数 (bpm)',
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
            label: '目標パワー (W)',
            data: [],
            yAxisID: 'yPower',
            borderColor: '#e879f9',
            borderWidth: 2.0,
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
      plugins: [raceBandPlugin],
      options: {
        responsive: true,
        maintainAspectRatio: false,
        animation: { duration: 0 }, // リアルタイム描画のためアニメーションオフ
        interaction: {
          mode: 'index',
          intersect: false
        },
        scales: {
          x: {
            grid: { color: 'rgba(255, 255, 255, 0.05)' },
            ticks: {
              color: '#94a3b8',
              font: { family: 'Roboto Mono', size: 11 },
              maxTicksLimit: 8
            },
            title: {
              display: true,
              text: `直近 ${this.recentDistanceM}m (現在地: 右端)`,
              color: '#64748b',
              font: { size: 11, weight: 'bold' }
            }
          },
          yElevation: {
            type: 'linear',
            display: true,
            position: 'left',
            grid: { color: 'rgba(255, 255, 255, 0.06)' },
            ticks: {
              color: '#10b981',
              font: { family: 'Roboto Mono', size: 11 }
            },
            title: {
              display: true,
              text: '標高 (m)',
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
            grid: { drawOnChartArea: false }, // 標高のグリッドと重複しないように
            ticks: {
              color: '#06b6d4',
              font: { family: 'Roboto Mono', size: 11 }
            },
            title: {
              display: true,
              text: '速度 (km/h)',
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
              font: { family: 'Roboto Mono', size: 11 }
            },
            title: {
              display: true,
              text: 'パワー (W)',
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
              font: { family: 'Roboto Mono', size: 11 }
            },
            title: {
              display: true,
              text: '心拍 (bpm)',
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
              padding: 14
            }
          },
          tooltip: {
            backgroundColor: 'rgba(18, 24, 36, 0.95)',
            titleFont: { family: 'Roboto Mono', size: 12, weight: 'bold' },
            bodyFont: { family: 'Roboto Mono', size: 11 },
            borderColor: 'rgba(255, 255, 255, 0.12)',
            borderWidth: 1,
            padding: 10,
            callbacks: {
              title: (items) => {
                if (!items.length) return '';
                const idx = items[0].dataIndex;
                const pt = this.currentDisplayedPoints?.[idx];
                if (pt) {
                  return `地点: ${pt.distKm.toFixed(2)} km (${Math.round(pt.distM)} m)`;
                }
                return items[0].label;
              },
              afterTitle: (items) => {
                if (!items.length) return '';
                const idx = items[0].dataIndex;
                const pt = this.currentDisplayedPoints?.[idx];
                if (!pt || !pt.isInRace) return '';
                const isEn = window.i18n && window.i18n.getLanguage() === 'en';
                const parts = [`🏁 ${isEn ? 'RACE' : 'レース'} #${pt.raceIndex || 1}`];
                if (pt.racePos > 0) parts.push(isEn ? `P${pt.racePos}` : `${pt.racePos}位`);
                if (pt.lapNum > 0) parts.push(`Lap ${pt.lapNum + 1}`);
                if (pt.raceTimeSec > 0) {
                  const s = Math.floor(pt.raceTimeSec);
                  const m = Math.floor(s / 60);
                  const sec = s % 60;
                  parts.push(`${String(m).padStart(2, '0')}:${String(sec).padStart(2, '0')}`);
                }
                return parts.join(' | ');
              },
              label: (context) => {
                const val = context.parsed.y;
                if (val === null || val === undefined) return '';
                if (context.datasetIndex === 0) {
                  return ` 標高: ${val.toFixed(1)} m`;
                } else if (context.datasetIndex === 1) {
                  return ` 速度: ${val.toFixed(1)} km/h`;
                } else if (context.datasetIndex === 2) {
                  return ` 目標速度: ${val.toFixed(1)} km/h`;
                } else if (context.datasetIndex === 3) {
                  return ` パワー: ${Math.round(val)} W`;
                } else if (context.datasetIndex === 5) {
                  return ` 目標パワー: ${Math.round(val)} W`;
                } else if (context.datasetIndex === 4) {
                  const hrVal = Math.round(val);
                  let zText = '';
                  if (hrVal > 0 && window.getHrZone) {
                    const z = window.getHrZone(hrVal, this.maxHeartRate, this.restingHeartRate);
                    if (z && z.zone > 0) zText = ` (${z.shortName} ${z.name} / ${z.pct}%)`;
                  }
                  return ` 心拍数: ${hrVal} bpm${zText}`;
                }
                return ` ${context.dataset.label}: ${val}`;
              }
            }
          }
        }
      }
    });
  }

  // 表示モードの切り替え ('recent' | 'all')
  setViewMode(mode) {
    if (this.viewMode === mode) return;
    this.viewMode = mode;
    this.renderChart();
  }

  // 直近表示距離の設定 (100m〜1000m, 100m刻み)
  setRecentDistance(meters) {
    const m = Math.max(100, Math.min(1000, Number(meters) || 200));
    this.recentDistanceM = Math.round(m / 100) * 100;
    if (this.chart) {
      if (this.viewMode === 'recent') {
        this.chart.options.scales.x.title.text = `直近 ${this.recentDistanceM}m (現在地: 右端)`;
      }
      this.renderChart();
    }
  }

  // テレメトリ受信ごとの更新
  update(currentElevation, totalDistanceKm, speed = 0, targetSpeed = 0, power = 0, heartRate = 0, workoutTargetPower = 0, raceInfo = null) {
    this.currentElevation = currentElevation;
    this.currentDistanceKm = totalDistanceKm;
    this.currentSpeed = Math.max(0, speed);
    this.currentTargetSpeed = Math.max(0, targetSpeed);
    this.currentPower = Math.max(0, power);
    this.currentHeartRate = Math.max(0, heartRate);
    this.currentWorkoutTarget = workoutTargetPower > 0 ? workoutTargetPower : null;
    this.currentRaceInfo = {
      isInRace: !!(raceInfo && raceInfo.isInRace),
      raceIndex: (raceInfo && raceInfo.raceIndex) || 0,
      racePos: (raceInfo && raceInfo.racePosition) || 0,
      lapNum: (raceInfo && raceInfo.lapNumber) || 0,
      raceTimeSec: (raceInfo && raceInfo.raceTimeSec) || 0
    };

    const currentDistM = totalDistanceKm * 1000.0;
    const raceKey = `${this.currentRaceInfo.isInRace ? 1 : 0}:${this.currentRaceInfo.raceIndex}`;
    const raceTransition = raceKey !== this.lastRecordedRaceKey;

    // サンプリング（初回・一定距離進行・レース開始/終了遷移時に記録）
    if (this.history.length === 0 || raceTransition || Math.abs(currentDistM - this.lastRecordedDistM) >= this.minSampleIntervalM) {
      this.history.push({
        distKm: totalDistanceKm,
        distM: currentDistM,
        ele: currentElevation,
        speed: this.currentSpeed,
        targetSpeed: this.currentTargetSpeed,
        power: this.currentPower,
        hr: this.currentHeartRate,
        wTarget: this.currentWorkoutTarget,
        isInRace: this.currentRaceInfo.isInRace,
        raceIndex: this.currentRaceInfo.raceIndex,
        racePos: this.currentRaceInfo.racePos,
        lapNum: this.currentRaceInfo.lapNum,
        raceTimeSec: this.currentRaceInfo.raceTimeSec
      });
      this.lastRecordedDistM = currentDistM;
      this.lastRecordedRaceKey = raceKey;

      // メモリ保護（20000点超えで半分に間引き）
      if (this.history.length > 20000) {
        this.history = this.history.filter((_, i) => i % 2 === 0);
      }
    }

    const nowMs = performance.now();
    if (nowMs - this.lastRenderTimeMs >= 200) {
      const tabEl = document.getElementById('tabElevation');
      if (!tabEl || tabEl.classList.contains('active') || this.lastRenderTimeMs === 0) {
        this.lastRenderTimeMs = nowMs;
        this.renderChart();
      }
    }
  }

  renderChart() {
    if (!this.chart) return;

    const currentDistM = this.currentDistanceKm * 1000.0;
    let rawPoints = [];

    if (this.viewMode === 'recent') {
      // 直近指定距離モード (100m〜1000m)
      const rangeM = this.recentDistanceM || 200.0;
      const startM = Math.max(0, currentDistM - rangeM);
      rawPoints = this.history.filter(pt => pt.distM >= startM);

      // 最新地点を末尾に付加（最新データが履歴と若干異なる場合）
      if (rawPoints.length === 0 || Math.abs(rawPoints[rawPoints.length - 1].distM - currentDistM) > 0.5) {
        rawPoints.push({
          distKm: this.currentDistanceKm,
          distM: currentDistM,
          ele: this.currentElevation,
          speed: this.currentSpeed,
          targetSpeed: this.currentTargetSpeed,
          power: this.currentPower,
          hr: this.currentHeartRate,
          wTarget: this.currentWorkoutTarget,
          isInRace: this.currentRaceInfo.isInRace,
          raceIndex: this.currentRaceInfo.raceIndex,
          racePos: this.currentRaceInfo.racePos,
          lapNum: this.currentRaceInfo.lapNum,
          raceTimeSec: this.currentRaceInfo.raceTimeSec
        });
      }
    } else {
      // 全走行距離モード
      if (this.history.length > 400) {
        // 400点を超える場合は滑らかにダウンサンプリング
        const step = Math.ceil(this.history.length / 300);
        rawPoints = this.history.filter((_, idx) => idx % step === 0);
      } else {
        rawPoints = [...this.history];
      }

      // 最新地点を末尾に付加
      if (rawPoints.length === 0 || Math.abs(rawPoints[rawPoints.length - 1].distM - currentDistM) > 0.5) {
        rawPoints.push({
          distKm: this.currentDistanceKm,
          distM: currentDistM,
          ele: this.currentElevation,
          speed: this.currentSpeed,
          targetSpeed: this.currentTargetSpeed,
          power: this.currentPower,
          hr: this.currentHeartRate,
          wTarget: this.currentWorkoutTarget,
          isInRace: this.currentRaceInfo.isInRace,
          raceIndex: this.currentRaceInfo.raceIndex,
          racePos: this.currentRaceInfo.racePos,
          lapNum: this.currentRaceInfo.lapNum,
          raceTimeSec: this.currentRaceInfo.raceTimeSec
        });
      }
    }

    this.currentDisplayedPoints = rawPoints;

    // ラベルとデータの構築
    const labels = [];
    const dataElevation = [];
    const dataSpeed = [];
    const dataTargetSpeed = [];
    const dataPower = [];
    const dataHeartRate = [];
    const dataWorkoutTarget = [];

    for (let i = 0; i < rawPoints.length; i++) {
      const pt = rawPoints[i];
      if (this.viewMode === 'recent') {
        const offsetM = Math.round(pt.distM - currentDistM);
        labels.push(offsetM === 0 ? '0m (現在)' : `${offsetM}m`);
      } else {
        labels.push(`${pt.distKm.toFixed(2)} km`);
      }
      dataElevation.push(Math.round(pt.ele * 10) / 10);
      dataSpeed.push(Math.round((pt.speed || 0) * 10) / 10);
      dataTargetSpeed.push(Math.round((pt.targetSpeed || 0) * 10) / 10);
      dataPower.push(Math.round(pt.power || 0));
      dataHeartRate.push(Math.round(pt.hr || 0));
      dataWorkoutTarget.push(pt.wTarget ? Math.round(pt.wTarget) : null);
    }

    this.chart.data.labels = labels;
    this.chart.data.datasets[0].data = dataElevation;
    this.chart.data.datasets[1].data = dataSpeed;
    this.chart.data.datasets[2].data = dataTargetSpeed;
    this.chart.data.datasets[3].data = dataPower;
    this.chart.data.datasets[4].data = dataHeartRate;
    this.chart.data.datasets[5].data = dataWorkoutTarget;

    this.chart.options.scales.x.title.text = (this.viewMode === 'recent'
      ? `直近 ${this.recentDistanceM || 200}m (現在地: 右端)`
      : '総走行距離 (km)');

    this.chart.update('none');
  }

  reset() {
    this.history = [];
    this.lastRecordedDistM = -999.0;
    this.currentDisplayedPoints = [];
    this.currentRaceInfo = { isInRace: false, raceIndex: 0, racePos: 0, lapNum: 0, raceTimeSec: 0 };
    this.lastRecordedRaceKey = '0:0';
    if (this.chart) {
      this.chart.data.labels = [];
      for (const ds of this.chart.data.datasets) {
        ds.data = [];
      }
      this.chart.update();
    }
  }
}

window.ElevationProfileChart = ElevationProfileChart;
window.RideProfileChart = ElevationProfileChart;
