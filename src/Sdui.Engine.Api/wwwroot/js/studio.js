/**
 * SDUI Studio & Dual Mobile Simulator Client
 * Communicates with .NET SDUI Engine API using capability headers and ETags.
 */

class SduiStudio {
  static state = {
    screenKey: 'home',
    platform: 'ios',
    appVersion: '2.0.0',
    deviceId: 'iphone-emre-001',
    lastETag: null,
    resolvedData: null,
    masterDefinition: null
  };

  static async init() {
    this.bindEvents();
    await this.loadMasterCatalog();
    await this.fetchResolvedScreen();
  }

  static bindEvents() {
    document.getElementById('screen-select').addEventListener('change', async (e) => {
      this.state.screenKey = e.target.value;
      this.state.lastETag = null;
      await this.loadMasterDefinition();
      await this.fetchResolvedScreen();
    });

    document.querySelectorAll('.platform-btn').forEach(btn => {
      btn.addEventListener('click', async () => {
        document.querySelectorAll('.platform-btn').forEach(b => b.classList.remove('active'));
        btn.classList.add('active');
        this.state.platform = btn.dataset.platform;
        this.state.lastETag = null;
        await this.fetchResolvedScreen();
      });
    });

    document.getElementById('version-select').addEventListener('change', async (e) => {
      this.state.appVersion = e.target.value;
      this.state.lastETag = null;
      await this.fetchResolvedScreen();
    });

    document.getElementById('device-id-input').addEventListener('change', async (e) => {
      this.state.deviceId = e.target.value.trim() || 'anonymous';
      this.state.lastETag = null;
      await this.fetchResolvedScreen();
    });

    document.getElementById('btn-random-device').addEventListener('click', async () => {
      const randomHex = Math.floor(Math.random() * 9000 + 1000);
      const newId = `device-${this.state.platform}-${randomHex}`;
      document.getElementById('device-id-input').value = newId;
      this.state.deviceId = newId;
      this.state.lastETag = null;
      await this.fetchResolvedScreen();
    });

    document.getElementById('btn-test-etag').addEventListener('click', async () => {
      await this.fetchResolvedScreen(true);
    });

    document.getElementById('btn-publish-banner').addEventListener('click', async () => {
      await this.publishBannerEdit();
    });

    document.getElementById('btn-reset-schema').addEventListener('click', async () => {
      await this.resetCurrentScreen();
    });
  }

  static async loadMasterCatalog() {
    const res = await fetch('/api/v1/admin/screens');
    const screens = await res.json();
    const select = document.getElementById('screen-select');
    select.innerHTML = screens.map(s =>
      `<option value="${s.screenKey}">${s.title} (${s.screenKey})</option>`
    ).join('');
    select.value = this.state.screenKey;
    await this.loadMasterDefinition();
  }

  static async loadMasterDefinition() {
    const res = await fetch(`/api/v1/admin/screens/${this.state.screenKey}`);
    this.state.masterDefinition = await res.json();

    const firstBanner = this.state.masterDefinition.components.find(c => c.type === 'banner');
    const editorPanel = document.getElementById('live-banner-editor');
    if (firstBanner) {
      editorPanel.style.display = 'flex';
      document.getElementById('edit-banner-title').value = firstBanner.title || '';
      document.getElementById('edit-banner-subtitle').value = firstBanner.subtitle || '';
      document.getElementById('edit-banner-cta').value = firstBanner.ctaLabel || '';
      document.getElementById('edit-banner-rollout').value = firstBanner.rolloutPercentage ?? 100;
    } else {
      editorPanel.style.display = 'none';
    }
  }

