import { useEffect, useState, type CSSProperties } from "react";
import { invoke } from "@tauri-apps/api/core";
import { getCurrentWindow } from "@tauri-apps/api/window";
import { NorbannerSettings } from "./NorbannerSettings";
import "./slipi-shell.css";
import { addCrosshairLayer, crosshairLayers, CrosshairParts, editCrosshairLayer, removeCrosshairLayer, type CrosshairDesign } from "./crosshair-render";

type TabId = "home" | "games" | "crosshair" | "clips" | "personalization" | "settings";
type Language = "ru" | "en";
const tabIds: TabId[] = ["home", "games", "crosshair", "clips", "personalization", "settings"];
const ui = {
  ru: {
    tabs: { home: "Главная", games: "Игры", crosshair: "Прицел", clips: "Клипы", personalization: "Персонализация", settings: "Настройки" },
    gameCenter: "ИГРОВОЙ ЦЕНТР", homeLead: "Игры, клипы и управление системой в одном месте.", connected: "Система подключена", waiting: "Ожидание данных",
    cpu: "Загрузка процессора", ram: "Использование памяти", disk: "Системный диск", uptime: "Время работы", usedOf: "занято из", sinceBoot: "С момента запуска Windows", gpuShort: "Видеокарта", pingShort: "Пинг", widgetSize: "Размер текста", widgetOpacity: "Непрозрачность", widgetPosition: "Положение", topLeft: "Сверху слева", topCenter: "Сверху по центру", topRight: "Сверху справа", bottomLeft: "Снизу слева", bottomCenter: "Снизу по центру", bottomRight: "Снизу справа",
    quick: "БЫСТРЫЙ ДОСТУП", continue: "Открыть раздел", moduleState: "СОСТОЯНИЕ МОДУЛЕЙ", performance: "Система", cpuHistory: "CPU · замеров", telemetry: "Интерфейс и системная телеметрия", norbanner: "Настройки персонализации Norbanner", notMigrated: "Перенос Rust-модуля ещё не выполнен", poll: "Частота обновления: раз в", whileHome: "секунды, только на главной.",
    app: "ПРИЛОЖЕНИЕ", settingsTitle: "Настройки SLIPI", settingsLead: "Язык интерфейса и частота системных замеров.", refresh: "Частота обновления главной", refreshHint: "Пауза между системными замерами", second: "секунда", seconds: "секунды", storage: "Параметр хранится локально. Системные замеры выполняются только на главной.",
    modules: "Состояние модулей", pendingText: "Автовыбор профилей, прицел, FPS-виджет и мгновенный повтор подключены. PresentMon нужен для показаний FPS.", session: "ТЕКУЩАЯ ИГРОВАЯ СЕССИЯ", noGame: "Поддерживаемая игра не запущена", activeGame: "Активный профиль:",
    gamesLead: "Локальные профили игр и список работающих процессов.", addGame: "Добавить профиль", process: "Имя процесса без .exe", gameTitle: "Название игры", runningNow: "Сейчас запущены", gamesRefresh: "Обновить список", noRunning: "Подходящие процессы не найдены", save: "Сохранить", remove: "Удалить", profileSaved: "Профиль сохранён", profileDeleted: "Профиль удалён", profileError: "Ошибка профиля:", enabled: "Включено", crosshairFlag: "Прицел", widgetFlag: "Виджет FPS", replayFlag: "Мгновенный повтор", performanceFlag: "Высокая производительность", processHint: "Автоматически применяются прицел, мгновенный повтор и план высокой производительности. FPS-виджету нужен PresentMon.exe.", widgetOn: "Виджет включён", widgetOff: "Включить виджет FPS", widgetHint: "Показывает FPS активной игры и параметры CPU/GPU/ОЗУ/пинга.", widgetSaved: "Параметры виджета сохранены.", importProfiles: "Импорт JSON", exportProfiles: "Экспорт JSON", profileHistory: "История изменений", profilesImported: "Импорт профилей завершён.",
    crosshairLead: "Каталог прицелов, редактор и локальная библиотека.", designName: "Название", color: "Цвет", size: "Размер", thickness: "Толщина", gap: "Зазор", dot: "Центральная точка", pixelDraw: "Пиксельный редактор · нажмите ячейки, чтобы рисовать", newDesign: "Новый прицел", saveDesign: "Сохранить прицел", deleteDesign: "Удалить", savedDesigns: "Сохранённые прицелы", crosshairSaved: "Прицел сохранён", crosshairError: "Ошибка прицела:", preview: "Предпросмотр", overlayOn: "Показать поверх игр", overlayOff: "Убрать прицел с экрана", overlayStatus: "Системный оверлей прицела", favorite: "Избранное", crosshairCatalog: "Каталог · 125 шаблонов", allCategories: "Все категории", categoryCross: "Перекрестия", categoryCircle: "Круги", categoryDot: "Точки", categoryArrows: "Стрелки", categoryCrossDot: "Перекрестие с точкой", categoryT: "T-образные", categorySegments: "Сегменты", categoryBrackets: "Скобки", categoryChevron: "Шевроны", layersTitle: "Слои прицела", addLayer: "Добавить слой", removeLayer: "Удалить слой", layerType: "Тип слоя", layerVisible: "Видимый", layerLocked: "Заблокирован", layerVariant: "Вариант", layerCount: "Количество", layerSegments: "Сегменты", layerLength: "Длина", layerRadius: "Радиус", layerRounding: "Скругление", layerSpacing: "Интервал", layerRotation: "Поворот", layerAngle: "Угол", layerX: "Смещение X", layerY: "Смещение Y", layerScale: "Масштаб", outlineWidth: "Толщина обводки", layerOpacity: "Непрозрачность", layerPoints: "Точки фигуры", outlineColor: "Цвет обводки", lineStyle: "Стиль линии", fillBlur: "Размытие заливки", outlineOpacity: "Непрозрачность обводки", outlineBlur: "Размытие обводки",
    clipsLead: "Запись экрана через FFmpeg и управление локальной библиотекой MP4.", startRecord: "Начать запись", stopRecord: "Остановить запись", recording: "Идёт запись", notRecording: "Запись остановлена", clipFiles: "Файлы клипов", clipsRefresh: "Обновить список", open: "Открыть", deleteClip: "Удалить", noClips: "В этой папке пока нет MP4 клипов.", ffmpegHint: "Для записи нужен FFmpeg в PATH или ffmpeg.exe рядом с приложением.", clipError: "Ошибка записи:", confirmDelete: "Удалить этот клип без возможности восстановления?", clipFolder: "Папка: Видео / SLIPI CONTROL", clipOpened: "Открываю клип в видеоплеере Windows.", fps: "Кадров в секунду", bitrate: "Битрейт видео", quality: "Качество записи", clipsSettingsSaved: "Параметры записи сохранены.", replay: "Мгновенный повтор", replayLength: "Длительность повтора", replayStart: "Включить буфер повтора", replayStop: "Выключить буфер повтора", saveReplay: "Сохранить последние секунды", replayReady: "Повтор сохранён", replayVideoOnly: "Системный звук захватывается через WASAPI с устройства вывода Windows по умолчанию. Микрофон можно выбрать отдельно.", systemAudioDefault: "Системный звук: WASAPI loopback устройства вывода Windows по умолчанию.", systemAudio: "Системный звук", microphoneAudio: "Микрофон", audioDevice: "Устройство микрофона", defaultAudio: "Автовыбор устройства", audioUnavailable: "DirectShow не обнаружил микрофон. Системный звук использует WASAPI.", sec: "сек.", clipSearch: "Поиск клипов", clipSort: "Сортировка", sortNewest: "Сначала новые", sortName: "По имени", sortSize: "По размеру", renameClip: "Переименовать", showFolder: "Открыть папку", chooseFolder: "Выбрать папку",
    migrationKicker: "МОДУЛЬ В ПРОЦЕССЕ ПЕРЕНОСА", migrationBody: "Исходный код старого модуля сохранён для переноса. Управление его функциями в этой Rust-версии пока не подключено.",
    language: "Язык интерфейса", langShort: "RU / EN", engineConfirm: "Запустить оболочку Norbanner? В зависимости от настроек она может заменить панель задач Windows и изменить рабочий стол.", engineSent: "Команда запуска отправлена.", engineFailed: "Не удалось запустить оболочку:", engineTitle: "СИСТЕМНЫЙ ДВИЖОК", engineBody: "Оболочка рабочего стола запускается отдельно и только по вашему действию.", engineHint: "Параметры Norbanner ниже можно менять без запуска оболочки; изменения применятся при её запуске.", launch: "Запустить оболочку", minimize: "Свернуть", close: "Закрыть",
  },
  en: {
    tabs: { home: "Home", games: "Games", crosshair: "Crosshair", clips: "Clips", personalization: "Personalization", settings: "Settings" },
    gameCenter: "GAMING CENTER", homeLead: "Games, clips, and system controls in one place.", connected: "System connected", waiting: "Waiting for data",
    cpu: "Processor load", ram: "Memory usage", disk: "System drive", uptime: "Uptime", usedOf: "used of", sinceBoot: "Since Windows started", gpuShort: "GPU", pingShort: "Ping", widgetSize: "Text size", widgetOpacity: "Opacity", widgetPosition: "Position", topLeft: "Top left", topCenter: "Top center", topRight: "Top right", bottomLeft: "Bottom left", bottomCenter: "Bottom center", bottomRight: "Bottom right",
    quick: "QUICK ACCESS", continue: "Open section", moduleState: "MODULE STATUS", performance: "System", cpuHistory: "CPU · samples", telemetry: "Interface and system telemetry", norbanner: "Norbanner personalization settings", notMigrated: "Rust module migration is not complete", poll: "Refresh interval:", whileHome: "seconds, while Home is open.",
    app: "APPLICATION", settingsTitle: "SLIPI settings", settingsLead: "Interface language and system sampling interval.", refresh: "Home refresh interval", refreshHint: "Pause between system samples", second: "second", seconds: "seconds", storage: "This setting is stored locally. System sampling runs only on Home.",
    modules: "Module status", pendingText: "Automatic profiles, crosshair, FPS widget, and instant replay are connected. PresentMon is required for FPS samples.", session: "CURRENT GAME SESSION", noGame: "No supported game is running", activeGame: "Active profile:",
    gamesLead: "Local game profiles and currently running processes.", addGame: "Add profile", process: "Process name without .exe", gameTitle: "Game title", runningNow: "Running now", gamesRefresh: "Refresh list", noRunning: "No matching processes found", save: "Save", remove: "Delete", profileSaved: "Profile saved", profileDeleted: "Profile deleted", profileError: "Profile error:", enabled: "Enabled", crosshairFlag: "Crosshair", widgetFlag: "FPS widget", replayFlag: "Instant replay", performanceFlag: "High performance", processHint: "Crosshair, instant replay, and the high-performance power plan are applied automatically. PresentMon.exe is required for FPS samples.", widgetOn: "Widget is on", widgetOff: "Enable FPS widget", widgetHint: "Shows FPS and selected CPU/GPU/RAM/ping indicators.", widgetSaved: "Widget settings saved.", importProfiles: "Import JSON", exportProfiles: "Export JSON", profileHistory: "Change history", profilesImported: "Profile import complete.",
    crosshairLead: "Crosshair catalog, editor and local library.", designName: "Name", color: "Color", size: "Size", thickness: "Thickness", gap: "Gap", dot: "Center dot", pixelDraw: "Pixel editor · click cells to draw", newDesign: "New crosshair", saveDesign: "Save crosshair", deleteDesign: "Delete", savedDesigns: "Saved crosshairs", crosshairSaved: "Crosshair saved", crosshairError: "Crosshair error:", preview: "Preview", overlayOn: "Show over games", overlayOff: "Hide system crosshair", overlayStatus: "System crosshair overlay", favorite: "Favorite", crosshairCatalog: "Catalog · 125 presets", allCategories: "All categories", categoryCross: "Cross", categoryCircle: "Circle", categoryDot: "Dot", categoryArrows: "Arrows", categoryCrossDot: "Cross-Dot", categoryT: "T-Shape", categorySegments: "Segments", categoryBrackets: "Brackets", categoryChevron: "Chevrons", layersTitle: "Crosshair layers", addLayer: "Add layer", removeLayer: "Remove layer", layerType: "Layer type", layerVisible: "Visible", layerLocked: "Locked", layerVariant: "Variant", layerCount: "Count", layerSegments: "Segments", layerLength: "Length", layerRadius: "Radius", layerRounding: "Rounding", layerSpacing: "Spacing", layerRotation: "Rotation", layerAngle: "Angle", layerX: "Offset X", layerY: "Offset Y", layerScale: "Scale", outlineWidth: "Outline width", layerOpacity: "Opacity", layerPoints: "Shape points", outlineColor: "Outline color", lineStyle: "Line style", fillBlur: "Fill blur", outlineOpacity: "Outline opacity", outlineBlur: "Outline blur",
    clipsLead: "Screen recording through FFmpeg and a local MP4 library.", startRecord: "Start recording", stopRecord: "Stop recording", recording: "Recording", notRecording: "Recording stopped", clipFiles: "Clip library", clipsRefresh: "Refresh list", open: "Open", deleteClip: "Delete", noClips: "There are no MP4 clips in this folder yet.", ffmpegHint: "Recording needs FFmpeg on PATH or ffmpeg.exe next to the app.", clipError: "Recording error:", confirmDelete: "Permanently delete this clip?", clipFolder: "Folder: Videos / SLIPI CONTROL", clipOpened: "Opening clip in the Windows video player.", fps: "Frames per second", bitrate: "Video bitrate", quality: "Recording quality", clipsSettingsSaved: "Recording settings saved.", replay: "Instant replay", replayLength: "Replay duration", replayStart: "Start replay buffer", replayStop: "Stop replay buffer", saveReplay: "Save recent gameplay", replayReady: "Replay saved", replayVideoOnly: "System audio is captured through WASAPI loopback from the current Windows output. Select a microphone separately if needed.", systemAudioDefault: "System audio: WASAPI loopback from the current Windows default output.", systemAudio: "System audio", microphoneAudio: "Microphone", audioDevice: "Microphone device", defaultAudio: "Auto-select device", audioUnavailable: "DirectShow found no microphone. System audio still uses WASAPI.", sec: "sec", clipSearch: "Search clips", clipSort: "Sort", sortNewest: "Newest first", sortName: "Name", sortSize: "File size", renameClip: "Rename", showFolder: "Open folder", chooseFolder: "Choose folder",
    migrationKicker: "MODULE MIGRATION IN PROGRESS", migrationBody: "The original module source is preserved for migration. Its controls are not yet connected in this Rust version.",
    language: "Interface language", langShort: "EN / RU", engineConfirm: "Start the Norbanner shell? Depending on its settings, it can replace the Windows taskbar and change the desktop.", engineSent: "Launch command sent.", engineFailed: "Could not start the shell:", engineTitle: "DESKTOP ENGINE", engineBody: "The desktop shell runs separately and only when you start it.", engineHint: "Norbanner settings below can be changed without starting the shell; changes apply when it starts.", launch: "Start desktop shell", minimize: "Minimize", close: "Close",
  },
} as const;
type UiText = (typeof ui)[Language];
type GameProfile = { game: string; title: string; exe: string; crosshair: boolean; widget: boolean; replay: boolean; performance: boolean };
type GameProfileChange = { timestampUnix: number; game: string; profile: GameProfile };
type ActiveGameView = { game: string | null; title: string | null };
type ClipItem = { name: string; path: string; bytes: number; modifiedUnix: number };
type ClipSettings = { fps: number; bitrateMbps: number; replaySeconds: number; folder: string };
type ClipAudioSettings = { systemEnabled: boolean; microphoneEnabled: boolean; systemDevice: string; microphoneDevice: string };
function RootIcon({ id }: { id: TabId }) {
  return <svg className="slipi-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    {id === "home" ? <><path d="m3 10 9-7 9 7v10a1 1 0 0 1-1 1h-5v-7H9v7H4a1 1 0 0 1-1-1Z" /></> : null}
    {id === "games" ? <><path d="M7 9h10a4 4 0 0 1 3.8 2.8l1 3.5a2.1 2.1 0 0 1-3.5 2l-2-1.8H7.7l-2 1.8a2.1 2.1 0 0 1-3.5-2l1-3.5A4 4 0 0 1 7 9Z"/><path d="M7 12v4m-2-2h4m6-1h.01M18 15h.01"/></> : null}
    {id === "crosshair" ? <><circle cx="12" cy="12" r="7"/><circle cx="12" cy="12" r="2"/><path d="M12 2v3m0 14v3M2 12h3m14 0h3"/></> : null}
    {id === "clips" ? <><rect x="3" y="4" width="18" height="16" rx="3"/><path d="m10 9 5 3-5 3Z"/></> : null}
    {id === "personalization" ? <><path d="M12 3a9 9 0 1 0 0 18h1.1a2 2 0 0 0 1.3-3.5 1.6 1.6 0 0 1 1.1-2.8H18a3 3 0 0 0 3-3A9 9 0 0 0 12 3Z"/><path d="M7.5 10h.01M11 7h.01M15.5 9h.01"/></> : null}
    {id === "settings" ? <><path d="M12 8.5a3.5 3.5 0 1 0 0 7 3.5 3.5 0 0 0 0-7Z"/><path d="m19.4 15 .1.1 1.2.9-1.2 2.1-1.4-.5a7.8 7.8 0 0 1-1.5.9l-.2 1.5h-2.4l-.4-1.4a7 7 0 0 1-1.7 0l-.9 1.2-2.1-1.2.5-1.4a7.8 7.8 0 0 1-.9-1.5l-1.5-.2v-2.4l1.4-.4a7 7 0 0 1 0-1.7l-1.2-.9 1.2-2.1 1.4.5a7.8 7.8 0 0 1 1.5-.9l.2-1.5h2.4l.4 1.4a7 7 0 0 1 1.7 0l.9-1.2 2.1 1.2-.5 1.4a7.8 7.8 0 0 1 .9 1.5l1.5.2v2.4Z"/></> : null}
  </svg>;
}
type Snapshot = { cpu: number; cpu_available: boolean; memory_used: number; memory_total: number; disk_used: number; disk_total: number; uptime_seconds: number };
const gib = (n: number, language: Language) => `${(n / 1073741824).toFixed(1)} ${language === "ru" ? "ГБ" : "GB"}`;
const pct = (used: number, total: number) => total > 0 ? Math.round(100 * used / total) : 0;

