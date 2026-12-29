import { useEffect, useState } from "react";
import { invoke } from "@tauri-apps/api/core";
import { getCurrentWindow } from "@tauri-apps/api/window";
import { NorbannerSettings } from "./NorbannerSettings";
import "./slipi-shell.css";

type TabId = "home" | "games" | "crosshair" | "clips" | "personalization" | "settings";
const tabs: { id: TabId; label: string }[] = [
  { id: "home", label: "Главная" }, { id: "games", label: "Игры" },
  { id: "crosshair", label: "Прицел" }, { id: "clips", label: "Клипы" },
  { id: "personalization", label: "Персонализация" }, { id: "settings", label: "Настройки" },
];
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

function MigrationNotice({ name }: { name: string }) {
  return <section className="slipi-panel slipi-migration"><span className="slipi-kicker">ФУНКЦИЯ СОХРАНЕНА В LEGACY-СЛОЕ</span><h2>{name}</h2><p>Исходный модуль SLIPI сохранён в <code>legacy/SLIPI_CONTROL</code>. Его Rust-интеграция ещё не подключена, поэтому эта вкладка пока не управляет старым модулем.</p><p>Здесь не показаны фиктивные переключатели. Запись клипов, игровая логика и прицел требуют отдельной миграции и проверки.</p></section>;
}

function Home({ onNavigate, refreshMs }: { onNavigate: (tab: TabId) => void; refreshMs: number }) {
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
    <header className="slipi-welcome"><div><span className="slipi-kicker">ИГРОВОЙ ЦЕНТР</span><h1>SLIPI CONTROL</h1><p>Игры, клипы и управление системой в одном месте.</p></div><span className="slipi-live"><i />{snapshot ? "Система подключена" : "Ожидание данных"}</span></header>
    <div className="slipi-metrics">
      <Metric title="CPU" value={snapshot?.cpu_available ? `${Math.round(snapshot.cpu * 100)}%` : "—"} detail="Общая загрузка процессора" percent={snapshot?.cpu ? snapshot.cpu * 100 : 0} />
      <Metric title="RAM" value={snapshot ? `${ram}%` : "—"} detail={snapshot ? `${gib(snapshot.memory_used)} из ${gib(snapshot.memory_total)}` : "Нет данных"} percent={ram} />
      <Metric title="Диск системы" value={snapshot ? `${disk}%` : "—"} detail={snapshot ? `${gib(snapshot.disk_used)} занято из ${gib(snapshot.disk_total)}` : "Нет данных"} percent={disk} />
      <Metric title="Время работы" value={uptime} detail="С момента запуска Windows" percent={0} />
    </div>
    <div className="slipi-home-grid"><section className="slipi-panel"><span className="slipi-kicker">БЫСТРЫЙ ДОСТУП</span><h2>Продолжить</h2><div className="slipi-actions">{tabs.slice(1, 5).map((tab) => <button key={tab.id} onClick={() => onNavigate(tab.id)}><RootIcon id={tab.id} />{tab.label}<b>›</b></button>)}</div></section><section className="slipi-panel"><span className="slipi-kicker">СОСТОЯНИЕ МОДУЛЕЙ</span><h2>Производительность</h2><div className="slipi-graph-row"><span>CPU · последние {cpuHistory.length} замеров</span><b>{snapshot?.cpu_available ? `${Math.round(snapshot.cpu * 100)}%` : "—"}</b></div><PerformanceGraph values={cpuHistory} /><div className="slipi-status"><i className="ok" />Интерфейс и системная телеметрия</div><div className="slipi-status"><i className="pending" />Игровые модули: миграция не подключена</div><div className="slipi-status"><i className="ok" />Персонализация Norbanner</div><p className="slipi-footnote">Обновление данных — раз в {refreshMs / 1000} сек., пока открыта главная.</p></section></div>
  </div>;
}