  static async fetchResolvedScreen(useETag = false) {
    const url = `/api/v1/screens/${this.state.screenKey}`;
    const headers = {
      'X-Platform': this.state.platform,
      'X-App-Version': this.state.appVersion,
      'X-Device-Id': this.state.deviceId,
      'X-Locale': 'tr'
    };

    if (useETag && this.state.lastETag) {
      headers['If-None-Match'] = this.state.lastETag;
    }

    const startTime = performance.now();
    const response = await fetch(url, { headers });
    const elapsedMs = Math.round(performance.now() - startTime);

    const statusBadge = document.getElementById('http-status-val');
    const etagBox = document.getElementById('http-etag-val');
    const sizeBox = document.getElementById('http-size-val');

    if (response.status === 304) {
      statusBadge.textContent = `304 Not Modified (${elapsedMs} ms)`;
      sizeBox.textContent = '0 bytes (Önbellek Kullanıldı)';
      this.logDeepLink(`HTTP 304 Not Modified: Sunucu içerik değişmediği için payload göndermedi (ETag: ${this.state.lastETag})`);
      return;
    }

    const rawText = await response.text();
    const data = JSON.parse(rawText);

    this.state.resolvedData = data;
    this.state.lastETag = response.headers.get('ETag') || data.eTag;

    statusBadge.textContent = `${response.status} OK (${elapsedMs} ms)`;
    etagBox.textContent = this.state.lastETag;
    sizeBox.textContent = `${new Blob([rawText]).size} bytes`;

    this.renderMobilePreview(data);
    this.renderDiagnostics(data.diagnostics);
    this.renderJsonWire(data);
  }

  static async publishBannerEdit() {
    if (!this.state.masterDefinition) return;

    const updatedComponents = this.state.masterDefinition.components.map(c => {
      if (c.type === 'banner' && c.id === this.state.masterDefinition.components.find(x => x.type === 'banner')?.id) {
        return {
          ...c,
          title: document.getElementById('edit-banner-title').value,
          subtitle: document.getElementById('edit-banner-subtitle').value,
          ctaLabel: document.getElementById('edit-banner-cta').value,
          rolloutPercentage: parseInt(document.getElementById('edit-banner-rollout').value, 10) || 100
        };
      }
      return c;
    });

    const res = await fetch(`/api/v1/admin/screens/${this.state.screenKey}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        title: this.state.masterDefinition.title,
        description: this.state.masterDefinition.description,
        components: updatedComponents
      })
    });

    if (res.ok) {
      this.state.masterDefinition = await res.json();
      this.state.lastETag = null;
      await this.fetchResolvedScreen();
      this.logDeepLink(`Canlı Şema Güncellendi -> Revizyon #${this.state.masterDefinition.revision} (Mağaza onayı beklenmeden yayınlandı)`);
    }
  }

  static async resetCurrentScreen() {
    const res = await fetch(`/api/v1/admin/screens/${this.state.screenKey}/reset`, { method: 'POST' });
    if (res.ok) {
      this.state.lastETag = null;
      await this.loadMasterDefinition();
      await this.fetchResolvedScreen();
      this.logDeepLink(`'${this.state.screenKey}' şeması varsayılan haline sıfırlandı.`);
    }
  }

  static renderMobilePreview(data) {
    const frame = document.getElementById('device-frame');
    const notch = document.getElementById('device-notch');
    const isAndroid = this.state.platform === 'android';

    frame.className = `device-frame ${isAndroid ? 'android' : 'ios'}`;
    notch.className = isAndroid ? 'android-camera' : 'dynamic-island';

    document.getElementById('mobile-screen-title').textContent = data.title;
    document.getElementById('mobile-rev-pill').textContent = `${data.platform.toUpperCase()} v${data.appVersion} • r${data.schemaRevision}`;

    const canvas = document.getElementById('mobile-canvas');
    if (!data.components || data.components.length === 0) {
      canvas.innerHTML = `<div style="padding:2rem;text-align:center;color:#64748b;font-size:0.78rem;">Bu cihaz ve sürüm için gösterilecek uyumlu bileşen bulunamadı.</div>`;
      return;
    }

    canvas.innerHTML = data.components.map(c => this.renderMobileNode(c)).join('');
  }