function Metric({ title, value, detail, percent }: { title: string; value: string; detail: string; percent: number }) {
  return <article className="slipi-metric"><div className="slipi-metric-top"><span>{title}</span><b>{value}</b></div><div className="slipi-meter"><i style={{ width: `${Math.min(100, Math.max(0, percent))}%` }} /></div><small>{detail}</small></article>;
}

function PerformanceGraph({ values, label }: { values: number[]; label: string }) {
  const points = values.map((value, index) => `${values.length < 2 ? 0 : index * 100 / (values.length - 1)},${38 - Math.max(0, Math.min(1, value)) * 34}`).join(" ");
  return <svg className="slipi-graph" viewBox="0 0 100 40" preserveAspectRatio="none" role="img" aria-label={label}>
    <path d="M0 39H100" stroke="#302c40" strokeWidth=".5" />
    {values.length > 1 ? <polyline points={points} fill="none" stroke="#ac82ff" strokeWidth="1.6" vectorEffect="non-scaling-stroke" /> : null}
  </svg>;
}

function Home({ onNavigate, refreshMs, t, activeGame, language }: { onNavigate: (tab: TabId) => void; refreshMs: number; t: UiText; activeGame: ActiveGameView | null; language: Language }) {
  const [snapshot, setSnapshot] = useState<Snapshot | null>(null);
  const [cpuHistory, setCpuHistory] = useState<number[]>([]);
  useEffect(() => {
    let live = true;
    let timer: ReturnType<typeof setTimeout>;
    const sample = async () => {
      try {
        const next = await invoke<Snapshot>("system_snapshot");
        if (live) { setSnapshot(next); setCpuHistory((current) => [...current.slice(-47), next.cpu_available ? next.cpu : 0]); }
      } catch { if (live) setSnapshot(null); }
      if (live) timer = setTimeout(sample, refreshMs);
    };
    void sample();
    return () => { live = false; clearTimeout(timer); };
  }, [refreshMs]);
  const ram = snapshot ? pct(snapshot.memory_used, snapshot.memory_total) : 0;
  const disk = snapshot ? pct(snapshot.disk_used, snapshot.disk_total) : 0;
  const uptime = snapshot ? language === "ru" ? `${Math.floor(snapshot.uptime_seconds / 86400)} д ${Math.floor(snapshot.uptime_seconds / 3600) % 24} ч` : `${Math.floor(snapshot.uptime_seconds / 86400)} d ${Math.floor(snapshot.uptime_seconds / 3600) % 24} h` : "—";
  return <div className="slipi-page">
    <header className="slipi-welcome"><div><span className="slipi-kicker">{t.gameCenter}</span><h1>SLIPI CONTROL</h1><p>{t.homeLead}</p></div><span className="slipi-live"><i />{snapshot ? t.connected : t.waiting}</span></header>
    <section className="slipi-panel slipi-session"><span className="slipi-kicker">{t.session}</span><strong>{activeGame?.title || activeGame?.game || t.noGame}</strong>{activeGame?.game ? <small>{t.activeGame} {activeGame.game}.exe</small> : null}</section>
    <div className="slipi-metrics">
      <Metric title="CPU" value={snapshot?.cpu_available ? `${Math.round(snapshot.cpu * 100)}%` : "—"} detail={t.cpu} percent={snapshot?.cpu ? snapshot.cpu * 100 : 0} />
      <Metric title="RAM" value={snapshot ? `${ram}%` : "—"} detail={snapshot ? `${gib(snapshot.memory_used, language)} ${t.usedOf} ${gib(snapshot.memory_total, language)}` : t.waiting} percent={ram} />
      <Metric title={t.disk} value={snapshot ? `${disk}%` : "—"} detail={snapshot ? `${gib(snapshot.disk_used, language)} ${t.usedOf} ${gib(snapshot.disk_total, language)}` : t.waiting} percent={disk} />
      <Metric title={t.uptime} value={uptime} detail={t.sinceBoot} percent={0} />
    </div>
    <div className="slipi-home-grid"><section className="slipi-panel"><span className="slipi-kicker">{t.quick}</span><h2>{t.continue}</h2><div className="slipi-actions">{tabIds.slice(1, 5).map((id) => <button key={id} onClick={() => onNavigate(id)}><RootIcon id={id} />{t.tabs[id]}<b>›</b></button>)}</div></section><section className="slipi-panel"><span className="slipi-kicker">{t.moduleState}</span><h2>{t.performance}</h2><div className="slipi-graph-row"><span>{t.cpuHistory} {cpuHistory.length}</span><b>{snapshot?.cpu_available ? `${Math.round(snapshot.cpu * 100)}%` : "—"}</b></div><PerformanceGraph values={cpuHistory} label={t.cpuHistory} /><div className="slipi-status"><i className="ok" />{t.telemetry}</div><div className="slipi-status"><i className="pending" />{t.notMigrated}</div><div className="slipi-status"><i className="ok" />{t.norbanner}</div><p className="slipi-footnote">{t.poll} {refreshMs / 1000} {t.whileHome}</p></section></div>
  </div>;
}

