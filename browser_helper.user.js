// ==UserScript==
// @name         Motion Media Helper (配合 MotionMediaSaver.exe)
// @namespace    https://www.douyin.com/
// @version      1.0.0
// @description  提取当前页面中的图片、视频、实况照片（动态照片），并发送到本地 MotionMediaSaver.exe 自动下载合成。
// @match        https://www.douyin.com/note/*
// @match        https://www.douyin.com/video/*
// @grant        GM_xmlhttpRequest
// @grant        GM_setClipboard
// @connect      127.0.0.1
// ==/UserScript==

(function () {
  'use strict';

  const ENDPOINT = 'http://127.0.0.1:18765/download';
  const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

  function createButton() {
    if (document.getElementById('dy-dl-helper-btn')) return;
    const btn = document.createElement('button');
    btn.id = 'dy-dl-helper-btn';
    btn.textContent = '⬇ 提取并下载';
    Object.assign(btn.style, {
      position: 'fixed',
      right: '24px',
      bottom: '96px',
      zIndex: '999999',
      padding: '10px 16px',
      background: '#fe2c55',
      color: '#fff',
      border: 'none',
      borderRadius: '20px',
      fontSize: '14px',
      fontWeight: 'bold',
      cursor: 'pointer',
      boxShadow: '0 4px 12px rgba(0,0,0,0.25)',
    });
    btn.addEventListener('click', () => runExtract(btn));
    document.body.appendChild(btn);
  }

  function getActiveSlideMedia() {
    const img = document.querySelector('.RFe2KjM2 img.o0KibnKo, img.c1Cfc36v, [data-active-picture-index] img');
    const vid = document.querySelector('.K5Aw1VvF video.LWLVJYJO, video.LWLVJYJO');
    let videoUrl = '';
    if (vid) {
      const src = vid.querySelector('source[src*="douyinvod"], source[src]');
      videoUrl = src ? src.src : (vid.currentSrc || '');
    }
    return {
      imageUrl: img ? img.src : '',
      videoUrl: videoUrl,
    };
  }

  function getNextButton() {
    return document.querySelector(
      '.xgplayer-icon-right, [data-e2e="video-switch-next-arrow"], button[aria-label="下一张"], .dySwiperSlideNext'
    );
  }

  async function extractItems(btn) {
    const isNote = location.pathname.includes('/note/');
    const items = [];

    if (isNote) {
      const seen = new Set();
      let stagnant = 0;
      for (let i = 0; i < 30; i++) {
        btn.textContent = `⏳ 正在提取第 ${i + 1} 张...`;
        await sleep(900);
        const { imageUrl, videoUrl } = getActiveSlideMedia();
        const key = imageUrl || videoUrl;
        if (key && !seen.has(key)) {
          seen.add(key);
          stagnant = 0;
          if (videoUrl && imageUrl) {
            items.push({ type: 'live_photo', index: items.length + 1, image_url: imageUrl, video_url: videoUrl });
          } else if (imageUrl) {
            items.push({ type: 'image', index: items.length + 1, image_url: imageUrl });
          }
        } else {
          stagnant++;
        }

        const nextBtn = getNextButton();
        if (!nextBtn || nextBtn.disabled || stagnant >= 2) break;
        nextBtn.click();
        await sleep(500);
      }
    } else {
      const v = document.querySelector('xg-video-container video, video');
      let videoUrl = '';
      if (v) {
        const src = v.querySelector('source[src*="douyinvod"], source[src]');
        videoUrl = src ? src.src : (v.currentSrc || '');
      }
      if (videoUrl) {
        items.push({ type: 'video', index: 1, video_url: videoUrl });
      }
    }

    return items;
  }

  function sendToDownloader(payload, btn) {
    const json = JSON.stringify(payload);
    GM_setClipboard(json, 'text');

    GM_xmlhttpRequest({
      method: 'POST',
      url: ENDPOINT,
      headers: { 'Content-Type': 'application/json' },
      data: json,
      onload: (resp) => {
        if (resp.status >= 200 && resp.status < 300) {
          btn.textContent = `✅ 已发送 ${payload.items.length} 项到下载器`;
        } else {
          btn.textContent = '⚠ 已复制到剪贴板，请手动导入';
        }
        setTimeout(() => (btn.textContent = '⬇ 提取并下载'), 3000);
      },
      onerror: () => {
        btn.textContent = '⚠ 未检测到下载器，已复制到剪贴板';
        setTimeout(() => (btn.textContent = '⬇ 提取并下载'), 3500);
      },
    });
  }

  async function runExtract(btn) {
    btn.disabled = true;
    try {
      const awemeId = (location.pathname.match(/\/(?:note|video)\/(\d+)/) || [])[1] || '';
      const title = document.title.replace(/\s*-\s*抖音$/, '').trim();
      const author = (document.querySelector('[data-e2e="user-info-name"], .arnSiSbK')?.textContent || '').trim();
      const items = await extractItems(btn);
      if (!items.length) {
        btn.textContent = '❌ 未找到可提取媒体';
        setTimeout(() => (btn.textContent = '⬇ 提取并下载'), 3000);
        return;
      }
      sendToDownloader({ title, author, aweme_id: awemeId, items }, btn);
    } finally {
      btn.disabled = false;
    }
  }

  setInterval(createButton, 1500);
  createButton();
})();
