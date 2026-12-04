'use strict';

const bridge = window.chrome.webview;
const send = (type, options = {}) => bridge.postMessage({ type, ...options });
const get = id => document.getElementById(id);
const score = get('score');
const artistPlayer = get('artist-player');
let audioUrl = '';

function closeArtistPlayer() {
  artistPlayer.replaceChildren();
  artistPlayer.hidden = true;
  get('track-player').setAttribute('aria-expanded', 'false');
}

get('track-player').addEventListener('click', () => {
  if (!artistPlayer.hidden) { closeArtistPlayer(); return; }
  score.pause();
  const frame = document.createElement('iframe');
  frame.title = 'Justice — Flower in a Hurricane';
  frame.sandbox = 'allow-scripts allow-same-origin';
  frame.src = 'https://bandcamp.com/EmbeddedPlayer/v=2/album=140357069/size=small/bgcol=241730/linkcol=ff74b3/tracklist=false/artwork=small/transparent=true/';
  artistPlayer.replaceChildren(frame);
  artistPlayer.hidden = false;
  get('track-player').setAttribute('aria-expanded', 'true');
});

function render(state) {
  const path = get('path');
  path.textContent = state.directory || 'Укажи свою сборку 1.0.2.1';
  path.title = state.directory;
  const locale = get('locale');
  locale.replaceChildren(new Option('Как в Windows', ''));
  for (const language of state.languages) locale.add(new Option(`${language.name} · ${language.code}`, language.code));
  locale.value = state.locale;
  locale.disabled = state.busy || !state.languages.length;
  get('multiplier').value = state.multiplier;
  get('multiplier').disabled = state.busy;
  get('play').disabled = state.busy || !state.hasBuild || !state.sdkReady || !state.runtimeReady;
  get('sdk').hidden = state.sdkReady;
  get('sdk').disabled = state.busy || !state.runtimeReady;
  document.querySelector('[data-action="build"]').disabled = state.busy;
  get('localAudio').hidden = !state.music || !score.hidden;
  if (state.music) get('music-name').textContent = state.music;
  score.volume = state.volume / 100;
}

bridge.addEventListener('message', async event => {
  const data = event.data;
  if (data.type === 'state') render(data);
  if (data.type === 'notice') get('notice').textContent = data.text;
  if (data.type === 'pauseAudio') { score.pause(); closeArtistPlayer(); }
  if (data.type !== 'audio' || !event.additionalObjects?.[0]) return;
  try {
    const file = await event.additionalObjects[0].getFile();
    closeArtistPlayer();
    if (audioUrl) URL.revokeObjectURL(audioUrl);
    audioUrl = URL.createObjectURL(file);
    score.src = audioUrl;
    score.hidden = false;
    get('localAudio').hidden = true;
    await score.play().catch(() => { get('notice').textContent = 'Нажми Play в аудиоплеере.'; });
  } catch {
    get('notice').textContent = 'Не удалось прочитать аудиофайл.';
  }
});

document.querySelectorAll('[data-action]').forEach(button => button.addEventListener('click', () => send(button.dataset.action)));
document.querySelectorAll('[data-link]').forEach(button => button.addEventListener('click', () => send('link', { value: button.dataset.link })));
get('locale').addEventListener('change', event => send('locale', { value: event.target.value }));
get('multiplier').addEventListener('change', event => send('multiplier', { value: Number(event.target.value) }));
score.addEventListener('volumechange', () => send('volume', { value: Math.round(score.volume * 100) }));
window.addEventListener('unload', () => { if (audioUrl) URL.revokeObjectURL(audioUrl); });
send('ready');