function SettingsPage({ refresh, onRefresh, t, language, onLanguage }: { refresh: number; onRefresh: (value: number) => void; t: UiText; language: Language; onLanguage: (value: Language) => void }) {
  return <div className="slipi-page"><header className="slipi-page-head"><span className="slipi-kicker">{t.app}</span><h1>{t.settingsTitle}</h1><p>{t.settingsLead}</p></header><section className="slipi-panel"><h2>{t.language}</h2><label className="slipi-setting"><span><b>{t.language}</b><small>{t.langShort}</small></span><select value={language} onChange={(e) => onLanguage(e.target.value as Language)}><option value="ru">Русский</option><option value="en">English</option></select></label></section><section className="slipi-panel"><h2>{t.performance}</h2><label className="slipi-setting"><span><b>{t.refresh}</b><small>{t.refreshHint}</small></span><select value={refresh} onChange={(e) => onRefresh(Number(e.target.value))}><option value={1000}>1 {t.second}</option><option value={2500}>2.5 {t.seconds}</option><option value={5000}>5 {t.seconds}</option><option value={10000}>10 {t.seconds}</option></select></label><p className="slipi-footnote">{t.storage}</p></section><section className="slipi-panel"><h2>{t.modules}</h2><p>{t.pendingText}</p></section></div>;
}

