// MyYtMusic köprüsü: YouTube Music sayfasında çalışır, çalan şarkıyı uygulamaya bildirir
// ve uygulamadan gelen komutları (oynat/duraklat, sonraki, önceki, beğen) uygular.
(() => {
  if (window.top !== window || window.__myytm) return;
  window.__myytm = true;
  if (!location.hostname.endsWith('music.youtube.com')) return;

  const post = (msg) => {
    try { window.chrome.webview.postMessage(msg); } catch { /* köprü yok */ }
  };

  const text = (el) => (el && el.textContent ? el.textContent.trim() : '');

  function bestArtwork(md) {
    const list = (md && md.artwork) || [];
    let best = '', bestW = -1;
    for (const a of list) {
      const w = parseInt(String(a.sizes || '').split('x')[0], 10) || 0;
      if (w > bestW) { bestW = w; best = a.src || ''; }
    }
    if (!best) {
      const img = document.querySelector('ytmusic-player-bar .image');
      best = (img && img.src) || '';
    }
    return best;
  }

  function videoId() {
    try {
      const p = document.getElementById('movie_player');
      const d = p && p.getVideoData && p.getVideoData();
      if (d && d.video_id) return d.video_id;
    } catch { /* yok say */ }
    try { return new URL(location.href).searchParams.get('v') || ''; } catch { return ''; }
  }

  function liked() {
    const r = document.querySelector('ytmusic-player-bar ytmusic-like-button-renderer');
    return !!(r && r.getAttribute('like-status') === 'LIKE');
  }

  function readState() {
    const v = document.querySelector('video');
    const md = navigator.mediaSession && navigator.mediaSession.metadata;
    const bar = document.querySelector('ytmusic-player-bar');
    let title = (md && md.title) || text(bar && bar.querySelector('.title'));
    let artist = (md && md.artist) || '';
    if (!artist && bar) {
      const byline = text(bar.querySelector('.byline'));
      artist = byline.split('•')[0].trim();
    }
    // Reklam çalarken şarkı yokmuş gibi davran (Discord'a reklam gitmesin)
    const ad = !!document.querySelector('#movie_player.ad-showing, #movie_player.ad-interrupting');
    const hasTrack = !ad && !!(v && title && (v.currentSrc || v.src));
    return {
      type: 'state',
      hasTrack,
      title: title || '',
      artist: artist || '',
      album: (md && md.album) || '',
      artwork: bestArtwork(md),
      videoId: hasTrack ? videoId() : '',
      paused: !v || v.paused || v.ended,
      position: v ? v.currentTime || 0 : 0,
      duration: v && isFinite(v.duration) ? v.duration : 0,
      liked: liked(),
    };
  }

  let lastKey = '';
  let lastSent = 0;
  let hookedVideo = null;

  function tick(force) {
    const s = readState();
    const key = [s.hasTrack, s.title, s.artist, s.videoId, s.paused, s.liked, Math.round(s.duration)].join('|');
    const now = Date.now();
    if (force || key !== lastKey || now - lastSent > 5000) {
      lastKey = key;
      lastSent = now;
      post(s);
    }
    const v = document.querySelector('video');
    if (v && v !== hookedVideo) {
      hookedVideo = v;
      for (const ev of ['play', 'pause', 'seeked', 'loadedmetadata', 'ended']) {
        v.addEventListener(ev, () => setTimeout(() => tick(true), 50));
      }
    }
  }

  setInterval(() => tick(false), 1000);

  const click = (sel) => {
    const el = document.querySelector(sel);
    if (el) { el.click(); return true; }
    return false;
  };

  window.__myytmCmd = (cmd) => {
    switch (cmd) {
      case 'playpause':
        if (!click('ytmusic-player-bar #play-pause-button')) {
          const v = document.querySelector('video');
          if (v) v.paused ? v.play() : v.pause();
        }
        break;
      case 'next':
        click('ytmusic-player-bar .next-button');
        break;
      case 'previous':
        click('ytmusic-player-bar .previous-button');
        break;
      case 'like':
        click('ytmusic-player-bar ytmusic-like-button-renderer #button-shape-like button') ||
          click('ytmusic-player-bar ytmusic-like-button-renderer .like');
        break;
    }
    setTimeout(() => tick(true), 300);
  };

  // Biraz daha "uygulama" hissi: ince koyu kaydırma çubukları
  const css = `
    ::-webkit-scrollbar { width: 10px; height: 10px; }
    ::-webkit-scrollbar-track { background: transparent; }
    ::-webkit-scrollbar-thumb { background: rgba(255,255,255,.18); border-radius: 5px; border: 2px solid transparent; background-clip: padding-box; }
    ::-webkit-scrollbar-thumb:hover { background: rgba(255,255,255,.32); background-clip: padding-box; border: 2px solid transparent; }
  `;
  const addCss = () => {
    const st = document.createElement('style');
    st.id = 'myytm-style';
    st.textContent = css;
    document.head.appendChild(st);
  };
  if (document.head) addCss(); else document.addEventListener('DOMContentLoaded', addCss);
})();
