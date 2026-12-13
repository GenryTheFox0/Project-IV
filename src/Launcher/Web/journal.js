'use strict';

const journal = (() => {
  const rows = [];
  let cursor = 0;
  let timer = 0;
  const output = document.getElementById('consoleOutput');
  const search = document.getElementById('consoleQuery');
  const filter = document.getElementById('consoleFilter');
  const follow = document.getElementById('consoleFollow');

  function render() {
    const query = search.value.toLowerCase().trim();
    const kind = {errors: 'error', warnings: 'warn'}[filter.value];
    const visible = rows.filter(row => (!kind || row.kind === kind) &&
      (!query || row.text.toLowerCase().includes(query)));
    const previousPosition = output.scrollTop;
    const fragment = document.createDocumentFragment();
    for (const row of visible) {
      const item = document.createElement('div');
      item.className = 'log-' + row.kind;
      const time = document.createElement('time');
      time.textContent = row.time;
      const message = document.createElement('span');
      message.textContent = row.text;
      item.append(time, message);
      fragment.append(item);
    }
    output.replaceChildren(fragment);
    if (!visible.length) output.textContent = rows.length ? 'Совпадений нет' : 'Ждём новых событий…';
    output.scrollTop = follow.checked ? output.scrollHeight : previousPosition;
    document.getElementById('consoleInfo').textContent = 'Показано ' + visible.length + ' из ' + rows.length;
    document.getElementById('consoleCopy').disabled = visible.length === 0;
  }

  function fetchLines() {
    if (!document.hidden && !minimized) send('console', {after:cursor});
  }

  search.oninput = filter.onchange = follow.onchange = render;
  output.addEventListener('wheel', event => { if (event.deltaY < 0) follow.checked = false; });
  document.getElementById('consoleClear').onclick = () => {
    rows.length = 0;
    render();
  };
  document.getElementById('consoleCopy').onclick = () => {
    const text = [...output.children].map(row => row.firstChild.textContent + '  ' + row.lastChild.textContent);
    send('copyConsole', {text:text.join('\r\n')});
  };

  return {
    toggle(active) {
      clearInterval(timer);
      if (active) {
        render();
        fetchLines();
        timer = setInterval(fetchLines, 650);
      }
    },
    receive(message) {
      if (message.cursor <= cursor) return;
      rows.push(...message.lines);
      if (rows.length > 600) rows.splice(0,rows.length-600);
      cursor = message.cursor;
      if (page === 'console') render();
    }
  };
})();