function GamesPage({ t }: { t: UiText }) {
  const [profiles, setProfiles] = useState<GameProfile[]>([]);
  const [history, setHistory] = useState<GameProfileChange[]>([]);
  const [running, setRunning] = useState<string[]>([]);
  const [game, setGame] = useState("");
  const [title, setTitle] = useState("");
  const [message, setMessage] = useState("");
  const [fpsWidget, setFpsWidget] = useState(false);
  const [fpsSettings, setFpsSettings] = useState<FpsWidgetSettings>({ cpu: true, gpu: true, ram: true, ping: true, size: 12, alpha: 150, position: 0 });
  const reload = async () => {
    try { setProfiles(await invoke<GameProfile[]>("games_list")); setRunning(await invoke<string[]>("games_running")); setHistory(await invoke<GameProfileChange[]>("games_history")); }
    catch (error) { setMessage(`${t.profileError} ${String(error)}`); }
  };
  useEffect(() => { void reload(); const timer = setInterval(() => { void invoke<string[]>("games_running").then(setRunning).catch(() => {}); }, 5000); return () => clearInterval(timer); }, []);
  useEffect(() => { void invoke<boolean>("fps_overlay_is_enabled").then(setFpsWidget).catch(() => {}); void invoke<FpsWidgetSettings>("fps_widget_settings").then(setFpsSettings).catch(() => {}); }, []);
  const save = async (profile: GameProfile) => {
    try { setProfiles(await invoke<GameProfile[]>("games_save", { profile })); setHistory(await invoke<GameProfileChange[]>("games_history")); setMessage(t.profileSaved); setGame(""); setTitle(""); }
    catch (error) { setMessage(`${t.profileError} ${String(error)}`); }
  };
  const remove = async (name: string) => {
    try { setProfiles(await invoke<GameProfile[]>("games_delete", { game: name })); setMessage(t.profileDeleted); }
    catch (error) { setMessage(`${t.profileError} ${String(error)}`); }
  };
  const exportProfiles = async () => {
    try {
      const contents = await invoke<string>("games_export");
      const url = URL.createObjectURL(new Blob([contents], { type: "application/json" }));
      const anchor = document.createElement("a"); anchor.href = url; anchor.download = "slipi-game-profiles.json"; anchor.click(); URL.revokeObjectURL(url);
    } catch (error) { setMessage(`${t.profileError} ${String(error)}`); }
  };
  const importProfiles = async (file?: File) => {
    if (!file) return;
    try { setProfiles(await invoke<GameProfile[]>("games_import", { contents: await file.text() })); setHistory(await invoke<GameProfileChange[]>("games_history")); setMessage(t.profilesImported); }
    catch (error) { setMessage(`${t.profileError} ${String(error)}`); }
  };
  const setFlag = (profile: GameProfile, key: "crosshair" | "widget" | "replay" | "performance") => void save({ ...profile, [key]: !profile[key] });
  const toggleFpsWidget = async () => { try { const next = !fpsWidget; await invoke("fps_overlay_set", { enabled: next }); setFpsWidget(next); } catch (error) { setMessage(`${t.profileError} ${String(error)}`); } };
  const updateFpsSettings = (changed: Partial<FpsWidgetSettings>) => setFpsSettings((current) => ({ ...current, ...changed }));
  const saveFpsSettings = async () => {
    try { setFpsSettings(await invoke<FpsWidgetSettings>("fps_widget_settings_save", { settings: fpsSettings })); if (fpsWidget) { await invoke("fps_overlay_set", { enabled: false }); await invoke("fps_overlay_set", { enabled: true }); } setMessage(t.widgetSaved); }
    catch (error) { setMessage(`${t.profileError} ${String(error)}`); }
  };
  const blank = (name = game.trim(), label = title.trim() || name): GameProfile => ({ game: name, title: label, exe: "", crosshair: false, widget: false, replay: false, performance: false });
  return <div className="slipi-page"><header className="slipi-page-head"><span className="slipi-kicker">SLIPI CONTROL</span><h1>{t.tabs.games}</h1><p>{t.gamesLead}</p></header>
    <section className="slipi-panel"><header className="slipi-section-head"><h2>{t.addGame}</h2><div className="slipi-card-actions"><label className="slipi-secondary slipi-file-button">{t.importProfiles}<input type="file" accept=".json,application/json" onChange={(event) => { void importProfiles(event.target.files?.[0]); event.currentTarget.value = ""; }}/></label><button className="slipi-secondary" onClick={() => void exportProfiles()}>{t.exportProfiles}</button></div></header><div className="slipi-form-grid"><label>{t.process}<input value={game} onChange={(e) => setGame(e.target.value)} placeholder="cs2" /></label><label>{t.gameTitle}<input value={title} onChange={(e) => setTitle(e.target.value)} placeholder="Counter-Strike 2" /></label><button disabled={!game.trim()} onClick={() => void save(blank())}>{t.save}</button></div><p className="slipi-footnote">{t.processHint}</p></section>
    <section className="slipi-panel"><header className="slipi-section-head"><div><h2>{t.widgetFlag}</h2><p>{t.widgetHint}</p></div><button className={fpsWidget ? "slipi-danger" : ""} onClick={() => void toggleFpsWidget()}>{fpsWidget ? t.widgetOn : t.widgetOff}</button></header><div className="slipi-control-grid slipi-fps-settings">{([["cpu",t.cpu],["gpu",t.gpuShort],["ram",t.ram],["ping",t.pingShort]] as const).map(([key,label]) => <label className="slipi-check" key={key}><input type="checkbox" checked={fpsSettings[key]} onChange={(event) => updateFpsSettings({ [key]: event.target.checked } as Partial<FpsWidgetSettings>)}/>{label}</label>)}<label>{t.widgetSize}<input type="range" min="10" max="20" value={fpsSettings.size} onChange={(event) => updateFpsSettings({ size: Number(event.target.value) })}/></label><label>{t.widgetOpacity}<input type="range" min="30" max="255" value={fpsSettings.alpha} onChange={(event) => updateFpsSettings({ alpha: Number(event.target.value) })}/></label><label>{t.widgetPosition}<select value={fpsSettings.position} onChange={(event) => updateFpsSettings({ position: Number(event.target.value) })}>{[t.topLeft,t.topCenter,t.topRight,t.bottomLeft,t.bottomCenter,t.bottomRight].map((label,index) => <option key={index} value={index}>{label}</option>)}</select></label></div><button className="slipi-secondary" onClick={() => void saveFpsSettings()}>{t.save}</button></section>
    <section className="slipi-panel"><header className="slipi-section-head"><h2>{t.runningNow}</h2><button className="slipi-secondary" onClick={() => void reload()}>{t.gamesRefresh}</button></header>{running.length ? <div className="slipi-chip-list">{running.slice(0, 40).map((name) => <button key={name} onClick={() => { setGame(name); setTitle(name); }}>{name}<span>+</span></button>)}</div> : <p>{t.noRunning}</p>}</section>
    <section className="slipi-card-grid">{profiles.map((profile) => <article className="slipi-feature-card" key={profile.game}><span className="slipi-feature-icon"><RootIcon id="games" /></span><h2>{profile.title || profile.game}</h2><small>{profile.game}.exe</small><div className="slipi-game-flags">{([["crosshair",t.crosshairFlag],["widget",t.widgetFlag],["replay",t.replayFlag],["performance",t.performanceFlag]] as const).map(([key,label]) => <button key={key} aria-pressed={profile[key]} className={profile[key] ? "is-enabled" : ""} onClick={() => setFlag(profile,key)}>{label}</button>)}</div><button className="slipi-danger" onClick={() => void remove(profile.game)}>{t.remove}</button></article>)}</section>
    <section className="slipi-panel"><h2>{t.profileHistory}</h2>{history.length ? <div className="slipi-saved-list">{history.slice(-12).reverse().map((entry,index) => <p key={`${entry.timestampUnix}-${index}`}><strong>{entry.profile.title || entry.game}</strong><small>{new Date(entry.timestampUnix * 1000).toLocaleString()}</small></p>)}</div> : <p className="slipi-footnote">—</p>}</section>
    {message ? <p className="slipi-inline-status" role="status">{message}</p> : null}
  </div>;
}

