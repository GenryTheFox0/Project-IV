'use strict';

const buildOrder = [8];
const displayOptions = [
  ['resolution', 'Разрешение', {
    '1280x720': '1280 × 720', '1280x800':'1280 × 800','1664x936': '1664 × 936','1680x1050':'1680 × 1050', '1920x1080': '1920 × 1080',
    '1920x1200':'1920 × 1200','2560x1440': '2560 × 1440','2560x1600':'2560 × 1600', '3840x2160': '3840 × 2160','3840x2400':'3840 × 2400'
  }],
  ['display_mode', 'Окно', {borderless:'Без рамки', windowed:'В окне'}],
  ['frame_rate', 'Лимит FPS', {'20':'20', '30':'30', '40':'40', '60':'60'}],
  ['perfOverlay', 'Счётчик FPS', {on:'Вкл.', off:'Выкл.'}],
  ['skipIntro', 'Вступление игры', {on:'Пропустить', off:'Показать'}]
];
const renderOptions = [
  ['upscaler', 'Масштабирование', {dlss:'DLSS', fsr:'FSR', xess:'XeSS', off:'Выкл.'}],
  ['upscaler_mode', 'Качество', {
    native:'Нативное', 'ultra quality':'Ультракачество', quality:'Качество',
    balanced:'Баланс', performance:'Скорость', 'ultra performance':'Ультраскорость'
  }],
  ['frame_generator', 'Генератор', {dlss:'DLSS', xess:'XeSS', fsr:'FSR'}],
  ['frame_generation', 'Генерация кадров', {off:'Выкл.', '2x':'2×', '3x':'3×', '4x':'4×'}],
  ['reflex', 'NVIDIA Reflex', {off:'Выкл.', on:'Вкл.', boost:'Boost'}],
  ['texture_detail', 'Текстуры', {full:'Полные', '1 level down':'На уровень ниже', '2 levels down':'На два ниже'}]
];

const keyLabels = [
  ['MoveUp', 'Вперёд / газ'], ['MoveDown', 'Назад / тормоз'],
  ['MoveLeft', 'Влево'], ['MoveRight', 'Вправо'], ['Sprint', 'Бег'],
  ['Handbrake', 'Прыжок / ручник'], ['A', 'Подтвердить'], ['B', 'Присесть / назад'],
  ['Y', 'Сесть / выйти'], ['X', 'Действие X'], ['DpadDown', 'Смена героя'],
  ['DpadRight', 'Взаимодействие'], ['RB', 'Действие RB'], ['LB', 'Меню выбора'],
  ['AircraftYawLeft', 'Руль влево'], ['AircraftYawRight', 'Руль вправо'],
  ['RightStickMouse', 'Правый стик мышью'], ['Menu', 'Пауза'],
  ['DpadUp','Телефон'], ['DpadLeft','Меню транспорта'], ['LS','Сигнал'], ['RS','Взгляд назад'],
  ['View','Карта / камера'], ['Headlights','Фары'], ['Focus','Концентрация'], ['Dive','Нырнуть'],
  ['VehicleAim','Прицел в транспорте'],['SwitchShoulder','Смена плеча'],['QuickThrow','Быстрое действие'],['LT','Левый триггер'], ['RT','Правый триггер'],
  ['LookUp','Камера вверх'], ['LookDown','Камера вниз'], ['LookLeft','Камера влево'], ['LookRight','Камера вправо']
];

let editingGraphics = null;
let editingIndex = null;
let launchStatus = '';

function icon(name) {
  const element = document.createElement('i');
  element.className = 'ico icon-' + name;
  element.setAttribute('aria-hidden', 'true');
  return element;
}

function buildButton(profile, index, compact = false) {
  const button = document.createElement('button');
  button.type = 'button';
  button.dataset.profile = index;
  const name = document.createElement('span');
  name.textContent = compact ? profile.name.replace('VODKA ', '') : profile.name;
  if (!compact) button.append(icon(profile.managed ? 'layers' : 'folder'));
  button.append(name);
  if (!compact) button.append(icon('check'));
  button.addEventListener('click', () => {
    closeProfiles();
    if (state.running || state.active === index) return;
    if (page === 'builds') commitFields();
    send('profile', {index});
  });
  return button;
}

