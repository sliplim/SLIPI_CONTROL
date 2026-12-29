import { useEffect, useState, type CSSProperties } from "react";
import { invoke } from "@tauri-apps/api/core";
import { getCurrentWindow } from "@tauri-apps/api/window";
import { NorbannerSettings } from "./NorbannerSettings";
import "./slipi-shell.css";

type TabId = "home" | "games" | "crosshair" | "clips" | "personalization" | "settings";
type Language = "ru" | "en";
const tabIds: TabId[] = ["home", "games", "crosshair", "clips", "personalization", "settings"];
const ui = {
  ru: {
    tabs: { home: "Главная", games: "Игры", crosshair: "Прицел", clips: "Клипы", personalization: "Персонализация", settings: "Настройки" },
    gameCenter: "ИГРОВОЙ ЦЕНТР", homeLead: "Игры, клипы и управление системой в одном месте.", connected: "Система подключена", waiting: "Ожидание данных",
    cpu: "Загрузка процессора", ram: "Использование памяти", disk: "Системный диск", uptime: "Время работы", usedOf: "занято из", sinceBoot: "С момента запуска Windows",
    quick: "БЫСТРЫЙ ДОСТУП", continue: "Открыть раздел", moduleState: "СОСТОЯНИЕ МОДУЛЕЙ", performance: "Система", cpuHistory: "CPU · замеров", telemetry: "Интерфейс и системная телеметрия", norbanner: "Настройки персонализации Norbanner", notMigrated: "Перенос Rust-модуля ещё не выполнен", poll: "Частота обновления: раз в", whileHome: "секунды, только на главной.",
    app: "ПРИЛОЖЕНИЕ", settingsTitle: "Настройки SLIPI", settingsLead: "Язык интерфейса и частота системных замеров.", refresh: "Частота обновления главной", refreshHint: "Пауза между системными замерами", second: "секунда", seconds: "секунды", storage: "Параметр хранится локально. Системные замеры выполняются только на главной.",
    modules: "Состояние модулей", pendingText: "Профили игр, пиксельный редактор и запись экрана подключены. Автоприменение игровых действий и системный оверлей прицела ещё нужно перенести.",
    gamesLead: "Локальные профили игр и список работающих процессов.", addGame: "Добавить профиль", process: "Имя процесса без .exe", gameTitle: "Название игры", runningNow: "Сейчас запущены", noRunning: "Не найдено оконных приложений", save: "Сохранить", remove: "Удалить", profileSaved: "Профиль сохранён", profileDeleted: "Профиль удалён", profileError: "Ошибка профиля:", enabled: "Включено", crosshairFlag: "Прицел", widgetFlag: "Виджет FPS", replayFlag: "Мгновенный повтор", performanceFlag: "Высокая производительность", processHint: "Автовыбор профиля и применение игровых действий требуют отдельного системного подключения.",
    crosshairLead: "Редактор прицелов с пиксельной сеткой и локальным сохранением конфигураций.", designName: "Название", color: "Цвет", size: "Размер", thickness: "Толщина", gap: "Зазор", dot: "Центральная точка", pixelDraw: "Пиксельный редактор · нажмите ячейки, чтобы рисовать", newDesign: "Новый прицел", saveDesign: "Сохранить прицел", deleteDesign: "Удалить", savedDesigns: "Сохранённые прицелы", crosshairSaved: "Прицел сохранён", crosshairError: "Ошибка прицела:", preview: "Предпросмотр",
    clipsLead: "Запись экрана через FFmpeg и управление локальной библиотекой MP4.", startRecord: "Начать запись", stopRecord: "Остановить запись", recording: "Идёт запись", notRecording: "Запись остановлена", clipFiles: "Файлы клипов", refresh: "Обновить список", open: "Открыть", deleteClip: "Удалить", noClips: "В этой папке пока нет MP4 клипов.", ffmpegHint: "Для записи нужен FFmpeg в PATH или ffmpeg.exe рядом с приложением.", clipError: "Ошибка записи:", confirmDelete: "Удалить этот клип без возможности восстановления?", clipFolder: "Папка: Видео / SLIPI CONTROL", clipOpened: "Открываю клип в видеоплеере Windows.", fps: "Кадров в секунду", bitrate: "Битрейт видео", quality: "Качество записи",
    migrationKicker: "МОДУЛЬ В ПРОЦЕССЕ ПЕРЕНОСА", migrationBody: "Исходный код старого модуля сохранён для переноса. Управление его функциями в этой Rust-версии пока не подключено.",
    language: "Язык интерфейса", langShort: "RU / EN", engineConfirm: "Запустить оболочку Norbanner? В зависимости от настроек она может заменить панель задач Windows и изменить рабочий стол.", engineSent: "Команда запуска отправлена.", engineFailed: "Не удалось запустить оболочку:", engineTitle: "СИСТЕМНЫЙ ДВИЖОК", engineBody: "Оболочка рабочего стола запускается отдельно и только по вашему действию.", engineHint: "Параметры Norbanner ниже можно менять без запуска оболочки; изменения применятся при её запуске.", launch: "Запустить оболочку", minimize: "Свернуть", close: "Закрыть",
  },
  en: {
    tabs: { home: "Home", games: "Games", crosshair: "Crosshair", clips: "Clips", personalization: "Personalization", settings: "Settings" },
    gameCenter: "GAMING CENTER", homeLead: "Games, clips, and system controls in one place.", connected: "System connected", waiting: "Waiting for data",
    cpu: "Processor load", ram: "Memory usage", disk: "System drive", uptime: "Uptime", usedOf: "used of", sinceBoot: "Since Windows started",
    quick: "QUICK ACCESS", continue: "Open section", moduleState: "MODULE STATUS", performance: "System", cpuHistory: "CPU · samples", telemetry: "Interface and system telemetry", norbanner: "Norbanner personalization settings", notMigrated: "Rust module migration is not complete", poll: "Refresh interval:", whileHome: "seconds, while Home is open.",
    app: "APPLICATION", settingsTitle: "SLIPI settings", settingsLead: "Interface language and system sampling interval.", refresh: "Home refresh interval", refreshHint: "Pause between system samples", second: "second", seconds: "seconds", storage: "This setting is stored locally. System sampling runs only on Home.",
    modules: "Module status", pendingText: "Game profiles, the pixel editor, and screen recording are connected. Automatic game actions and the system crosshair overlay still need to be migrated.",
    gamesLead: "Local game profiles and currently running processes.", addGame: "Add profile", process: "Process name without .exe", gameTitle: "Game title", runningNow: "Running now", noRunning: "No windowed applications found", save: "Save", remove: "Delete", profileSaved: "Profile saved", profileDeleted: "Profile deleted", profileError: "Profile error:", enabled: "Enabled", crosshairFlag: "Crosshair", widgetFlag: "FPS widget", replayFlag: "Instant replay", performanceFlag: "High performance", processHint: "Automatic profile selection and game actions still need separate system integration.",
    crosshairLead: "Crosshair editor with a pixel grid and locally saved configurations.", designName: "Name", color: "Color", size: "Size", thickness: "Thickness", gap: "Gap", dot: "Center dot", pixelDraw: "Pixel editor · click cells to draw", newDesign: "New crosshair", saveDesign: "Save crosshair", deleteDesign: "Delete", savedDesigns: "Saved crosshairs", crosshairSaved: "Crosshair saved", crosshairError: "Crosshair error:", preview: "Preview",
    clipsLead: "Screen recording through FFmpeg and a local MP4 library.", startRecord: "Start recording", stopRecord: "Stop recording", recording: "Recording", notRecording: "Recording stopped", clipFiles: "Clip library", refresh: "Refresh list", open: "Open", deleteClip: "Delete", noClips: "There are no MP4 clips in this folder yet.", ffmpegHint: "Recording needs FFmpeg on PATH or ffmpeg.exe next to the app.", clipError: "Recording error:", confirmDelete: "Permanently delete this clip?", clipFolder: "Folder: Videos / SLIPI CONTROL", clipOpened: "Opening clip in the Windows video player.", fps: "Frames per second", bitrate: "Video bitrate", quality: "Recording quality",
    migrationKicker: "MODULE MIGRATION IN PROGRESS", migrationBody: "The original module source is preserved for migration. Its controls are not yet connected in this Rust version.",
    language: "Interface language", langShort: "EN / RU", engineConfirm: "Start the Norbanner shell? Depending on its settings, it can replace the Windows taskbar and change the desktop.", engineSent: "Launch command sent.", engineFailed: "Could not start the shell:", engineTitle: "DESKTOP ENGINE", engineBody: "The desktop shell runs separately and only when you start it.", engineHint: "Norbanner settings below can be changed without starting the shell; changes apply when it starts.", launch: "Start desktop shell", minimize: "Minimize", close: "Close",
  },
} as const;
type UiText = (typeof ui)[Language];
type GameProfile = { game: string; title: string; exe: string; crosshair: boolean; widget: boolean; replay: boolean; performance: boolean };
type CrosshairDesign = { id: string; name: string; color: string; size: number; thickness: number; gap: number; dot: boolean; pixels: [number, number][] };
type ClipItem = { name: string; path: string; bytes: number; modifiedUnix: number };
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
const gib = (n: number) => `${(n / 1073741824).toFixed(1)} ГБ`;
const pct = (used: number, total: number) => total > 0 ? Math.round(100 * used / total) : 0;