function CrosshairPage({ t }: { t: UiText }) {
  const [designs, setDesigns] = useState<CrosshairDesign[]>([]);
  const [catalog, setCatalog] = useState<CrosshairDesign[]>([]);
  const [catalogCategory, setCatalogCategory] = useState("all");
  const [design, setDesign] = useState<CrosshairDesign>({ id: crypto.randomUUID(), name: "Custom", category: "Cross", kind: "cross", favorite: false, color: "#a979ff", size: 15, thickness: 2, gap: 3, dot: true, pixels: [] });
  const [selectedLayer, setSelectedLayer] = useState(0);
  const [message, setMessage] = useState("");
  const [overlay, setOverlay] = useState(false);
  const reload = async () => { try { const list = await invoke<CrosshairDesign[]>("crosshairs_list"); setDesigns(list); if (list.length && !list.some((item) => item.id === design.id)) setDesign(list[0]); const presets = await invoke<CrosshairDesign[]>("crosshairs_catalog"); setCatalog(presets); } catch (error) { setMessage(`${t.crosshairError} ${String(error)}`); } };
  useEffect(() => { void reload(); void invoke<boolean>("crosshair_overlay_is_enabled").then(setOverlay).catch(() => {}); }, []);
  const togglePixel = (x: number, y: number) => setDesign((current) => { const has = current.pixels.some(([px,py]) => px === x && py === y); return { ...current, pixels: has ? current.pixels.filter(([px,py]) => px !== x || py !== y) : [...current.pixels, [x,y]] }; });
  const save = async () => { try { const clone = !!design.builtIn || (!!design.legacy && !design.id.startsWith("saved-")); const stored = { ...design, id: clone ? `saved-${crypto.randomUUID()}` : design.id, builtIn: false, favorite: clone ? false : design.favorite, legacy: design.legacy }; const next = await invoke<CrosshairDesign[]>("crosshairs_save", { design: stored }); setDesign(stored); localStorage.setItem("slipi.activeCrosshair", JSON.stringify(stored)); setDesigns(next); setMessage(t.crosshairSaved); } catch (error) { setMessage(`${t.crosshairError} ${String(error)}`); } };
  const remove = async (id: string) => { try { const next = await invoke<CrosshairDesign[]>("crosshairs_delete", { id }); setDesigns(next); if (next.length) setDesign(next[0]); else setDesign({ ...design, id: crypto.randomUUID(), name: t.newDesign, pixels: [] }); } catch (error) { setMessage(`${t.crosshairError} ${String(error)}`); } };
  const choose = (item: CrosshairDesign) => { setSelectedLayer(0); setDesign(item); localStorage.setItem("slipi.activeCrosshair", JSON.stringify(item)); };
  const layers = crosshairLayers(design);
  const currentLayer = layers[selectedLayer] || {};
  const updateLayer = (patch: Record<string, unknown>) => setDesign((current) => editCrosshairLayer(current, selectedLayer, patch));
  const addLayer = (type: string) => { setDesign((current) => addCrosshairLayer(current, type)); setSelectedLayer(layers.length); };
  const categoryLabel = (category: string) => ({ Cross: t.categoryCross, Circle: t.categoryCircle, Dot: t.categoryDot, Arrows: t.categoryArrows, "Cross-Dot": t.categoryCrossDot, "T-Shape": t.categoryT, Segments: t.categorySegments, Brackets: t.categoryBrackets, Chevrons: t.categoryChevron }[category] || category);
  const toggleOverlay = async () => { try { const next = !overlay; localStorage.setItem("slipi.activeCrosshair", JSON.stringify(design)); await invoke("crosshair_overlay_set", { enabled: next }); setOverlay(next); } catch (error) { setMessage(`${t.crosshairError} ${String(error)}`); } };
  const n = 15; const cells = Array.from({ length: n*n }, (_, index) => [index % n, Math.floor(index/n)] as [number,number]);
  return <div className="slipi-page"><header className="slipi-page-head"><span className="slipi-kicker">SLIPI CONTROL</span><h1>{t.tabs.crosshair}</h1><p>{t.crosshairLead}</p></header>
    <div className="slipi-crosshair-layout"><section className="slipi-panel"><header className="slipi-section-head"><h2>{t.crosshairCatalog}</h2><select value={catalogCategory} onChange={(event) => setCatalogCategory(event.target.value)}><option value="all">{t.allCategories}</option>{[...new Set(catalog.map((item) => item.category || "Cross"))].map((category) => <option key={category} value={category}>{categoryLabel(category)}</option>)}</select></header><div className="slipi-preset-grid">{catalog.filter((item) => catalogCategory === "all" || item.category === catalogCategory).map((item) => <button key={item.id} className={design.id === item.id ? "is-selected" : ""} onClick={() => choose(item)}><span className="slipi-preset-mark"><CrosshairParts design={item} /></span><b>{item.name}</b><small>{categoryLabel(item.category || "Cross")}</small></button>)}</div></section><section className="slipi-panel"><h2>{t.pixelDraw}</h2><div className="slipi-pixel-grid" role="grid" aria-label={t.pixelDraw}>{cells.map(([x,y]) => <button key={`${x}-${y}`} aria-label={`${x}, ${y}`} className={design.pixels.some(([px,py]) => px === x && py === y) ? "is-painted" : ""} style={{ "--pixel-color": design.color } as CSSProperties} onClick={() => togglePixel(x,y)} />)}</div><p className="slipi-footnote">{t.preview}</p><div className="slipi-crosshair-preview"><CrosshairParts design={design} /></div></section>
      <section className="slipi-panel"><header className="slipi-section-head"><h2>{t.layersTitle}</h2><div className="slipi-card-actions"><select value={selectedLayer} onChange={(event) => setSelectedLayer(Number(event.target.value))}>{layers.map((layer,index)=><option value={index} key={index}>{String(layer.Name || layer.Type || `Layer ${index+1}`)}</option>)}</select><select aria-label={t.addLayer} value="" onChange={(event)=>{if(event.target.value)addLayer(event.target.value);}}><option value="">{t.addLayer}</option>{["Cross","Circle","Dot","Lines","Square","Triangle","Arrows","Brackets","Segments","Chevron","Custom"].map(type=><option key={type} value={type}>{type}</option>)}</select><button className="slipi-danger" disabled={!layers.length} onClick={()=>{setDesign((current)=>removeCrosshairLayer(current,selectedLayer));setSelectedLayer(Math.max(0,selectedLayer-1));}}>{t.removeLayer}</button></div></header>{layers.length ? <><div className="slipi-control-grid"><label>{t.layerType}<select value={String(currentLayer.Type || "Cross")} onChange={(event)=>updateLayer({Type:event.target.value})}>{["Cross","Circle","Dot","Lines","Square","Triangle","Arrows","Brackets","Segments","Chevron","Custom"].map(type=><option key={type}>{type}</option>)}</select></label><label className="slipi-check"><input type="checkbox" checked={currentLayer.Visible !== false} onChange={(event)=>updateLayer({Visible:event.target.checked})}/>{t.layerVisible}</label><label className="slipi-check"><input type="checkbox" checked={currentLayer.Locked === true} onChange={(event)=>updateLayer({Locked:event.target.checked})}/>{t.layerLocked}</label><label>{t.layerVariant}<select value={String(currentLayer.Variant || "")} onChange={(event)=>updateLayer({Variant:event.target.value})}>{["","T","In","Out","Round","Square","Corner"].map(value=><option key={value} value={value}>{value || "—"}</option>)}</select></label><label>{t.color}<input type="color" value={String(currentLayer.FillColor || design.color)} onChange={(event)=>updateLayer({FillColor:event.target.value})}/></label><label>{t.outlineColor}<input type="color" value={String(currentLayer.OutlineColor || "#000000")} onChange={(event)=>updateLayer({OutlineColor:event.target.value})}/></label><label>{t.lineStyle}<select value={String(currentLayer.LineStyle || "Solid")} onChange={(event)=>updateLayer({LineStyle:event.target.value})}>{["Solid","Dashed","Dotted"].map(style=><option key={style}>{style}</option>)}</select></label>{([ ["Count",t.layerCount,1,36],["Segments",t.layerSegments,1,36],["Length",t.layerLength,0,360],["Thickness",t.thickness,0,64],["Gap",t.gap,0,200],["Radius",t.layerRadius,0,200],["Size",t.size,0,200],["Rounding",t.layerRounding,0,1],["Spacing",t.layerSpacing,0,100],["Rotation",t.layerRotation,-360,360],["Angle",t.layerAngle,-360,360],["X",t.layerX,-500,500],["Y",t.layerY,-500,500],["Scale",t.layerScale,.1,10],["ScaleX","Scale X",.1,10],["ScaleY","Scale Y",.1,10],["OutlineWidth",t.outlineWidth,0,16],["FillOpacity",t.layerOpacity,0,1],["FillBlur",t.fillBlur,0,30],["OutlineOpacity",t.outlineOpacity,0,1],["OutlineBlur",t.outlineBlur,0,30]] as const).map(([key,label,min,max])=><label key={key}>{label}<input type="number" min={min} max={max} step={key.includes("Opacity")||key.startsWith("Scale")||key==="Rounding" ? 0.1 : 1} value={Number(currentLayer[key] ?? (key==="Count"?4:key==="Segments"?4:key==="Scale"||key==="ScaleX"||key==="ScaleY"?1:key==="FillOpacity"?1:0))} onChange={(event)=>updateLayer({[key]:Number(event.target.value)})}/></label>)}</div><label className="slipi-control-label">{t.layerPoints}<textarea rows={3} value={Array.isArray(currentLayer.Points)?(currentLayer.Points as number[][]).map(point=>point.join(",")).join("\n"):""} onChange={(event)=>updateLayer({Points:event.target.value.split(/\n/).map(line=>line.split(",").map(Number)).filter(point=>point.length===2&&point.every(Number.isFinite))})}/></label></> : <p>{t.newDesign}</p>}</section><section className="slipi-panel"><h2>{t.newDesign}</h2><label className="slipi-control-label">{t.designName}<input value={design.name} onChange={(e) => setDesign({ ...design, name: e.target.value })}/></label><div className="slipi-control-grid"><label>{t.color}<input type="color" value={design.color} onChange={(e) => setDesign({ ...design, color: e.target.value })}/></label><label>{t.size}<input type="range" min="7" max="51" value={design.size} onChange={(e) => setDesign({ ...design, size: Number(e.target.value) })}/></label><label>{t.thickness}<input type="range" min="1" max="6" value={design.thickness} onChange={(e) => setDesign({ ...design, thickness: Number(e.target.value) })}/></label><label>{t.gap}<input type="range" min="0" max="12" value={design.gap} onChange={(e) => setDesign({ ...design, gap: Number(e.target.value) })}/></label></div><label className="slipi-check"><input type="checkbox" checked={design.dot} onChange={(e) => setDesign({ ...design, dot: e.target.checked })}/>{t.dot}</label><button onClick={() => void save()}>{t.saveDesign}</button><button className={overlay ? "slipi-danger" : "slipi-secondary"} onClick={() => void toggleOverlay()}>{overlay ? t.overlayOff : t.overlayOn}</button><p className="slipi-footnote">{t.overlayStatus}</p><h2>{t.savedDesigns}</h2><div className="slipi-saved-list">{designs.map((item) => <div key={item.id}><button onClick={() => choose(item)}>{item.favorite ? "★ " : "☆ "}{item.name}<small>{categoryLabel(item.category || "Cross")}</small></button><button className="slipi-secondary" aria-label={`${t.favorite}: ${item.name}`} onClick={() => { const changed = { ...item, favorite: !item.favorite }; void invoke<CrosshairDesign[]>("crosshairs_save", { design: changed }).then(setDesigns).catch((error) => setMessage(`${t.crosshairError} ${String(error)}`)); }}>{t.favorite}</button>{!item.builtIn ? <button className="slipi-danger" onClick={() => void remove(item.id)}>{t.deleteDesign}</button> : null}</div>)}</div></section></div>{message ? <p className="slipi-inline-status" role="status">{message}</p> : null}</div>;
}

