/**
 * HorizonCycling Studio - Activity Calendar Controller
 * Renders saved cycling activity sessions in an interactive monthly calendar view,
 * featuring weekly summary totals, monthly aggregate stats, and seamless navigation to detailed session view.
 */

class ActivityCalendarController {
  constructor() {
    this.historyList = [];
    this.sessionsByDate = new Map(); // Key: "YYYY-MM-DD" -> Array of sessions
    
    const now = new Date();
    this.currentYear = now.getFullYear();
    this.currentMonth = now.getMonth(); // 0-11
    this.selectedDateStr = this.formatDateKey(now);

    // DOM Elements
    this.btnPrev = null;
    this.btnNext = null;
    this.btnToday = null;
    this.monthTitle = null;
    this.gridContainer = null;
    
    // Monthly Summary elements
    this.sumRides = null;
    this.sumDistance = null;
    this.sumTime = null;
    this.sumElev = null;
    this.sumTss = null;
    this.sumCalories = null;

    // Day detail panel elements
    this.detailDateTitle = null;
    this.detailDayCount = null;
    this.detailRidesList = null;

    this.btnRefresh = null;
    this.btnOpenFolder = null;
    this.btnSwitchToList = null;
  }

  init() {
    this.btnPrev = document.getElementById('btnCalPrevMonth');
    this.btnNext = document.getElementById('btnCalNextMonth');
    this.btnToday = document.getElementById('btnCalToday');
    this.monthTitle = document.getElementById('calCurrentMonthTitle');
    this.gridContainer = document.getElementById('calendarDaysGrid');

    this.sumRides = document.getElementById('calSumRides');
    this.sumDistance = document.getElementById('calSumDistance');
    this.sumTime = document.getElementById('calSumTime');
    this.sumElev = document.getElementById('calSumElev');
    this.sumTss = document.getElementById('calSumTss');
    this.sumCalories = document.getElementById('calSumCalories');

    this.detailDateTitle = document.getElementById('calSelectedDateTitle');
    this.detailDayCount = document.getElementById('calSelectedDayCount');
    this.detailRidesList = document.getElementById('calSelectedDayList');

    this.btnRefresh = document.getElementById('btnRefreshCalendar');
    this.btnOpenFolder = document.getElementById('btnOpenCalendarActivitiesDir');
    this.btnSwitchToList = document.getElementById('btnSwitchToHistoryList');

    if (this.btnPrev) {
      this.btnPrev.addEventListener('click', () => {
        this.changeMonth(-1);
      });
    }

    if (this.btnNext) {
      this.btnNext.addEventListener('click', () => {
        this.changeMonth(1);
      });
    }

    if (this.btnToday) {
      this.btnToday.addEventListener('click', () => {
        const today = new Date();
        this.currentYear = today.getFullYear();
        this.currentMonth = today.getMonth();
        this.selectedDateStr = this.formatDateKey(today);
        this.render();
      });
    }

    if (this.btnRefresh) {
      this.btnRefresh.addEventListener('click', () => {
        if (window.historyController) {
          window.historyController.refreshList();
        }
      });
    }

    if (this.btnOpenFolder) {
      this.btnOpenFolder.addEventListener('click', () => {
        this.postMessage('openActivitiesFolder');
      });
    }

    if (this.btnSwitchToList) {
      this.btnSwitchToList.addEventListener('click', () => {
        if (window.switchToTab) {
          window.switchToTab('tabHistory');
        }
      });
    }

    // 走行履歴タブ内の「カレンダー表示」ボタンのイベント設定
    const btnSwitchToCalendar = document.getElementById('btnSwitchToCalendar');
    if (btnSwitchToCalendar) {
      btnSwitchToCalendar.addEventListener('click', () => {
        if (window.switchToTab) {
          window.switchToTab('tabCalendar');
        }
      });
    }

    this.render();
  }

  postMessage(action, payload = {}) {
    if (window.chrome && window.chrome.webview) {
      window.chrome.webview.postMessage({ action, ...payload });
    } else {
      console.log('[Calendar postMessage]', action, payload);
    }
  }