  static renderMobileNode(c) {
    switch (c.type) {
      case 'banner':
        return `
          <div class="sdui-banner ${c.variant === 'highlight' ? 'highlight' : ''}">
            ${c.tag ? `<span class="sdui-banner-tag">${this.escape(c.tag)}</span>` : ''}
            <div class="sdui-banner-title">${this.escape(c.title)}</div>
            <div class="sdui-banner-sub">${this.escape(c.subtitle)}</div>
            ${c.ctaLabel ? `<button class="sdui-banner-btn" onclick="SduiStudio.handleDeepLink('${this.escape(c.actionUri || '')}')">${this.escape(c.ctaLabel)}</button>` : ''}
          </div>
        `;

      case 'metric_strip':
        return `
          <div class="sdui-metrics">
            ${(c.items || []).map(m => `
              <div class="sdui-metric-box">
                <div class="sdui-metric-lbl">${this.escape(m.label)}</div>
                <div class="sdui-metric-val">${this.escape(m.value)}</div>
                ${m.sublabel ? `<div class="sdui-metric-sub">${this.escape(m.sublabel)}</div>` : ''}
              </div>
            `).join('')}
          </div>
        `;

      case 'action_grid':
        return `
          <div>
            ${c.sectionTitle ? `<div class="sdui-section-lbl">${this.escape(c.sectionTitle)}</div>` : ''}
            <div class="sdui-grid" style="grid-template-columns: repeat(${c.columns || 2}, 1fr);">
              ${(c.items || []).map(tile => `
                <button class="sdui-tile" onclick="SduiStudio.handleDeepLink('${this.escape(tile.actionUri)}')">
                  <div class="sdui-tile-top">
                    ${this.getSvgIcon(tile.icon)}
                    ${tile.badge ? `<span class="sdui-tile-badge">${this.escape(tile.badge)}</span>` : ''}
                  </div>
                  <div class="sdui-tile-title">${this.escape(tile.title)}</div>
                  <div class="sdui-tile-sub">${this.escape(tile.subtitle)}</div>
                </button>
              `).join('')}
            </div>
          </div>
        `;

      case 'card_list':
        return `
          <div>
            <div class="sdui-section-lbl">${this.escape(c.sectionTitle)}</div>
            <div class="sdui-card-list">
              ${(c.items || []).map(row => `
                <button class="sdui-card-row" onclick="SduiStudio.handleDeepLink('${this.escape(row.actionUri)}')">
                  <div>
                    <div class="sdui-card-title">${this.escape(row.title)}</div>
                    <div class="sdui-card-sub">${this.escape(row.subtitle)}</div>
                  </div>
                  <span class="sdui-card-meta">${this.escape(row.meta)}</span>
                </button>
              `).join('')}
            </div>
          </div>
        `;

      case 'notice':
        return `
          <div class="sdui-notice ${c.severity === 'info' ? 'info' : ''}">
            <div class="sdui-notice-title">${this.escape(c.title)}</div>
            <div class="sdui-notice-msg">${this.escape(c.message)}</div>
          </div>
        `;

      case 'spacer':
        return `<div style="height:${c.heightDp || 12}px;"></div>`;

      default:
        return '';
    }
  }

  static renderDiagnostics(diagnostics = []) {
    const container = document.getElementById('diagnostics-container');
    container.innerHTML = diagnostics.map(d => {
      let badgeClass = 'diag-included';
      if (d.outcome === 'ReplacedWithFallback') badgeClass = 'diag-fallback';
      else if (d.outcome.startsWith('Omitted')) badgeClass = 'diag-omitted';

      return `
        <div class="diag-row">
          <span class="diag-id">${this.escape(d.componentId)}</span>
          <span class="diag-reason">${this.escape(d.reason)}</span>
          <span class="diag-badge ${badgeClass}">${this.escape(d.outcome)}</span>
        </div>
      `;
    }).join('');
  }

  static renderJsonWire(data) {
    const wire = {
      screenKey: data.screenKey,
      title: data.title,
      schemaRevision: data.schemaRevision,
      eTag: data.eTag,
      components: data.components
    };
    document.getElementById('json-wire-viewer').textContent = JSON.stringify(wire, null, 2);
  }

  static handleDeepLink(uri) {
    const engine = this.state.platform === 'ios' ? 'SwiftUI Router' : 'Compose NavController';
    this.logDeepLink(`[${engine}] Tetiklendi -> ${uri}`);
  }

  static logDeepLink(msg) {
    const box = document.getElementById('deeplink-console');
    box.textContent = msg;
  }

  static getSvgIcon(key) {
    const icons = {
      wallet: `<svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="2" y="5" width="20" height="14" rx="2"/><line x1="2" y1="10" x2="22" y2="10"/></svg>`,
      clock: `<svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><polyline points="12 6 12 12 16 14"/></svg>`,
      layers: `<svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polygon points="12 2 2 7 12 12 22 7 12 2"/><polyline points="2 17 12 22 22 17"/><polyline points="2 12 12 17 22 12"/></svg>`,
      message: `<svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"/></svg>`
    };
    return icons[key] || `<svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="3" y="3" width="18" height="18" rx="2"/></svg>`;
  }

  static escape(str) {
    return String(str ?? '')
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;');
  }
}

window.SduiStudio = SduiStudio;
document.addEventListener('DOMContentLoaded', () => SduiStudio.init());