function ClipsPage({ t, language }: { t: UiText; language: Language }) {
  const [clips, setClips] = useState<ClipItem[]>([]);
  const [query, setQuery] = useState("");
  const [sortBy, setSortBy] = useState<"newest" | "name" | "size">("newest");
  const [recording, setRecording] = useState(false);
  const [replay, setReplay] = useState(false);
  const [replaySeconds, setReplaySeconds] = useState(() => Number(localStorage.getItem("slipi.replaySeconds") || 30));
  const [message, setMessage] = useState("");
  const [fps, setFps] = useState(() => Number(localStorage.getItem("slipi.clipFps") || 60));
  const [bitrate, setBitrate] = useState(() => Number(localStorage.getItem("slipi.clipBitrate") || 12));
  const [folder, setFolder] = useState("");
  const [audioDevices, setAudioDevices] = useState<string[]>([]);
  const [audioSettings, setAudioSettings] = useState<ClipAudioSettings>({ systemEnabled: true, microphoneEnabled: false, systemDevice: "", microphoneDevice: "" });
  const reload = async () => { try { setClips(await invoke<ClipItem[]>("clips_list")); } catch (error) { setMessage(`${t.clipError} ${String(error)}`); } };
  useEffect(() => {
    void reload();
    void invoke<boolean>("clips_is_recording").then(setRecording).catch(() => {});
    void invoke<boolean>("clips_replay_is_enabled").then(setReplay).catch(() => {});
    void invoke<string[]>("clips_audio_devices").then(setAudioDevices).catch(() => {});
    void invoke<ClipAudioSettings>("clips_audio_settings").then(setAudioSettings).catch(() => {});
    void invoke<ClipSettings>("clips_settings").then((settings) => {
      setFolder(settings.folder);
      if (!localStorage.getItem("slipi.clipFps")) setFps(settings.fps);
      if (!localStorage.getItem("slipi.clipBitrate")) setBitrate(settings.bitrateMbps);
      if (!localStorage.getItem("slipi.replaySeconds")) setReplaySeconds(settings.replaySeconds);
    }).catch(() => {});
  }, []);
  const start = async () => { try { await invoke<string>("clips_start", { fps, bitrateMbps: bitrate }); setRecording(true); setMessage(t.recording); } catch (error) { setMessage(`${t.clipError} ${String(error)}`); } };
  const toggleReplay = async () => { try { if (replay) { await invoke("clips_replay_stop"); setReplay(false); } else { await invoke("clips_replay_start", { fps, bitrateMbps: bitrate, seconds: replaySeconds }); setReplay(true); } } catch (error) { setMessage(`${t.clipError} ${String(error)}`); } };
  const saveReplay = async () => { try { const file = await invoke<string>("clips_replay_save"); setReplay(true); setMessage(`${t.replayReady}: ${file}`); await reload(); } catch (error) { setMessage(`${t.clipError} ${String(error)}`); } };
  const saveAudio = async (value: ClipAudioSettings) => { setAudioSettings(value); try { await invoke("clips_audio_settings_save", { settings: value }); } catch (error) { setMessage(`${t.clipError} ${String(error)}`); } };
  const saveClipSettings = async () => { try { const saved = await invoke<ClipSettings>("clips_settings_save", { settings: { fps, bitrateMbps: bitrate, replaySeconds, folder } }); setFolder(saved.folder); setMessage(t.clipsSettingsSaved); } catch (error) { setMessage(`${t.clipError} ${String(error)}`); } };
  const chooseFolder = async () => { try { const selected = await invoke<string | null>("pick_folder"); if (selected) { setFolder(await invoke<string>("clips_folder_set", { path: selected })); await reload(); } } catch (error) { setMessage(`${t.clipError} ${String(error)}`); } };
  const stop = async () => { try { await invoke("clips_stop"); setRecording(false); setMessage(t.notRecording); await reload(); } catch (error) { setMessage(`${t.clipError} ${String(error)}`); } };
  const remove = async (path: string) => { if (!window.confirm(t.confirmDelete)) return; try { await invoke("clips_delete", { path }); await reload(); } catch (error) { setMessage(`${t.clipError} ${String(error)}`); } };
  const rename = async (clip: ClipItem) => { const name = window.prompt(t.renameClip, clip.name.replace(/\.mp4$/i, "")); if (!name?.trim()) return; try { await invoke("clips_rename", { path: clip.path, name }); await reload(); } catch (error) { setMessage(`${t.clipError} ${String(error)}`); } };
  const size = (n: number) => n > 1024**3 ? `${(n/1024**3).toFixed(1)} ${language === "ru" ? "\u0413\u0411" : "GB"}` : `${(n/1024**2).toFixed(1)} ${language === "ru" ? "\u041C\u0411" : "MB"}`;
  return <div className="slipi-page"><header className="slipi-page-head"><span className="slipi-kicker">SLIPI CONTROL</span><h1>{t.tabs.clips}</h1><p>{t.clipsLead}</p></header><section className="slipi-panel slipi-recorder"><div><span className={`slipi-rec-dot ${recording ? "active" : ""}`}/><strong>{recording ? t.recording : t.notRecording}</strong><p>{t.ffmpegHint}</p><small>{folder || t.clipFolder}</small><button className="slipi-secondary" disabled={recording || replay} onClick={() => void chooseFolder()}>{t.chooseFolder}</button></div><button className={recording ? "slipi-danger" : ""} disabled={replay} onClick={() => void (recording ? stop() : start())}>{recording ? t.stopRecord : t.startRecord}</button></section><section className="slipi-panel"><h2>{t.quality}</h2><div className="slipi-control-grid"><label>{t.fps}<select disabled={recording || replay} value={fps} onChange={(e) => { const value = Number(e.target.value); setFps(value); localStorage.setItem("slipi.clipFps", String(value)); }}><option value={30}>30 FPS</option><option value={60}>60 FPS</option><option value={120}>120 FPS</option></select></label><label>{t.bitrate}<select disabled={recording || replay} value={bitrate} onChange={(e) => { const value = Number(e.target.value); setBitrate(value); localStorage.setItem("slipi.clipBitrate", String(value)); }}><option value={8}>8 Mbps</option><option value={12}>12 Mbps</option><option value={20}>20 Mbps</option><option value={30}>30 Mbps</option></select></label></div><button className="slipi-secondary" disabled={recording || replay} onClick={() => void saveClipSettings()}>{t.save}</button></section><section className="slipi-panel"><h2>{t.systemAudio} / {t.microphoneAudio}</h2><div className="slipi-control-grid"><label className="slipi-check"><input type="checkbox" disabled={recording || replay} checked={audioSettings.systemEnabled} onChange={(event) => void saveAudio({ ...audioSettings, systemEnabled: event.target.checked })}/>{t.systemAudio}</label><p className="slipi-footnote slipi-audio-note">{t.systemAudioDefault}</p><label className="slipi-check"><input type="checkbox" disabled={recording || replay} checked={audioSettings.microphoneEnabled} onChange={(event) => void saveAudio({ ...audioSettings, microphoneEnabled: event.target.checked })}/>{t.microphoneAudio}</label><label>{t.audioDevice}<select disabled={recording || replay || !audioSettings.microphoneEnabled} value={audioSettings.microphoneDevice} onChange={(event) => void saveAudio({ ...audioSettings, microphoneDevice: event.target.value })}><option value="">{t.defaultAudio}</option>{audioDevices.map((device) => <option key={device} value={device}>{device}</option>)}</select></label></div>{audioDevices.length === 0 ? <p className="slipi-footnote">{t.audioUnavailable}</p> : null}<p className="slipi-footnote">{t.replayVideoOnly}</p></section><section className="slipi-panel"><header className="slipi-section-head"><h2>{t.replay}</h2><span className={`slipi-rec-dot ${replay ? "active" : ""}`}/></header><label className="slipi-control-label">{t.replayLength}<select disabled={replay || recording} value={replaySeconds} onChange={(e) => { const value = Number(e.target.value); setReplaySeconds(value); localStorage.setItem("slipi.replaySeconds", String(value)); }}><option value={15}>{15} {t.sec}</option><option value={30}>{30} {t.sec}</option><option value={60}>{60} {t.sec}</option><option value={120}>{120} {t.sec}</option><option value={180}>{180} {t.sec}</option><option value={240}>{240} {t.sec}</option><option value={300}>{300} {t.sec}</option></select></label><div className="slipi-card-actions"><button disabled={recording} onClick={() => void toggleReplay()}>{replay ? t.replayStop : t.replayStart}</button><button className="slipi-secondary" disabled={!replay} onClick={() => void saveReplay()}>{t.saveReplay}</button></div><p className="slipi-footnote">{t.replayVideoOnly}</p></section><section className="slipi-panel"><header className="slipi-section-head"><h2>{t.clipFiles}</h2><div className="slipi-card-actions"><input aria-label={t.clipSearch} placeholder={t.clipSearch} value={query} onChange={(event) => setQuery(event.target.value)}/><select aria-label={t.clipSort} value={sortBy} onChange={(event) => setSortBy(event.target.value as typeof sortBy)}><option value="newest">{t.sortNewest}</option><option value="name">{t.sortName}</option><option value="size">{t.sortSize}</option></select><button className="slipi-secondary" onClick={() => void invoke("clips_open_location").catch((error) => setMessage(`${t.clipError} ${String(error)}`))}>{t.showFolder}</button><button className="slipi-secondary" onClick={() => void reload()}>{t.clipsRefresh}</button></div></header>{clips.length ? <div className="slipi-card-grid">{clips.filter((clip) => clip.name.toLocaleLowerCase().includes(query.toLocaleLowerCase())).sort((a,b) => sortBy === "name" ? a.name.localeCompare(b.name) : sortBy === "size" ? b.bytes-a.bytes : b.modifiedUnix-a.modifiedUnix).map((clip) => <article className="slipi-feature-card" key={clip.path}><span className="slipi-feature-icon"><RootIcon id="clips"/></span><h2>{clip.name}</h2><small>{new Date(clip.modifiedUnix * 1000).toLocaleString(language === "ru" ? "ru-RU" : "en-US")} · {size(clip.bytes)}</small><div className="slipi-card-actions"><button onClick={() => void invoke("clips_open", { path: clip.path }).then(() => setMessage(t.clipOpened)).catch((error) => setMessage(`${t.clipError} ${String(error)}`))}>{t.open}</button><button className="slipi-secondary" onClick={() => void invoke("clips_open_location", { path: clip.path }).catch((error) => setMessage(`${t.clipError} ${String(error)}`))}>{t.showFolder}</button><button className="slipi-secondary" onClick={() => void rename(clip)}>{t.renameClip}</button><button className="slipi-danger" onClick={() => void remove(clip.path)}>{t.deleteClip}</button></div></article>)}</div> : <p>{t.noClips}</p>}</section>{message ? <p className="slipi-inline-status" role="status">{message}</p> : null}</div>;
}