  setSessions(historyList) {
    this.historyList = historyList || [];
    this.indexSessions();

    // 最新のセッションが存在し、初回または現在の月にセッションがない場合は最新セッションの年月に自動ジャンプ
    if (this.historyList.length > 0) {
      const latest = this.historyList[0];
      const parsedDate = this.parseSessionDate(latest);
      if (parsedDate) {
        // 現在の年月がセッションなしなら最新セッション月に合わせる
        const hasSessionInCurrentMonth = this.historyList.some(item => {
          const d = this.parseSessionDate(item);
          return d && d.getFullYear() === this.currentYear && d.getMonth() === this.currentMonth;
        });

        if (!hasSessionInCurrentMonth) {
          this.currentYear = parsedDate.getFullYear();
          this.currentMonth = parsedDate.getMonth();
          this.selectedDateStr = this.formatDateKey(parsedDate);
        }
      }
    }

    this.render();
  }

  parseSessionDate(session) {
    if (!session) return null;
    if (session.StartTime) {
      const d = new Date(session.StartTime);
      if (!isNaN(d.getTime())) return d;
    }
    // ファイル名フォールバック HorizonCycling_YYYYMMDD_HHMMSS
    if (session.FileName) {
      const m = session.FileName.match(/HorizonCycling_(\d{4})(\d{2})(\d{2})_(\d{2})(\d{2})(\d{2})/);
      if (m) {
        const d = new Date(parseInt(m[1]), parseInt(m[2]) - 1, parseInt(m[3]), parseInt(m[4]), parseInt(m[5]), parseInt(m[6]));
        if (!isNaN(d.getTime())) return d;
      }
    }
    return null;
  }

  formatDateKey(date) {
    const y = date.getFullYear();
    const m = String(date.getMonth() + 1).padStart(2, '0');
    const d = String(date.getDate()).padStart(2, '0');
    return `${y}-${m}-${d}`;
  }

  indexSessions() {
    this.sessionsByDate.clear();
    for (const session of this.historyList) {
      const d = this.parseSessionDate(session);
      if (d) {
        const key = this.formatDateKey(d);
        if (!this.sessionsByDate.has(key)) {
          this.sessionsByDate.set(key, []);
        }
        this.sessionsByDate.get(key).push(session);
      }
    }
  }

  changeMonth(delta) {
    let newMonth = this.currentMonth + delta;
    let newYear = this.currentYear;
    if (newMonth < 0) {
      newMonth = 11;
      newYear -= 1;
    } else if (newMonth > 11) {
      newMonth = 0;
      newYear += 1;
    }
    this.currentYear = newYear;
    this.currentMonth = newMonth;
    this.render();
  }

  render() {
    if (!this.gridContainer) return;

    const isEn = window.i18n && window.i18n.getLanguage() === 'en';
    const monthNamesEn = [
      'January', 'February', 'March', 'April', 'May', 'June',
      'July', 'August', 'September', 'October', 'November', 'December'
    ];
    const monthNamesJa = [
      '1月', '2月', '3月', '4月', '5月', '6月',
      '7月', '8月', '9月', '10月', '11月', '12月'
    ];

    // 年月見出し更新
    if (this.monthTitle) {
      this.monthTitle.textContent = isEn
        ? `${monthNamesEn[this.currentMonth]} ${this.currentYear}`
        : `${this.currentYear}年 ${monthNamesJa[this.currentMonth]}`;
    }

    // 曜日ヘッダーの多言語更新
    const weekdayHeaders = document.querySelectorAll('.cal-weekday-header[data-weekday]');
    const jaWeekdays = ['月', '火', '水', '木', '金', '土', '日'];
    const enWeekdays = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];
    weekdayHeaders.forEach(el => {
      const idx = parseInt(el.dataset.weekday, 10);
      if (!isNaN(idx) && idx >= 0 && idx < 7) {
        el.textContent = isEn ? enWeekdays[idx] : jaWeekdays[idx];
      }
    });

    const today = new Date();
    const todayKey = this.formatDateKey(today);

    // 月間集計変数
    let monthTotalRides = 0;
    let monthTotalDist = 0;
    let monthTotalTimeSec = 0;
    let monthTotalElev = 0;
    let monthTotalTss = 0;
    let monthTotalCalories = 0;

    // カレンダー構築ロジック (月曜始まり: 0=Mon, 1=Tue, ..., 6=Sun)
    const firstDayOfMonth = new Date(this.currentYear, this.currentMonth, 1);
    const lastDayOfMonth = new Date(this.currentYear, this.currentMonth + 1, 0);
    const totalDaysInMonth = lastDayOfMonth.getDate();