function Metric({ title, value, detail, percent }: { title: string; value: string; detail: string; percent: number }) {
  return <article className="slipi-metric"><div className="slipi-metric-top"><span>{title}</span><b>{value}</b></div><div className="slipi-meter"><i style={{ width: `${Math.min(100, Math.max(0, percent))}%` }} /></div><small>{detail}</small></article>;
}

function PerformanceGraph({ values }: { values: number[] }) {
  const points = values.map((value, index) => `${values.length < 2 ? 0 : index * 100 / (values.length - 1)},${38 - Math.max(0, Math.min(1, value)) * 34}`).join(" ");
  return <svg className="slipi-graph" viewBox="0 0 100 40" preserveAspectRatio="none" role="img" aria-label="История загрузки CPU">
    <path d="M0 39H100" stroke="#302c40" strokeWidth=".5" />
    {values.length > 1 ? <polyline points={points} fill="none" stroke="#ac82ff" strokeWidth="1.6" vectorEffect="non-scaling-stroke" /> : null}
  </svg>;
}

function MigrationNotice({ name, t }: { name: string; t: UiText }) {
  return <section className="slipi-panel slipi-migration"><span className="slipi-kicker">{t.migrationKicker}</span><h2>{name}</h2><p>{t.migrationBody}</p></section>;
}