function CrosshairOverlayPage() {
  const [design, setDesign] = useState<CrosshairDesign | null>(() => {
    try { return JSON.parse(localStorage.getItem("slipi.activeCrosshair") || "null") as CrosshairDesign | null; } catch { return null; }
  });
  useEffect(() => {
    const previousHtml = document.documentElement.style.background;
    const previousBody = document.body.style.background;
    const root = document.getElementById("root");
    const previousRoot = root?.style.background ?? "";
    document.documentElement.style.background = "transparent";
    document.body.style.background = "transparent";
    if (root) root.style.background = "transparent";
    const update = (event: StorageEvent) => {
      if (event.key !== "slipi.activeCrosshair") return;
      try { setDesign(event.newValue ? JSON.parse(event.newValue) as CrosshairDesign : null); } catch { setDesign(null); }
    };
    window.addEventListener("storage", update);
    if (!localStorage.getItem("slipi.activeCrosshair")) {
      void invoke<CrosshairDesign[]>("crosshairs_list").then((items) => {
        if (items[0]) { localStorage.setItem("slipi.activeCrosshair", JSON.stringify(items[0])); setDesign(items[0]); }
      }).catch(() => {});
    }
    return () => { document.documentElement.style.background = previousHtml; document.body.style.background = previousBody; if (root) root.style.background = previousRoot; window.removeEventListener("storage", update); };
  }, []);
  if (!design) return <div className="slipi-overlay-root" />;
  const color = design.color || "#a979ff";
  const length = Math.max(9, Math.min(42, design.size || 15));
  const thickness = Math.max(1, Math.min(6, design.thickness || 2));
  const gap = Math.max(0, Math.min(14, design.gap || 0));
  return <div className="slipi-overlay-root" aria-hidden="true"><div className="slipi-overlay-mark" style={{ "--crosshair-color": color, "--crosshair-size": `${length}px`, "--crosshair-thickness": `${thickness}px`, "--crosshair-gap": `${gap}px` } as CSSProperties}><CrosshairParts design={design} /></div></div>;
}