    // 1日の曜日 (0:日, 1:月, ... 6:土) -> 月曜始まりに変換
    let startDayOfWeek = firstDayOfMonth.getDay() - 1;
    if (startDayOfWeek === -1) startDayOfWeek = 6; // 日曜日は index 6

    const prevMonthLastDay = new Date(this.currentYear, this.currentMonth, 0).getDate();

    this.gridContainer.innerHTML = '';

    let dayCounter = 1;
    let nextMonthDayCounter = 1;
    const totalWeeks = Math.ceil((startDayOfWeek + totalDaysInMonth) / 7);

    for (let week = 0; week < totalWeeks; week++) {
      let weekDist = 0;
      let weekTimeSec = 0;
      let weekElev = 0;
      let weekTss = 0;
      let weekRidesCount = 0;

      for (let dayCol = 0; dayCol < 7; dayCol++) {
        let dateObj;
        let isCurrentMonth = false;

        const cellIndex = week * 7 + dayCol;
        if (cellIndex < startDayOfWeek) {
          // 前月
          const prevDay = prevMonthLastDay - (startDayOfWeek - cellIndex - 1);
          let prevM = this.currentMonth - 1;
          let prevY = this.currentYear;
          if (prevM < 0) { prevM = 11; prevY -= 1; }
          dateObj = new Date(prevY, prevM, prevDay);
        } else if (dayCounter <= totalDaysInMonth) {
          // 当月
          dateObj = new Date(this.currentYear, this.currentMonth, dayCounter);
          dayCounter++;
          isCurrentMonth = true;
        } else {
          // 翌月
          let nextM = this.currentMonth + 1;
          let nextY = this.currentYear;
          if (nextM > 11) { nextM = 0; nextY += 1; }
          dateObj = new Date(nextY, nextM, nextMonthDayCounter);
          nextMonthDayCounter++;
        }

        const dateKey = this.formatDateKey(dateObj);
        const sessions = this.sessionsByDate.get(dateKey) || [];
        const isToday = dateKey === todayKey;
        const isSelected = dateKey === this.selectedDateStr;

        // セル要素作成
        const cell = document.createElement('div');
        cell.className = 'cal-day-cell';
        if (!isCurrentMonth) cell.classList.add('other-month');
        if (isToday) cell.classList.add('today');
        if (isSelected) cell.classList.add('selected');
        if (sessions.length > 0) cell.classList.add('has-rides');

        cell.dataset.date = dateKey;

        // ヘッダー行 (日付番号 + バッジ)
        const header = document.createElement('div');
        header.className = 'cal-day-header';
        
        const numSpan = document.createElement('span');
        numSpan.className = 'cal-day-num';
        numSpan.textContent = dateObj.getDate();
        header.appendChild(numSpan);

        if (isToday) {
          const todayBadge = document.createElement('span');
          todayBadge.className = 'cal-day-badge-today';
          todayBadge.textContent = 'TODAY';
          header.appendChild(todayBadge);
        } else if (sessions.length > 1) {
          const rideBadge = document.createElement('span');
          rideBadge.className = 'cal-day-ride-badge';
          rideBadge.textContent = `${sessions.length} rides`;
          header.appendChild(rideBadge);
        }

        cell.appendChild(header);

        // ライド情報チップ
        if (sessions.length > 0) {
          const ridesContainer = document.createElement('div');
          ridesContainer.className = 'cal-day-rides';

          sessions.forEach((item) => {
            const chip = document.createElement('div');
            chip.className = 'cal-ride-chip';

            const itemTss = typeof item.Tss === 'number' && item.Tss > 0
              ? item.Tss
              : (item.MovingDurationSec > 0 && (item.NormalizedPowerWatts > 0 || item.AvgPowerWatts > 0)
                ? ((item.MovingDurationSec * Math.pow(item.NormalizedPowerWatts || item.AvgPowerWatts, 2)) / (Math.pow(item.Ftp || 200, 2) * 3600)) * 100
                : 0);

            const durationStr = this.formatShortDuration(item.MovingDurationSec || item.TotalDurationSec);
            const distStr = `${item.DistanceKm.toFixed(1)}km`;
            const pwrStr = item.AvgPowerWatts > 0 ? `${Math.round(item.AvgPowerWatts)}W` : '';
            const tssStr = itemTss > 0 ? `TSS ${Math.round(itemTss)}` : '';

            chip.innerHTML = `
              <div class="cal-chip-top">
                <span class="cal-chip-dist">${distStr}${item.RaceCount > 0 ? '<span class="cal-chip-race" title="Race">🏁</span>' : ''}</span>
                <span class="cal-chip-time">${durationStr}</span>
              </div>
              <div class="cal-chip-sub">
                <span class="cal-chip-power">${pwrStr}</span>
                <span class="cal-chip-tss">${tssStr}</span>
              </div>
            `;
            ridesContainer.appendChild(chip);

            // 週集計加算
            weekDist += item.DistanceKm || 0;
            weekTimeSec += item.MovingDurationSec || item.TotalDurationSec || 0;
            weekElev += item.ElevationGainM || 0;
            weekTss += itemTss;
            weekRidesCount++;

            // 当月のみ月間集計加算
            if (isCurrentMonth) {
              monthTotalRides++;
              monthTotalDist += item.DistanceKm || 0;
              monthTotalTimeSec += item.MovingDurationSec || item.TotalDurationSec || 0;
              monthTotalElev += item.ElevationGainM || 0;
              monthTotalTss += itemTss;
              monthTotalCalories += item.CaloriesKcal || 0;
            }
          });

          cell.appendChild(ridesContainer);
        }

        // クリックで日付選択
        cell.addEventListener('click', () => {
          this.selectDate(dateKey);
        });

        this.gridContainer.appendChild(cell);
      }

      // 週計セル (8列目)
      const weekCell = document.createElement('div');
      weekCell.className = 'cal-week-total-cell';
      if (weekRidesCount > 0) {
        weekCell.classList.add('has-data');
      }

      const weekHours = (weekTimeSec / 3600).toFixed(1);
      weekCell.innerHTML = `
        <div class="cal-wt-row">
          <span class="cal-wt-lbl">${isEn ? 'DIST' : '距離'}</span>
          <span class="cal-wt-val text-orange">${weekDist.toFixed(1)} km</span>
        </div>
        <div class="cal-wt-row">
          <span class="cal-wt-lbl">${isEn ? 'TIME' : '時間'}</span>
          <span class="cal-wt-val text-cyan">${this.formatHoursMinutes(weekTimeSec)}</span>
        </div>
        <div class="cal-wt-row">
          <span class="cal-wt-lbl">${isEn ? 'ELEV' : '獲得'}</span>
          <span class="cal-wt-val text-green">+${Math.round(weekElev)} m</span>
        </div>
        <div class="cal-wt-row">
          <span class="cal-wt-lbl">TSS</span>
          <span class="cal-wt-val text-amber">${Math.round(weekTss)}</span>
        </div>
      `;
      this.gridContainer.appendChild(weekCell);
    }