function closeProfiles() {
  $('profileMenu').hidden = true;
  $('profilePicker').setAttribute('aria-expanded', 'false');
}

function createProfileLists() {
  const favorite = buildOrder.filter(index => state.profiles[index]?.managed);
  for (const index of buildOrder) {
    const profile = state.profiles[index];
    if (!profile) continue;
    $('profileTabs').append(buildButton(profile, index));
    if (profile.managed) $('quickProfiles').append(buildButton(profile, index));
  }
  for (const group of all('[data-switch]')) {
    for (const index of favorite) group.append(buildButton(state.profiles[index], index, true));
  }
}

function showProfile(profile) {
  if (!$('profileTabs').children.length) createProfileLists();
  const status = state.running ? (launchStatus || 'Запущена') :
    profile.ready ? 'Готово' : profile.error || (profile.exe ? 'Проверь путь' : 'Выбери EXE');
  $('homeProfile').textContent = profile.name;
  $('homeStatus').textContent = state.running ? 'В игре' : profile.ready ? (state.corePresent?'Готова':'Нужны компоненты') : 'Настроить';
  $('homeStatus').title = status;
  $('statusLamp').classList.toggle('ready', profile.ready);
  $('buildName').textContent = profile.name;
  $('buildStatus').textContent = status;
  $('buildStatus').classList.toggle('ready', profile.ready);
  $('profilePicker').disabled = state.running;
  $('play').disabled = state.running;
  $('playProfile').disabled = state.running || !profile.ready;
  $('playText').textContent = state.running ? (launchStatus || 'Запускается…') : profile.ready ? (state.corePresent?'Играть':'Установить') : 'Настроить';
  $('miniName').textContent = profile.name;
  $('miniPlayText').textContent = $('playText').textContent;
  $('miniPlay').disabled = state.running;
  $('quickGraphics').dataset.pageTo = profile.managed ? 'graphics' : 'builds';
  $('homeSpecs').textContent = profile.managed ? graphicsSummary(profile) : (profile.ready ? 'Параметры запуска' : status);
  for (const button of all('[data-profile]')) {
    const selected = Number(button.dataset.profile) === state.active;
    button.classList.toggle('active', selected);
    button.setAttribute('aria-pressed', String(selected));
    button.disabled = state.running;
  }
  $('buildForm').hidden = !!profile.managed;
  $('managedDetails').hidden = !profile.managed;
  if (profile.managed) {
    $('advanced').disabled = $('chooseTitle').disabled = state.running;
    $('paths').replaceChildren();
    for (const [label, value, key] of [
      ['Исполняемый файл', profile.exe], ['Игра', profile.game],
      ['Сохранения', profile.data, 'data'], ['Кэш', profile.cache, 'cache']
    ]) {
      const row = document.createElement('div');
      const caption = document.createElement('span');
      caption.textContent = label;
      const path = document.createElement(key ? 'button' : 'strong');
      path.textContent = value || 'Путь не указан';
      path.title = value || '';
      if (key) {
        path.append(icon('folder-open'));
        path.addEventListener('click', () => send('openProfileFile', {item:key}));
      }
      row.append(caption, path);
      $('paths').append(row);
    }
  }
  if (editingIndex !== state.active || !editingGraphics) {
    editingIndex = state.active;
    editingGraphics = null;
    renderGraphics();
  }
  if(page==='controls')renderKeys(profile);
}

function graphicsSummary(profile) {
  if (!profile.ready) return profile.error || 'Проверь параметры сборки';
  const g = profile.options;
  const consoleName = g.console === 'series-s' ? 'Series S' : 'Series X';
  const resolution = g.resolution === 'default' ? '' : g.resolution.split('x')[1] + 'p';
  let quality = ({dlss:'DLSS', fsr:'FSR', xess:'XeSS'})[g.upscaler];
  if (g.upscaler === 'dlss' && g.upscaler_mode === 'native' && g.console === 'series-x') quality = 'DLAA';
  const multiplier = ['default', 'off'].includes(g.frame_generation) ? '' : 'FG ' + g.frame_generation.replace('x', '×');
  return [consoleName, resolution, quality, multiplier].filter(Boolean).join('   ·   ');
}