function Home({ onNavigate, refreshMs, t }: { onNavigate: (tab: TabId) => void; refreshMs: number; t: UiText }) {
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
  const uptime = snapshot ? `${Math.floor(snapshot.uptime_seconds / 86400)} д ${Math.floor(snapshot.uptime_seconds / 3600) % 24} ч` : "—";
  return <div className="slipi-page">
    <header className="slipi-welcome"><div><span className="slipi-kicker">{t.gameCenter}</span><h1>SLIPI CONTROL</h1><p>{t.homeLead}</p></div><span className="slipi-live"><i />{snapshot ? t.connected : t.waiting}</span></header>
    <div className="slipi-metrics">
      <Metric title="CPU" value={snapshot?.cpu_available ? `${Math.round(snapshot.cpu * 100)}%` : "—"} detail={t.cpu} percent={snapshot?.cpu ? snapshot.cpu * 100 : 0} />
      <Metric title="RAM" value={snapshot ? `${ram}%` : "—"} detail={snapshot ? `${gib(snapshot.memory_used)} ${t.usedOf} ${gib(snapshot.memory_total)}` : t.waiting} percent={ram} />
      <Metric title={t.disk} value={snapshot ? `${disk}%` : "—"} detail={snapshot ? `${gib(snapshot.disk_used)} ${t.usedOf} ${gib(snapshot.disk_total)}` : t.waiting} percent={disk} />
      <Metric title={t.uptime} value={uptime} detail={t.sinceBoot} percent={0} />
    </div>
    <div className="slipi-home-grid"><section className="slipi-panel"><span className="slipi-kicker">{t.quick}</span><h2>{t.continue}</h2><div className="slipi-actions">{tabIds.slice(1, 5).map((id) => <button key={id} onClick={() => onNavigate(id)}><RootIcon id={id} />{t.tabs[id]}<b>›</b></button>)}</div></section><section className="slipi-panel"><span className="slipi-kicker">{t.moduleState}</span><h2>{t.performance}</h2><div className="slipi-graph-row"><span>{t.cpuHistory} {cpuHistory.length}</span><b>{snapshot?.cpu_available ? `${Math.round(snapshot.cpu * 100)}%` : "—"}</b></div><PerformanceGraph values={cpuHistory} /><div className="slipi-status"><i className="ok" />{t.telemetry}</div><div className="slipi-status"><i className="pending" />{t.notMigrated}</div><div className="slipi-status"><i className="ok" />{t.norbanner}</div><p className="slipi-footnote">{t.poll} {refreshMs / 1000} {t.whileHome}</p></section></div>
  </div>;
}