    // 月間サマリーヘッダーの反映
    if (this.sumRides) this.sumRides.textContent = isEn ? `${monthTotalRides} rides` : `${monthTotalRides}回`;
    if (this.sumDistance) this.sumDistance.textContent = `${monthTotalDist.toFixed(1)} km`;
    if (this.sumTime) this.sumTime.textContent = this.formatHoursMinutes(monthTotalTimeSec);
    if (this.sumElev) this.sumElev.textContent = `+${Math.round(monthTotalElev)} m`;
    if (this.sumTss) this.sumTss.textContent = `${Math.round(monthTotalTss)}`;
    if (this.sumCalories) this.sumCalories.textContent = `${Math.round(monthTotalCalories)} kcal`;

    // 選択日詳細パネルの描画
    this.renderDayDetail();
  }

  selectDate(dateKey) {
    this.selectedDateStr = dateKey;
    
    // 全セルの選択スタイル更新
    const allCells = this.gridContainer.querySelectorAll('.cal-day-cell');
    allCells.forEach(c => {
      if (c.dataset.date === dateKey) {
        c.classList.add('selected');
      } else {
        c.classList.remove('selected');
      }
    });

    this.renderDayDetail();
  }

  renderDayDetail() {
    if (!this.detailRidesList || !this.detailDateTitle) return;

    const isEn = window.i18n && window.i18n.getLanguage() === 'en';
    const sessions = this.sessionsByDate.get(this.selectedDateStr) || [];

    // 日付タイトルの表示
    let dateFormatted = this.selectedDateStr;
    try {
      const parts = this.selectedDateStr.split('-');
      const d = new Date(parseInt(parts[0]), parseInt(parts[1]) - 1, parseInt(parts[2]));
      const jaDays = ['日', '月', '火', '水', '木', '金', '土'];
      const enDays = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];
      const dayName = isEn ? enDays[d.getDay()] : jaDays[d.getDay()];
      dateFormatted = isEn
        ? `${parts[0]}/${parts[1]}/${parts[2]} (${dayName})`
        : `${parts[0]}年${parts[1]}月${parts[2]}日 (${dayName})`;
    } catch { }

    this.detailDateTitle.textContent = dateFormatted;

    if (this.detailDayCount) {
      this.detailDayCount.textContent = isEn
        ? `${sessions.length} ride${sessions.length === 1 ? '' : 's'}`
        : `${sessions.length}件のライド`;
    }

    this.detailRidesList.innerHTML = '';

    if (sessions.length === 0) {
      // 休養日 (Rest Day)
      this.detailRidesList.innerHTML = `
        <div class="cal-rest-day-state">
          <div class="cal-rest-icon">🛋️</div>
          <div class="cal-rest-title">${isEn ? 'Rest Day' : 'この日の走行記録はありません'}</div>
          <div class="cal-rest-sub">${isEn ? 'Time to recover for your next epic ride!' : '十分なリカバリーを取り次のライドに備えましょう'}</div>
        </div>
      `;
      return;
    }

    sessions.forEach((item, index) => {
      const card = document.createElement('div');
      card.className = 'cal-detail-card';

      const d = this.parseSessionDate(item);
      const timeStr = d ? `${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}` : '--:--';
      const durationStr = this.formatFullDuration(item.MovingDurationSec || item.TotalDurationSec);

      const itemTss = typeof item.Tss === 'number' && item.Tss > 0
        ? item.Tss
        : (item.MovingDurationSec > 0 && (item.NormalizedPowerWatts > 0 || item.AvgPowerWatts > 0)
          ? ((item.MovingDurationSec * Math.pow(item.NormalizedPowerWatts || item.AvgPowerWatts, 2)) / (Math.pow(item.Ftp || 200, 2) * 3600)) * 100
          : 0);

      const ifVal = typeof item.IntensityFactor === 'number' && item.IntensityFactor > 0
        ? item.IntensityFactor
        : ((item.NormalizedPowerWatts || item.AvgPowerWatts || 0) > 0 && (item.Ftp || 200) > 0
          ? (item.NormalizedPowerWatts || item.AvgPowerWatts) / (item.Ftp || 200)
          : 0);

      const hrText = item.AvgHeartRate > 0 ? `${Math.round(item.AvgHeartRate)} bpm` : '--';
      const cadenceText = item.AvgCadence > 0 ? `${Math.round(item.AvgCadence)} rpm` : '--';
      const titleText = isEn ? `Ride #${index + 1}` : `ライド #${index + 1}`;

      card.innerHTML = `
        <div class="cal-dcard-header">
          <span class="cal-dcard-title">🚴 ${titleText}${item.RaceCount > 0 ? `<span class="cal-dcard-race">🏁 ${isEn ? `${item.RaceCount} Race${item.RaceCount > 1 ? 's' : ''}` : `レース ${item.RaceCount}区間`}</span>` : ''}</span>
          <span class="cal-dcard-time">🕒 ${timeStr} スタート</span>
        </div>
        <div class="cal-dcard-stats-grid">
          <div class="cal-dstat-item">
            <span class="cal-dstat-label">${isEn ? 'Distance' : '距離'}</span>
            <span class="cal-dstat-val text-orange">${item.DistanceKm.toFixed(2)} km</span>
          </div>
          <div class="cal-dstat-item">
            <span class="cal-dstat-label">${isEn ? 'Duration' : '走行時間'}</span>
            <span class="cal-dstat-val text-cyan">${durationStr}</span>
          </div>
          <div class="cal-dstat-item">
            <span class="cal-dstat-label">${isEn ? 'Elev Gain' : '獲得標高'}</span>
            <span class="cal-dstat-val text-green">+${Math.round(item.ElevationGainM)} m</span>
          </div>
          <div class="cal-dstat-item">
            <span class="cal-dstat-label">${isEn ? 'Avg Speed' : '平均速度'}</span>
            <span class="cal-dstat-val">${item.AvgSpeedKmh.toFixed(1)} km/h</span>
          </div>
          <div class="cal-dstat-item">
            <span class="cal-dstat-label">${isEn ? 'Avg Power' : '平均パワー'}</span>
            <span class="cal-dstat-val text-amber">${Math.round(item.AvgPowerWatts)} W</span>
          </div>
          <div class="cal-dstat-item">
            <span class="cal-dstat-label">${isEn ? 'Norm Power' : 'NP'}</span>
            <span class="cal-dstat-val text-amber">${Math.round(item.NormalizedPowerWatts || item.AvgPowerWatts)} W</span>
          </div>
          <div class="cal-dstat-item">
            <span class="cal-dstat-label">TSS</span>
            <span class="cal-dstat-val text-green">${Math.round(itemTss)}</span>
          </div>
          <div class="cal-dstat-item">
            <span class="cal-dstat-label">IF</span>
            <span class="cal-dstat-val">${ifVal > 0 ? ifVal.toFixed(2) : '--'}</span>
          </div>
          <div class="cal-dstat-item">
            <span class="cal-dstat-label">${isEn ? 'Heart Rate' : '平均心拍'}</span>
            <span class="cal-dstat-val text-rose">${hrText}</span>
          </div>
          <div class="cal-dstat-item">
            <span class="cal-dstat-label">${isEn ? 'Cadence' : 'ケイデンス'}</span>
            <span class="cal-dstat-val">${cadenceText}</span>
          </div>
          <div class="cal-dstat-item">
            <span class="cal-dstat-label">${isEn ? 'Calories' : '消費'}</span>
            <span class="cal-dstat-val text-rose">${Math.round(item.CaloriesKcal || 0)} kcal</span>
          </div>
          <div class="cal-dstat-item">
            <span class="cal-dstat-label">${isEn ? 'Max Speed' : '最高速'}</span>
            <span class="cal-dstat-val">${item.MaxSpeedKmh.toFixed(1)} km/h</span>
          </div>
        </div>
        <div class="cal-dcard-actions">
          <button class="cal-dcard-btn cal-dcard-btn-primary btn-open-history-view" data-filename="${item.FileName}">
            ${isEn ? '📜 Open in History' : '📜 走行履歴で詳細を見る'}
          </button>
          <button class="cal-dcard-btn cal-dcard-btn-sub btn-open-gpx-file" data-gpx="${item.GpxFileName}">
            ${isEn ? '📤 GPX' : '📤 GPX'}
          </button>
        </div>
      `;

      // ボタンアクション
      const btnOpenHist = card.querySelector('.btn-open-history-view');
      if (btnOpenHist) {
        btnOpenHist.addEventListener('click', (e) => {
          e.stopPropagation();
          this.openSessionInHistory(item);
        });
      }

      const btnGpx = card.querySelector('.btn-open-gpx-file');
      if (btnGpx) {
        btnGpx.addEventListener('click', (e) => {
          e.stopPropagation();
          if (item.GpxFileName) {
            this.postMessage('openLogFolder', { path: item.GpxFileName });
          }
        });
      }

      this.detailRidesList.appendChild(card);
    });
  }

  openSessionInHistory(session) {
    if (window.switchToTab) {
      window.switchToTab('tabHistory');
    }
    if (window.historyController) {
      window.historyController.selectSession(session);
    }
  }

  formatShortDuration(sec) {
    if (!sec || sec <= 0) return '0m';
    const totalMinutes = Math.floor(sec / 60);
    const hrs = Math.floor(totalMinutes / 60);
    const mins = totalMinutes % 60;
    if (hrs > 0) {
      return `${hrs}h${mins}m`;
    }
    return `${mins}m`;
  }

  formatHoursMinutes(sec) {
    if (!sec || sec <= 0) return '0h 00m';
    const totalMinutes = Math.floor(sec / 60);
    const hrs = Math.floor(totalMinutes / 60);
    const mins = totalMinutes % 60;
    return `${hrs}h ${String(mins).padStart(2, '0')}m`;
  }

  formatFullDuration(sec) {
    if (!sec || sec <= 0) return '00:00:00';
    const s = Math.floor(sec);
    const hrs = Math.floor(s / 3600);
    const mins = Math.floor((s % 3600) / 60);
    const secs = s % 60;
    return `${String(hrs).padStart(2, '0')}:${String(mins).padStart(2, '0')}:${String(secs).padStart(2, '0')}`;
  }
}

window.ActivityCalendarController = ActivityCalendarController;
