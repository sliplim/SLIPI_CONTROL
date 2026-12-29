import { useEffect, useState } from "react";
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
    modules: "Состояние модулей", pendingText: "Игры, прицел и запись клипов пока не перенесены в Rust и не подключены к этому интерфейсу.",
    migrationKicker: "МОДУЛЬ В ПРОЦЕССЕ ПЕРЕНОСА", migrationBody: "Исходный код старого модуля сохранён для переноса. Управление его функциями в этой Rust-версии пока не подключено.",
    language: "Язык интерфейса", langShort: "RU / EN", engineConfirm: "Запустить оболочку Norbanner? В зависимости от настроек она может заменить панель задач Windows и изменить рабочий стол.", engineSent: "Команда запуска отправлена.", engineFailed: "Не удалось запустить оболочку:", engineTitle: "СИСТЕМНЫЙ ДВИЖОК", engineBody: "Оболочка рабочего стола запускается отдельно и только по вашему действию.", engineHint: "Параметры Norbanner ниже можно менять без запуска оболочки; изменения применятся при её запуске.", launch: "Запустить оболочку", minimize: "Свернуть", close: "Закрыть",
  },
  en: {
    tabs: { home: "Home", games: "Games", crosshair: "Crosshair", clips: "Clips", personalization: "Personalization", settings: "Settings" },
    gameCenter: "GAMING CENTER", homeLead: "Games, clips, and system controls in one place.", connected: "System connected", waiting: "Waiting for data",
    cpu: "Processor load", ram: "Memory usage", disk: "System drive", uptime: "Uptime", usedOf: "used of", sinceBoot: "Since Windows started",
    quick: "QUICK ACCESS", continue: "Open section", moduleState: "MODULE STATUS", performance: "System", cpuHistory: "CPU · samples", telemetry: "Interface and system telemetry", norbanner: "Norbanner personalization settings", notMigrated: "Rust module migration is not complete", poll: "Refresh interval:", whileHome: "seconds, while Home is open.",
    app: "APPLICATION", settingsTitle: "SLIPI settings", settingsLead: "Interface language and system sampling interval.", refresh: "Home refresh interval", refreshHint: "Pause between system samples", second: "second", seconds: "seconds", storage: "This setting is stored locally. System sampling runs only on Home.",
    modules: "Module status", pendingText: "Games, crosshair, and clip recording have not yet been migrated to Rust or connected to this interface.",
    migrationKicker: "MODULE MIGRATION IN PROGRESS", migrationBody: "The original module source is preserved for migration. Its controls are not yet connected in this Rust version.",
    language: "Interface language", langShort: "EN / RU", engineConfirm: "Start the Norbanner shell? Depending on its settings, it can replace the Windows taskbar and change the desktop.", engineSent: "Launch command sent.", engineFailed: "Could not start the shell:", engineTitle: "DESKTOP ENGINE", engineBody: "The desktop shell runs separately and only when you start it.", engineHint: "Norbanner settings below can be changed without starting the shell; changes apply when it starts.", launch: "Start desktop shell", minimize: "Minimize", close: "Close",
  },
} as const;
type UiText = (typeof ui)[Language];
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
    <main className="slipi-main"><header className="slipi-topbar" data-tauri-drag-region><span data-tauri-drag-region>SLIPI CONTROL <i>/</i> {t.tabs[active]}</span><div><button title={t.langShort} aria-label={t.language} onClick={() => changeLanguage(language === "ru" ? "en" : "ru")}>{language === "ru" ? "EN" : "RU"}</button><button title={t.minimize} aria-label={t.minimize} onClick={() => void getCurrentWindow().minimize()}>—</button><button title={t.close} aria-label={t.close} onClick={() => void getCurrentWindow().close()}>×</button></div></header>{active === "home" ? <Home onNavigate={setActive} refreshMs={refreshMs} t={t} /> : active === "personalization" ? <PersonalizationPage t={t} /> : active === "settings" ? <SettingsPage refresh={refreshMs} onRefresh={changeRefresh} t={t} language={language} onLanguage={changeLanguage} /> : <div className="slipi-page"><header className="slipi-page-head"><span className="slipi-kicker">SLIPI CONTROL</span><h1>{t.tabs[active]}</h1></header><MigrationNotice name={t.tabs[active]} t={t} /></div>}</main>
  </div>;
}