function SettingsPage({ refresh, onRefresh }: { refresh: number; onRefresh: (value: number) => void }) {
  return <div className="slipi-page"><header className="slipi-page-head"><span className="slipi-kicker">ПРИЛОЖЕНИЕ</span><h1>Настройки SLIPI</h1><p>Параметры интерфейса и обновления системного мониторинга.</p></header><section className="slipi-panel"><h2>Производительность</h2><label className="slipi-setting"><span><b>Частота обновления главной</b><small>Пауза между системными замерами</small></span><select value={refresh} onChange={(e) => onRefresh(Number(e.target.value))}><option value={1000}>1 секунда</option><option value={2500}>2,5 секунды</option><option value={5000}>5 секунд</option><option value={10000}>10 секунд</option></select></label><p className="slipi-footnote">Настройка хранится в профиле WebView. Сэмплер работает только при открытой вкладке «Главная».</p></section><section className="slipi-panel"><h2>Совместимые модули</h2><p>Игры, прицел и запись клипов сохранены в каталоге legacy. Их подключение к Rust-интерфейсу пока не реализовано.</p></section></div>;
}

function PersonalizationPage() {
  const [engineStatus, setEngineStatus] = useState("");
  const startEngine = async () => {
    if (!window.confirm("Запустить системную оболочку Norbanner? В зависимости от настроек она может заменить панель задач Windows и изменить рабочий стол.")) return;
    try { await invoke("start_desktop_engine"); setEngineStatus("Команда запуска отправлена."); }
    catch (error) { setEngineStatus(`Не удалось запустить оболочку: ${String(error)}`); }
  };
  return <><section className="slipi-engine-card"><div><span className="slipi-kicker">СИСТЕМНЫЙ ДВИЖОК</span><strong>Оболочка рабочего стола запускается отдельно и только по вашему действию.</strong><small>Параметры Norbanner ниже можно менять без запуска оболочки; изменения применятся при её запуске.</small>{engineStatus ? <small role="status">{engineStatus}</small> : null}</div><button onClick={() => void startEngine()}>Запустить оболочку</button></section><NorbannerSettings /></>;
}

export function App() {
  const [active, setActive] = useState<TabId>("home");
  const [refreshMs, setRefreshMs] = useState(() => Number(localStorage.getItem("slipi.refreshMs") || 2500));
  const changeRefresh = (value: number) => { setRefreshMs(value); localStorage.setItem("slipi.refreshMs", String(value)); };
  return <div className="slipi-shell is-compact">
    <aside className="slipi-nav"><div className="slipi-brand"><div className="slipi-brand-mark" title="SLIPI CONTROL">S</div></div><nav>{tabs.map((tab) => <button key={tab.id} title={tab.label} aria-label={tab.label} aria-current={active === tab.id ? "page" : undefined} onClick={() => setActive(tab.id)}><span className="slipi-nav-icon"><RootIcon id={tab.id} /></span><span className="slipi-nav-label">{tab.label}</span></button>)}</nav><div className="slipi-nav-foot">SLIPI</div></aside>
    <main className="slipi-main"><header className="slipi-topbar" data-tauri-drag-region><span data-tauri-drag-region>SLIPI CONTROL <i>/</i> {tabs.find((tab) => tab.id === active)?.label}</span><div><button title="Свернуть" aria-label="Свернуть" onClick={() => void getCurrentWindow().minimize()}>—</button><button title="Закрыть" aria-label="Закрыть" onClick={() => void getCurrentWindow().close()}>×</button></div></header>{active === "home" ? <Home onNavigate={setActive} refreshMs={refreshMs} /> : active === "personalization" ? <PersonalizationPage /> : active === "settings" ? <SettingsPage refresh={refreshMs} onRefresh={changeRefresh} /> : <div className="slipi-page"><header className="slipi-page-head"><span className="slipi-kicker">SLIPI CONTROL</span><h1>{tabs.find((tab) => tab.id === active)?.label}</h1></header><MigrationNotice name={tabs.find((tab) => tab.id === active)?.label ?? "Модуль"} /></div>}</main>
  </div>;
}