function renderKeys(profile) {
  $('camRow').hidden=true;
  $('captureMouse').checked=state.capture!==false;
  $('camKey').checked=!!profile.camera;
  $('camKey').disabled=state.running;
  $('camKey').onchange=()=>send('camera',{value:$('camKey').checked});
  $('editKeys').hidden = !profile.managed;
  $('editKeys').disabled = state.running || !profile.ready;
  const guide = $('keyGuide');
  guide.replaceChildren();
  if (!profile.managed || !profile.ready) {
    const hint = document.createElement('p');
    hint.textContent = 'Для этой сборки раскладка задаётся в самой игре.';
    guide.append(hint);
    return;
  }
  const keys = new Map(Object.entries(profile.keys).map(([key, value]) => [key.toLowerCase(), value]));
  for (const [key, title] of keyLabels) {
    const raw=keys.get(key.toLowerCase());
    const value = profile.camera&&key==='RightStickMouse'&&raw==='V'?'B':raw;
    if (!value) continue;
    const row = document.createElement('div');
    const keycap = document.createElement('button');
    keycap.type = 'button';
    keycap.disabled = state.running;
    keycap.title = 'Переназначить · ' + title;
    keycap.setAttribute('aria-label', title + ' · ' + value);
    keycap.onclick = () => openKeyEditor(key, title, raw, keys);
    keycap.textContent = value.replace(/Mouse([123])/g, (_, num) => ['','ЛКМ','ПКМ','СКМ'][num]);
    row.append(title, keycap);
    guide.append(row);
  }
}

function openKeyEditor(action, title, previous, keys) {
  const dialog = $('keyDialog');
  const field = $('keyInput');
  const save = $('assignKey');
  const initial = previous.split(',')[0].trim();
  const index = state.active;
  const note = 'Меняется первая клавиша. Вторая остаётся на месте.';
  $('keyAction').textContent = title;
  $('keyFeedback').textContent = note;
  field.textContent = 'Сейчас ' + previous + '  ·  Нажми новую клавишу';
  save.disabled = true;
  function choose(key) {
    if (!key) return;
    field.textContent = initial + '   →   ' + key;
    const collisions = keyLabels.filter(([name]) => name !== action &&
      keys.get(name.toLowerCase())?.split(',').some(k => k.trim().toLowerCase() === key.toLowerCase()));
    $('keyFeedback').textContent = collisions.length ?
      'Эта кнопка также назначена на «' + collisions.map(([,label]) => label).join('», «') + '».' : note;
    save.disabled = initial.toLowerCase() === key.toLowerCase();
    save.onclick = () => {
      send('assignKey', {index, action, previous, key});
      dialog.close();
    };
  }
  field.onkeydown = event => {
    if (event.key === 'Escape' || event.repeat) return;
    event.preventDefault();
    const code = event.code;
    const named = {
      AltLeft:'LAlt', AltRight:'RAlt', ShiftLeft:'Shift', ShiftRight:'RShift',
      ControlLeft:'Ctrl', ControlRight:'RCtrl', BracketLeft:'LBracket', BracketRight:'RBracket',
      Equal:'Equals', Backquote:'Grave', NumpadEnter:'Enter'
    };
    if (/^(Key[A-Z]|Digit[0-9])$/.test(code)) choose(code.slice(-1));
    else if (/^Numpad[0-9]$/.test(code)) choose('Num' + code.slice(-1));
    else if (code.startsWith('Arrow')) choose(code.slice(5));
    else if (/^(Space|Tab|Enter|CapsLock|Backspace|PageUp|PageDown|Insert|Delete|Home|End|Comma|Period|Minus|Semicolon|Quote|Backslash|Slash|F[1-9]|F1[0-2])$/.test(code)) choose(code);
    else if (named[code]) choose(named[code]);
    else $('keyFeedback').textContent = 'Эта клавиша недоступна.';
  };
  field.onpointerdown = event => {
    event.preventDefault();
    field.focus();
    choose(['Mouse1','Mouse3','Mouse2','Mouse4','Mouse5'][event.button]);
  };
  field.oncontextmenu = event => event.preventDefault();
  $('cancelKey').onclick = $('discardKey').onclick = () => dialog.close();
  dialog.showModal();
  field.focus();
}

