'use strict';
const tuning=(()=>{
  const yn={on:'Вкл.',off:'Выкл.'};
  const items=s=>Object.fromEntries(s.split(' ').map(n=>[n,n]));
  const density=items('0% 10% 25% 40% 50% 65% 75% 85% 100% 125% 150%');
  const groups={
    camera:[
      ['prime_view','Камера в транспорте',{follow:'Как пешком · V',exterior:'Снаружи',interior:'Из салона'},'При выходе из машины возвращается выбранный пеший вид. Для катсцен приоритет у игры.'],
      ['prime_fov','Ширина обзора',{'0.9':'Уже · 90%',1:'Как в игре','1.05':'105%','1.1':'110%','1.15':'115%','1.2':'120%','1.25':'125%','1.3':'130%'},'Общий множитель поля зрения. При 110% ширина обзора увеличивается на 10%.'],
      ['first_person','Начать от первого лица',yn,'При выборе «Из игры» можно менять вид на ходу. Нажми V для смены вида.'],
    ],
    effects:[
      ['hdr','Яркие участки и глубокие тени',yn,'HDR имеет смысл на совместимом экране с HDR в Windows.'],
      ['ray_reconstruction','Убрать шум в отражениях',yn,'Нужны DLSS и компонент Ray Reconstruction.'],
      ['upscaler_sharpening','Резкость',{off:'Выкл.',...items('0.1 0.2 0.3 0.4 0.5 0.6 0.7 0.8 0.9 1')},'Усиливает мелкие детали. При избытке появятся контуры.'],
      ['upscaler_sharpener','Фильтр резкости',{rcas:'RCAS',cas:'CAS'},'Два способа подчеркнуть детали после масштабирования.'],
      ['depth_of_field','Размытие фона',yn,'Имитирует фокус объектива в сценах с глубиной резкости.'],
      ['heat_haze','Дрожание воздуха',yn,'Марево над нагретой дорогой.'],
      ['vignette','Затемнение по краям',yn,'Уменьшает яркость по углам кадра.'],
      ['aim_vignette','Затемнение в движении',yn,'Эффект при быстром движении и прицеливании.'],
      ['dark_edges','Тёмная рамка',yn,'Дополнительный градиент у границ экрана.'],
      ['weather_fix','Смена погоды',{prime:'Авто · Project IV',on:'Вкл.',off:'Выкл.'},'Исправляет зависший прогноз после миссий и загрузки. Авто включает исправление в Project IV. После изменения перезапусти игру.'],
      ['ultrawide','Широкий монитор',yn,'Для экранов 21:9 и 32:9. На обычном 16:9 оставь выключенным.'],
      ['dlss_preset','Модель DLSS',items('M L K J E D C B A'),'Если картинка устраивает, оставь выбор игре.']
    ],
    hardware:[
      ['crowd_density','Люди на улицах',density,'Меньше прохожих может облегчить работу процессора.'],
      ['traffic_density','Машины на дорогах',density,'Сокращает поток машин в загруженных местах.'],
      ['draw_scale','Видимость вдаль',items('20% 30% 40% 50% 60% 70% 80% 90% 100% 125% 150%'),'Ниже — меньше объектов вдали, заметнее их появление.'],
      ['rt','Трассировка лучей',{hardware:'На видеокарте',off:'Выкл.'},'Влияет на отражения и свет. Сравни в одном месте.'],
      ['subrender_workers','Потоки рендера',items('5 6 7 8'),'Сколько потоков процессора готовят изображение.'],
      ['vsync','Вертикальная синхронизация',yn,'Согласует показ кадров с монитором. Может увеличить задержку.'],
      ['no_tearing','Запретить разрывы',yn,'Отключает разрешение на разрывы кадров в оконном режиме.'],
      ['async_compute','Параллельная работа GPU',yn,'Позволяет карте выполнять несколько задач одновременно.'],
      ['lazy_pipelines','Отложить компиляцию',yn,'Быстрее в меню, возможны паузы при первом появлении эффектов.'],
      ['hide_pipeline_banner','Скрыть полосу компиляции',yn,'Подготовка продолжится в обычном режиме.'],
      ['mip_bias','Детализация вдали',items('-1 -0.5 0 0.5 1'),'Отрицательное значение делает поверхности резче и может усилить рябь.'],
      ['cardBudget','Лимит видеопамяти',items('4096 5120 6144 6656 7168 8192 10240 12288'),'В МиБ. Оставь место для рабочего стола и других программ.'],
      ['streamBudget','Память под текстуры',items('1024 1536 2048 3072 4096 5120 6144'),'В МиБ. Слишком мало — дольше видны размытые поверхности.'],
      ['kept_mips_mb','Запас деталей текстур',items('256 512 1024 2048'),'В МиБ. Больший запас требует больше памяти.'],
      ['dstorage_cache_gb','Кэш загрузки на диске',items('1 2 4 8 16 32'),'В ГиБ. Этот предел относится только к DirectStorage.']
    ],
    extras:[
      ['game_language','Язык игры',{auto:'Авто','ru-RU':'Русский','en-US':'English','fr-FR':'Français','de-DE':'Deutsch','it-IT':'Italiano','es-ES':'Español','es-MX':'Español MX','pt-BR':'Português BR','pt-PT':'Português','pl-PL':'Polski','ko-KR':'한국어','zh-CN':'简体中文','zh-TW':'繁體中文'},'Язык текста при следующем запуске.'],
      ['ds_triggers','Курки DualSense',yn,'Сопротивление адаптивных курков.'],
      ['ds_trigger_strength','Сила сопротивления',{strong:'Сильная',medium:'Средняя',weak:'Слабая',off:'Выкл.'},'Настрой усилие нажатия под себя.'],
      ['ds_haptics','Вибрация DualSense',yn,'Для детальной отдачи подключи геймпад через USB.'],
      ['ds_lightbar','Подсветка DualSense',{dynamic:'По игре',off:'Выкл.',blue:'Синяя',red:'Красная',amber:'Янтарная',magenta:'Розовая',white:'Белая'},'Цвет световой полосы на геймпаде.']
    ]
  };
  const hints={
    resolution:'Размер картинки на экране',display_mode:'Без рамки — на весь экран',frame_rate:'Реальные кадры до генерации',perfOverlay:'Показывать показатели поверх игры',skipIntro:'Только заставки самой игры',
    upscaler:'DLSS или другой способ увеличить картинку',upscaler_mode:'DLAA рисует сцену в полном размере',frame_generator:'Кто добавляет промежуточные кадры',frame_generation:'Плавнее на вид. Отклик зависит от исходного FPS',reflex:'Снижает задержку управления',texture_detail:'Если не хватает памяти, снизь на один уровень'
  };
  function show(k) {
    for(const b of all('[data-options]'))b.setAttribute('aria-pressed',String(b.dataset.options===k));
    $('graphicsForm').querySelector('.grid').hidden=k!=='basic';
    $('otherFields').hidden=k==='basic';
    $('cameraHint').hidden=k!=='camera';
    for(const n of $('otherFields').children)n.hidden=n.id!==k+'Group';
  }
  function init(){
    for(const [k,fields] of Object.entries(groups)){
      const box=document.createElement('div');box.id=k+'Group';$('otherFields').append(box);createOptions(box.id,fields);
      for(const f of fields)hints[f[0]]=f[3];
    }
    for(const s of $('graphicsForm').querySelectorAll('select')){
      const label=s.parentNode,cap=document.createElement('span'),more=document.createElement('small');
      cap.textContent=label.firstChild.textContent;more.textContent=hints[s.name];cap.append(more);label.firstChild.replaceWith(cap);
    }
    for(const b of all('[data-options]'))b.onclick=()=>show(b.dataset.options);
    show('basic');
    for(const b of all('[data-mode]'))b.onclick=()=>{
      const option=b.dataset.mode;
      const p=state.profiles[state.active];
      editingGraphics=option==='keep'?null:{...p.options,console:option==='smooth'?'series-s':'series-x',upscaler:'dlss',resolution:'1920x1080',upscaler_mode:option==='smooth'?'quality':'native'};
      renderGraphics();
    };
  }
  function sync(p,g){
    $('cameraHint').textContent=p.camera?'Project IV Runtime  ·  V меняет вид пешком. В режиме «Как пешком» она работает и в машине.':'Для выбора ширины обзора и вида из салона включи Project IV Runtime в разделе «Управление».';
    for(const b of all('[data-mode]')){
      b.disabled=state.running;
      b.setAttribute('aria-pressed',String(b.dataset.mode==='keep'?!editingGraphics:
        !!editingGraphics&&g.upscaler==='dlss'&&g.resolution==='1920x1080'&&(b.dataset.mode==='smooth'?g.console==='series-s'&&g.upscaler_mode==='quality':g.console==='series-x'&&g.upscaler_mode==='native')));
    }
    $('preview').textContent=graphicsSummary({...p,options:g})+'   ·   '+(g.frame_generation==='off'?'Без генерации кадров':'Реальный FPS смотри в F9');
  }
  return {init,sync};
})();