function SettingsPage({ refresh, onRefresh, t, language, onLanguage }: { refresh: number; onRefresh: (value: number) => void; t: UiText; language: Language; onLanguage: (value: Language) => void }) {
  return <div className="slipi-page"><header className="slipi-page-head"><span className="slipi-kicker">{t.app}</span><h1>{t.settingsTitle}</h1><p>{t.settingsLead}</p></header><section className="slipi-panel"><h2>{t.language}</h2><label className="slipi-setting"><span><b>{t.language}</b><small>{t.langShort}</small></span><select value={language} onChange={(e) => onLanguage(e.target.value as Language)}><option value="ru">Русский</option><option value="en">English</option></select></label></section><section className="slipi-panel"><h2>{t.performance}</h2><label className="slipi-setting"><span><b>{t.refresh}</b><small>{t.refreshHint}</small></span><select value={refresh} onChange={(e) => onRefresh(Number(e.target.value))}><option value={1000}>1 {t.second}</option><option value={2500}>2.5 {t.seconds}</option><option value={5000}>5 {t.seconds}</option><option value={10000}>10 {t.seconds}</option></select></label><p className="slipi-footnote">{t.storage}</p></section><section className="slipi-panel"><h2>{t.modules}</h2><p>{t.pendingText}</p></section></div>;
}

function GamesPage({ t }: { t: UiText }) {
  const [profiles, setProfiles] = useState<GameProfile[]>([]);
  const [running, setRunning] = useState<string[]>([]);
  const [game, setGame] = useState("");
  const [title, setTitle] = useState("");
  const [message, setMessage] = useState("");
  const reload = async () => {
    try { setProfiles(await invoke<GameProfile[]>("games_list")); setRunning(await invoke<string[]>("games_running")); }
    catch (error) { setMessage(`${t.profileError} ${String(error)}`); }
  };
  useEffect(() => { void reload(); const timer = setInterval(() => { void invoke<string[]>("games_running").then(setRunning).catch(() => {}); }, 5000); return () => clearInterval(timer); }, []);
  const save = async (profile: GameProfile) => {
    try { setProfiles(await invoke<GameProfile[]>("games_save", { profile })); setMessage(t.profileSaved); setGame(""); setTitle(""); }
    catch (error) { setMessage(`${t.profileError} ${String(error)}`); }
  };
  const remove = async (name: string) => {
    try { setProfiles(await invoke<GameProfile[]>("games_delete", { game: name })); setMessage(t.profileDeleted); }
    catch (error) { setMessage(`${t.profileError} ${String(error)}`); }
  };
  const blank = (name = game.trim(), label = title.trim() || name): GameProfile => ({ game: name, title: label, exe: "", crosshair: false, widget: false, replay: false, performance: false });
  return <div className="slipi-page"><header className="slipi-page-head"><span className="slipi-kicker">SLIPI CONTROL</span><h1>{t.tabs.games}</h1><p>{t.gamesLead}</p></header>
    <section className="slipi-panel"><h2>{t.addGame}</h2><div className="slipi-form-grid"><label>{t.process}<input value={game} onChange={(e) => setGame(e.target.value)} placeholder="cs2" /></label><label>{t.gameTitle}<input value={title} onChange={(e) => setTitle(e.target.value)} placeholder="Counter-Strike 2" /></label><button disabled={!game.trim()} onClick={() => void save(blank())}>{t.save}</button></div><p className="slipi-footnote">{t.processHint}</p></section>
    <section className="slipi-panel"><header className="slipi-section-head"><h2>{t.runningNow}</h2><button className="slipi-secondary" onClick={() => void reload()}>{t.refresh}</button></header>{running.length ? <div className="slipi-chip-list">{running.slice(0, 40).map((name) => <button key={name} onClick={() => { setGame(name); setTitle(name); }}>{name}<span>+</span></button>)}</div> : <p>{t.noRunning}</p>}</section>
    <section className="slipi-card-grid">{profiles.map((profile) => <article className="slipi-feature-card" key={profile.game}><span className="slipi-feature-icon"><RootIcon id="games" /></span><h2>{profile.title || profile.game}</h2><small>{profile.game}.exe</small><div className="slipi-flag-list">{[[profile.crosshair,t.crosshairFlag],[profile.widget,t.widgetFlag],[profile.replay,t.replayFlag],[profile.performance,t.performanceFlag]].filter(([on]) => on).map(([,label]) => <span key={String(label)}>{String(label)}</span>)}</div><button className="slipi-danger" onClick={() => void remove(profile.game)}>{t.remove}</button></article>)}</section>
    {message ? <p className="slipi-inline-status" role="status">{message}</p> : null}
  </div>;
}