type FpsWidgetSettings = { cpu: boolean; gpu: boolean; ram: boolean; ping: boolean; size: number; alpha: number; position: number };
type FpsWidgetStats = { gpuPercent: number | null; pingMs: number | null };
function FpsOverlayPage() {
  const language: Language = localStorage.getItem("slipi.language") === "en" ? "en" : "ru";
  const t = ui[language];
  const [fps, setFps] = useState<number | null>(null);
  const [snapshot, setSnapshot] = useState<Snapshot | null>(null);
  const [stats, setStats] = useState<FpsWidgetStats>({ gpuPercent: null, pingMs: null });
  const [settings, setSettings] = useState<FpsWidgetSettings>({ cpu: true, gpu: true, ram: true, ping: true, size: 12, alpha: 150, position: 0 });
  useEffect(() => {
    let live = true;
    const root = document.getElementById("root");
    const oldHtml = document.documentElement.style.background;
    const oldBody = document.body.style.background;
    const oldRoot = root?.style.background ?? "";
    document.documentElement.style.background = "transparent";
    document.body.style.background = "transparent";
    if (root) root.style.background = "transparent";
    void invoke<FpsWidgetSettings>("fps_widget_settings").then((value) => { if (live) setSettings(value); }).catch(() => {});
    let ticks = 0;
    const tick = async () => {
      try { const value = await invoke<number | null>("fps_current"); if (live) setFps(value); } catch { if (live) setFps(null); }
      try { const value = await invoke<Snapshot>("system_snapshot"); if (live) setSnapshot(value); } catch { /* telemetry is optional */ }
      if (ticks++ % 3 === 0) { try { const value = await invoke<FpsWidgetStats>("fps_widget_stats"); if (live) setStats(value); } catch { /* optional GPU/network telemetry */ } }
    };
    void tick();
    const timer = setInterval(tick, 1000);
    return () => { live = false; clearInterval(timer); document.documentElement.style.background = oldHtml; document.body.style.background = oldBody; if (root) root.style.background = oldRoot; };
  }, []);
  const items = [<strong key="fps">FPS {fps ?? "—"}</strong>];
  if (settings.cpu && snapshot) items.push(<span key="cpu">CPU {Math.round(snapshot.cpu * 100)}%</span>);
  if (settings.gpu) items.push(<span key="gpu">{t.gpuShort} {stats.gpuPercent === null ? "—" : `${stats.gpuPercent}%`}</span>);
  if (settings.ram && snapshot) items.push(<span key="ram">RAM {((snapshot.memory_used / 1073741824)).toFixed(1)} GB</span>);
  if (settings.ping) items.push(<span key="ping">{t.pingShort} {stats.pingMs === null ? "—" : `${stats.pingMs} ms`}</span>);
  return <div className="slipi-fps-overlay" style={{ fontSize: `${settings.size}px`, backgroundColor: `rgba(10,8,18,${settings.alpha / 255})` }}>{items}</div>;
}

function PersonalizationPage({ t }: { t: UiText }) {
  const [engineStatus, setEngineStatus] = useState("");
  const startEngine = async () => {
    if (!window.confirm(t.engineConfirm)) return;
    try { await invoke("start_desktop_engine"); setEngineStatus(t.engineSent); }
    catch (error) { setEngineStatus(`${t.engineFailed} ${String(error)}`); }
  };
  return <><section className="slipi-engine-card"><div><span className="slipi-kicker">{t.engineTitle}</span><strong>{t.engineBody}</strong><small>{t.engineHint}</small>{engineStatus ? <small role="status">{engineStatus}</small> : null}</div><button onClick={() => void startEngine()}>{t.launch}</button></section><NorbannerSettings /></>;
}

function ShellApp() {
  const [active, setActive] = useState<TabId>("home");
  const [activeGame, setActiveGame] = useState<ActiveGameView | null>(null);
  const [language, setLanguage] = useState<Language>(() => localStorage.getItem("slipi.language") === "en" ? "en" : "ru");
  const t = ui[language];
  const [refreshMs, setRefreshMs] = useState(() => Number(localStorage.getItem("slipi.refreshMs") || 2500));
  useEffect(() => {
    let live = true;
    const tick = () => { void invoke<ActiveGameView>("games_auto_tick").then((value) => { if (live) setActiveGame(value); }).catch(() => {}); };
    tick();
    const timer = setInterval(tick, 4000);
    return () => { live = false; clearInterval(timer); };
  }, []);
  const changeRefresh = (value: number) => { setRefreshMs(value); localStorage.setItem("slipi.refreshMs", String(value)); };
  const changeLanguage = (value: Language) => { setLanguage(value); localStorage.setItem("slipi.language", value); };
  return <div className="slipi-shell is-compact">
    <aside className="slipi-nav"><div className="slipi-brand"><div className="slipi-brand-mark" aria-label="SLIPI CONTROL">S</div></div><nav aria-label="SLIPI CONTROL">{tabIds.map((id) => <button key={id} aria-label={t.tabs[id]} aria-current={active === id ? "page" : undefined} onClick={() => setActive(id)}><span className="slipi-nav-icon"><RootIcon id={id} /></span></button>)}</nav></aside>
    <main className="slipi-main"><header className="slipi-topbar" data-tauri-drag-region><span data-tauri-drag-region>SLIPI CONTROL <i>/</i> {t.tabs[active]}</span><div><button title={t.langShort} aria-label={t.language} onClick={() => changeLanguage(language === "ru" ? "en" : "ru")}>{language === "ru" ? "EN" : "RU"}</button><button title={t.minimize} aria-label={t.minimize} onClick={() => void getCurrentWindow().minimize()}>—</button><button title={t.close} aria-label={t.close} onClick={() => void getCurrentWindow().close()}>×</button></div></header>{active === "home" ? <Home onNavigate={setActive} refreshMs={refreshMs} t={t} activeGame={activeGame} language={language} /> : active === "personalization" ? <PersonalizationPage t={t} /> : active === "settings" ? <SettingsPage refresh={refreshMs} onRefresh={changeRefresh} t={t} language={language} onLanguage={changeLanguage} /> : active === "games" ? <GamesPage t={t} /> : active === "crosshair" ? <CrosshairPage t={t} /> : active === "clips" ? <ClipsPage t={t} language={language} /> : null}</main>
  </div>;
}

export function App() {
  const query = new URLSearchParams(window.location.search);
  return query.has("overlay") ? <CrosshairOverlayPage /> : query.has("fps") ? <FpsOverlayPage /> : <ShellApp />;
}