function createOptions(target, fields) {
  for (const [name, title, values] of fields) {
    const label = document.createElement('label');
    label.className = 'field';
    const select = document.createElement('select');
    select.name = name;
    select.add(new Option('Из игры', 'default'));
    for (const [value, text] of Object.entries(values)) select.add(new Option(text, value));
    label.append(title, select);
    $(target).append(label);
    select.onchange = () => updateGraphics(name, select.value);
  }
}

function updateGraphics(name, value) {
  const profile = state.profiles[state.active];
  if (!editingGraphics) editingGraphics = {...profile.options};
  const g = editingGraphics;
  g[name] = value === 'default' ? profile.defaults[name] : value;
  if (g.console === 'series-s' && g.upscaler_mode === 'native') g.upscaler_mode = 'quality';
  if (g.upscaler === 'off') g.frame_generation = 'off';
  if ((g.frame_generator === 'fsr' || g.frame_generator === 'xess') && ['3x','4x'].includes(g.frame_generation))
    g.frame_generation = '2x';
  renderGraphics();
}

function renderGraphics() {
  const profile = state.profiles[state.active];
  const canEdit = profile?.managed && profile.ready;
  const warn = $('graphicsWarning');
  warn.hidden = canEdit;
  $('graphicsForm').hidden = !canEdit;
  if (!canEdit) {
    warn.querySelector('span').textContent = profile?.error || 'Выбери папку игры.';
    return;
  }
  const g = editingGraphics || profile.options;
  tuning.sync(profile,g);
  const form = $('graphicsForm');
  for (const button of all('[data-console]')) {
    button.disabled = state.running;
    button.setAttribute('aria-pressed', String(button.dataset.console === g.console));
  }
  for (const field of form.querySelectorAll('select')) {
    const current = g[field.name];
    field.value = current;
    if (field.selectedIndex < 0) field.value = 'default';
    field.disabled = state.running || (field.name.startsWith('prime_') && !profile.camera) ||
      (field.name==='weather_fix' && !profile.camera && state.active===7) ||
      (g.upscaler === 'off' && ['upscaler_mode','frame_generator','frame_generation'].includes(field.name));
    for (const option of field.options) {
      if (option.value === 'default') {
        option.hidden = false;
        const base=profile.defaults[field.name];
        const name=[...field.options].find(it=>it.value===base&&it.value!=='default')?.textContent;
        option.textContent=name?'Project IV · '+name:'Из игры';
      }
      if (field.name === 'upscaler_mode' && option.value === 'native') {
        option.textContent = g.upscaler === 'dlss' ? 'DLAA' : 'Нативное';
        option.disabled = g.console === 'series-s';
      }
      if (field.name === 'frame_generation' && ['3x', '4x'].includes(option.value))
        option.disabled = g.frame_generator === 'fsr' || g.frame_generator === 'xess';
    }
  }
  const touched = Object.keys(g).some(key => g[key] !== profile.options[key]);
  $('applyGraphics').disabled = !touched || state.running;
  $('resetGraphics').disabled = state.running;
  $('graphicsNote').textContent = state.running ? 'Игра запущена' :
    touched ? 'Есть изменения' : 'Параметры для ' + profile.name;
}

function setupProfiles() {
  createOptions('displayFields', displayOptions);
  createOptions('renderFields', renderOptions);
  tuning.init();
  $('profilePicker').onclick = () => navigate('builds');
  $('chooseTitle').onclick = () => send('pickWork');
  $('achievements').onclick = () => send('achievements');
  $('captureMouse').onchange = () => prefs({capture:$('captureMouse').checked});
  $('playProfile').onclick = playBuild;
  for (const button of all('[data-open]'))
    button.onclick = () => send('openProfileFile', {item:button.dataset.open});
  for (const button of all('[data-console]'))
    button.onclick = () => updateGraphics('console', button.dataset.console);
  $('graphicsForm').onsubmit = event => {
    event.preventDefault();
    if (!editingGraphics || state.running) return;
    send('graphics', {index:state.active, options:editingGraphics});
    editingGraphics = null;
  };
  $('resetGraphics').onclick = () => {
    editingGraphics = null;
    send('resetGraphics', {index:state.active});
  };
}