function CrosshairPage({ t }: { t: UiText }) {
  const [designs, setDesigns] = useState<CrosshairDesign[]>([]);
  const [design, setDesign] = useState<CrosshairDesign>({ id: crypto.randomUUID(), name: "Custom", color: "#a979ff", size: 15, thickness: 2, gap: 3, dot: true, pixels: [] });
  const [message, setMessage] = useState("");
  const reload = async () => { try { const list = await invoke<CrosshairDesign[]>("crosshairs_list"); setDesigns(list); if (list.length && !list.some((item) => item.id === design.id)) setDesign(list[0]); } catch (error) { setMessage(`${t.crosshairError} ${String(error)}`); } };
  useEffect(() => { void reload(); }, []);
  const togglePixel = (x: number, y: number) => setDesign((current) => { const has = current.pixels.some(([px,py]) => px === x && py === y); return { ...current, pixels: has ? current.pixels.filter(([px,py]) => px !== x || py !== y) : [...current.pixels, [x,y]] }; });
  const save = async () => { try { const next = await invoke<CrosshairDesign[]>("crosshairs_save", { design }); setDesign({ ...design, id: design.id || crypto.randomUUID() }); setDesigns(next); setMessage(t.crosshairSaved); } catch (error) { setMessage(`${t.crosshairError} ${String(error)}`); } };
  const remove = async (id: string) => { try { const next = await invoke<CrosshairDesign[]>("crosshairs_delete", { id }); setDesigns(next); if (next.length) setDesign(next[0]); else setDesign({ ...design, id: crypto.randomUUID(), name: t.newDesign, pixels: [] }); } catch (error) { setMessage(`${t.crosshairError} ${String(error)}`); } };
  const n = 15; const cells = Array.from({ length: n*n }, (_, index) => [index % n, Math.floor(index/n)] as [number,number]);
  return <div className="slipi-page"><header className="slipi-page-head"><span className="slipi-kicker">SLIPI CONTROL</span><h1>{t.tabs.crosshair}</h1><p>{t.crosshairLead}</p></header>
    <div className="slipi-crosshair-layout"><section className="slipi-panel"><h2>{t.pixelDraw}</h2><div className="slipi-pixel-grid" role="grid" aria-label={t.pixelDraw}>{cells.map(([x,y]) => <button key={`${x}-${y}`} aria-label={`${x}, ${y}`} className={design.pixels.some(([px,py]) => px === x && py === y) ? "is-painted" : ""} style={{ "--pixel-color": design.color } as CSSProperties} onClick={() => togglePixel(x,y)} />)}</div><p className="slipi-footnote">{t.preview}</p><div className="slipi-crosshair-preview" style={{ "--crosshair-color": design.color, "--crosshair-size": `${design.size}px`, "--crosshair-thickness": `${design.thickness}px`, "--crosshair-gap": `${design.gap}px` } as CSSProperties}><span className="ch-top"/><span className="ch-bottom"/><span className="ch-left"/><span className="ch-right"/>{design.dot ? <i/> : null}</div></section>
      <section className="slipi-panel"><h2>{t.newDesign}</h2><label className="slipi-control-label">{t.designName}<input value={design.name} onChange={(e) => setDesign({ ...design, name: e.target.value })}/></label><div className="slipi-control-grid"><label>{t.color}<input type="color" value={design.color} onChange={(e) => setDesign({ ...design, color: e.target.value })}/></label><label>{t.size}<input type="range" min="7" max="31" value={design.size} onChange={(e) => setDesign({ ...design, size: Number(e.target.value) })}/></label><label>{t.thickness}<input type="range" min="1" max="6" value={design.thickness} onChange={(e) => setDesign({ ...design, thickness: Number(e.target.value) })}/></label><label>{t.gap}<input type="range" min="0" max="12" value={design.gap} onChange={(e) => setDesign({ ...design, gap: Number(e.target.value) })}/></label></div><label className="slipi-check"><input type="checkbox" checked={design.dot} onChange={(e) => setDesign({ ...design, dot: e.target.checked })}/>{t.dot}</label><button onClick={() => void save()}>{t.saveDesign}</button><h2>{t.savedDesigns}</h2><div className="slipi-saved-list">{designs.map((item) => <div key={item.id}><button onClick={() => setDesign(item)}>{item.name}</button><button className="slipi-danger" onClick={() => void remove(item.id)}>{t.deleteDesign}</button></div>)}</div></section></div>{message ? <p className="slipi-inline-status" role="status">{message}</p> : null}</div>;
}

function ClipsPage({ t }: { t: UiText }) {
  const [clips, setClips] = useState<ClipItem[]>([]);
  const [recording, setRecording] = useState(false);
  const [message, setMessage] = useState("");
  const [fps, setFps] = useState(() => Number(localStorage.getItem("slipi.clipFps") || 60));
  const [bitrate, setBitrate] = useState(() => Number(localStorage.getItem("slipi.clipBitrate") || 12));
  const reload = async () => { try { setClips(await invoke<ClipItem[]>("clips_list")); } catch (error) { setMessage(`${t.clipError} ${String(error)}`); } };
  useEffect(() => { void reload(); void invoke<boolean>("clips_is_recording").then(setRecording).catch(() => {}); }, []);
  const start = async () => { try { await invoke<string>("clips_start", { fps, bitrateMbps: bitrate }); setRecording(true); setMessage(t.recording); } catch (error) { setMessage(`${t.clipError} ${String(error)}`); } };
  const stop = async () => { try { await invoke("clips_stop"); setRecording(false); setMessage(t.notRecording); await reload(); } catch (error) { setMessage(`${t.clipError} ${String(error)}`); } };
  const remove = async (path: string) => { if (!window.confirm(t.confirmDelete)) return; try { await invoke("clips_delete", { path }); await reload(); } catch (error) { setMessage(`${t.clipError} ${String(error)}`); } };
  const size = (n: number) => n > 1024**3 ? `${(n/1024**3).toFixed(1)} GB` : `${(n/1024**2).toFixed(1)} MB`;
  return <div className="slipi-page"><header className="slipi-page-head"><span className="slipi-kicker">SLIPI CONTROL</span><h1>{t.tabs.clips}</h1><p>{t.clipsLead}</p></header><section className="slipi-panel slipi-recorder"><div><span className={`slipi-rec-dot ${recording ? "active" : ""}`}/><strong>{recording ? t.recording : t.notRecording}</strong><p>{t.ffmpegHint}</p><small>{t.clipFolder}</small></div><button className={recording ? "slipi-danger" : ""} onClick={() => void (recording ? stop() : start())}>{recording ? t.stopRecord : t.startRecord}</button></section><section className="slipi-panel"><h2>{t.quality}</h2><div className="slipi-control-grid"><label>{t.fps}<select disabled={recording} value={fps} onChange={(e) => { const value = Number(e.target.value); setFps(value); localStorage.setItem("slipi.clipFps", String(value)); }}><option value={30}>30 FPS</option><option value={60}>60 FPS</option><option value={120}>120 FPS</option></select></label><label>{t.bitrate}<select disabled={recording} value={bitrate} onChange={(e) => { const value = Number(e.target.value); setBitrate(value); localStorage.setItem("slipi.clipBitrate", String(value)); }}><option value={8}>8 Mbps</option><option value={12}>12 Mbps</option><option value={20}>20 Mbps</option><option value={30}>30 Mbps</option></select></label></div></section><section className="slipi-panel"><header className="slipi-section-head"><h2>{t.clipFiles}</h2><button className="slipi-secondary" onClick={() => void reload()}>{t.refresh}</button></header>{clips.length ? <div className="slipi-card-grid">{clips.map((clip) => <article className="slipi-feature-card" key={clip.path}><span className="slipi-feature-icon"><RootIcon id="clips"/></span><h2>{clip.name}</h2><small>{size(clip.bytes)}</small><div className="slipi-card-actions"><button onClick={() => void invoke("clips_open", { path: clip.path }).then(() => setMessage(t.clipOpened)).catch((error) => setMessage(`${t.clipError} ${String(error)}`))}>{t.open}</button><button className="slipi-danger" onClick={() => void remove(clip.path)}>{t.deleteClip}</button></div></article>)}</div> : <p>{t.noClips}</p>}</section>{message ? <p className="slipi-inline-status" role="status">{message}</p> : null}</div>;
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

export function App() {
  const [active, setActive] = useState<TabId>("home");
  const [language, setLanguage] = useState<Language>(() => localStorage.getItem("slipi.language") === "en" ? "en" : "ru");
  const t = ui[language];
  const [refreshMs, setRefreshMs] = useState(() => Number(localStorage.getItem("slipi.refreshMs") || 2500));
  const changeRefresh = (value: number) => { setRefreshMs(value); localStorage.setItem("slipi.refreshMs", String(value)); };
  const changeLanguage = (value: Language) => { setLanguage(value); localStorage.setItem("slipi.language", value); };
  return <div className="slipi-shell is-compact">
    <aside className="slipi-nav"><div className="slipi-brand"><div className="slipi-brand-mark" aria-label="SLIPI CONTROL">S</div></div><nav aria-label="SLIPI CONTROL">{tabIds.map((id) => <button key={id} aria-label={t.tabs[id]} aria-current={active === id ? "page" : undefined} onClick={() => setActive(id)}><span className="slipi-nav-icon"><RootIcon id={id} /></span></button>)}</nav></aside>
    <main className="slipi-main"><header className="slipi-topbar" data-tauri-drag-region><span data-tauri-drag-region>SLIPI CONTROL <i>/</i> {t.tabs[active]}</span><div><button title={t.langShort} aria-label={t.language} onClick={() => changeLanguage(language === "ru" ? "en" : "ru")}>{language === "ru" ? "EN" : "RU"}</button><button title={t.minimize} aria-label={t.minimize} onClick={() => void getCurrentWindow().minimize()}>—</button><button title={t.close} aria-label={t.close} onClick={() => void getCurrentWindow().close()}>×</button></div></header>{active === "home" ? <Home onNavigate={setActive} refreshMs={refreshMs} t={t} /> : active === "personalization" ? <PersonalizationPage t={t} /> : active === "settings" ? <SettingsPage refresh={refreshMs} onRefresh={changeRefresh} t={t} language={language} onLanguage={changeLanguage} /> : active === "games" ? <GamesPage t={t} /> : active === "crosshair" ? <CrosshairPage t={t} /> : active === "clips" ? <ClipsPage t={t} /> : null}</main>
  </div>;
}


