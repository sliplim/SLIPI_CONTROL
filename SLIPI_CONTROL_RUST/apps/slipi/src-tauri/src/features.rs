//! SLIPI-owned game, crosshair and clip data and commands.
//!
//! Game profiles and crosshairs are stored under the app data directory. The
//! profile reader also imports the old `%LOCALAPPDATA%\\SLIPI CONTROL` JSON
//! file on first use. Screen recording uses FFmpeg when installed (or when a
//! local `ffmpeg.exe` is placed next to the app); no video dependency is
//! silently downloaded or bundled.

use std::{
    fs,
    io::Write,
    path::{Path, PathBuf},
    process::{Child, Command, Stdio},
    sync::Mutex,
    time::{SystemTime, UNIX_EPOCH},
};

use serde::{Deserialize, Deserializer, Serialize};
use tauri::{AppHandle, Manager, State};

#[derive(Default)]
pub struct RecorderState(pub Mutex<Option<Child>>);

impl Drop for RecorderState {
    fn drop(&mut self) {
        if let Ok(active) = self.0.get_mut() {
            if let Some(mut child) = active.take() {
                if let Some(mut stdin) = child.stdin.take() {
                    let _ = stdin.write_all(b"q\n");
                }
                let _ = child.wait();
            }
        }
    }
}

#[derive(Clone, Debug, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct GameProfile {
    #[serde(alias = "Game")]
    pub game: String,
    #[serde(alias = "Title", default, deserialize_with = "null_string")]
    pub title: String,
    #[serde(alias = "Exe", default, deserialize_with = "null_string")]
    pub exe: String,
    #[serde(alias = "Crosshair")]
    pub crosshair: bool,
    #[serde(alias = "Widget")]
    pub widget: bool,
    #[serde(alias = "Replay")]
    pub replay: bool,
    #[serde(alias = "Performance")]
    pub performance: bool,
}

fn null_string<'de, D: Deserializer<'de>>(deserializer: D) -> Result<String, D::Error> {
    Ok(Option::<String>::deserialize(deserializer)?.unwrap_or_default())
}

#[derive(Clone, Debug, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct CrosshairDesign {
    pub id: String,
    pub name: String,
    pub color: String,
    pub size: u8,
    pub thickness: u8,
    pub gap: u8,
    pub dot: bool,
    #[serde(default)]
    pub pixels: Vec<[i16; 2]>,
}

#[derive(Clone, Debug, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct ClipItem {
    pub name: String,
    pub path: String,
    pub bytes: u64,
    pub modified_unix: u64,
}

fn data_dir(app: &AppHandle) -> Result<PathBuf, String> {
    let path = app.path().app_data_dir().map_err(|e| e.to_string())?;
    fs::create_dir_all(&path).map_err(|e| e.to_string())?;
    Ok(path)
}

fn profiles_path(app: &AppHandle) -> Result<PathBuf, String> {
    Ok(data_dir(app)?.join("game-profiles.json"))
}

fn read_json<T: for<'de> Deserialize<'de>>(path: &Path) -> Result<T, String> {
    let raw = fs::read_to_string(path).map_err(|e| e.to_string())?;
    serde_json::from_str(&raw).map_err(|e| e.to_string())
}

fn write_json<T: Serialize>(path: &Path, value: &T) -> Result<(), String> {
    let bytes = serde_json::to_vec_pretty(value).map_err(|e| e.to_string())?;
    let temp = path.with_extension("json.tmp");
    fs::write(&temp, bytes).map_err(|e| e.to_string())?;
    fs::rename(temp, path).map_err(|e| e.to_string())
}

#[tauri::command]
pub fn games_list(app: AppHandle) -> Result<Vec<GameProfile>, String> {
    let path = profiles_path(&app)?;
    if path.exists() {
        return read_json(&path);
    }
    // Keep existing user profiles. The prior WPF version used this exact path
    // and filename; importing is read-only until the new file is saved.
    if let Some(local) = std::env::var_os("LOCALAPPDATA") {
        let old = PathBuf::from(local)
            .join("SLIPI CONTROL")
            .join("game-profiles.json");
        if old.exists() {
            let profiles: Vec<GameProfile> = read_json(&old)?;
            write_json(&path, &profiles)?;
            return Ok(profiles);
        }
    }
    Ok(Vec::new())
}

#[tauri::command]
pub fn games_save(app: AppHandle, profile: GameProfile) -> Result<Vec<GameProfile>, String> {
    if profile.game.trim().is_empty() {
        return Err("Game process name cannot be empty".into());
    }
    let path = profiles_path(&app)?;
    let mut profiles: Vec<GameProfile> = if path.exists() { read_json(&path)? } else { Vec::new() };
    if let Some(index) = profiles
        .iter()
        .position(|item| item.game.eq_ignore_ascii_case(profile.game.trim()))
    {
        profiles[index] = profile;
    } else {
        profiles.push(profile);
    }
    write_json(&path, &profiles)?;
    Ok(profiles)
}

#[tauri::command]
pub fn games_delete(app: AppHandle, game: String) -> Result<Vec<GameProfile>, String> {
    let path = profiles_path(&app)?;
    let mut profiles: Vec<GameProfile> = if path.exists() { read_json(&path)? } else { Vec::new() };
    profiles.retain(|item| !item.game.eq_ignore_ascii_case(game.trim()));
    write_json(&path, &profiles)?;
    Ok(profiles)
}

#[tauri::command]
pub fn games_running() -> Result<Vec<String>, String> {
    let output = Command::new("tasklist.exe")
        .args(["/FO", "CSV", "/NH"])
        .output()
        .map_err(|e| format!("Could not query running processes: {e}"))?;
    if !output.status.success() {
        return Err("Windows tasklist returned an error".into());
    }
    let text = String::from_utf8_lossy(&output.stdout);
    Ok(text
        .lines()
        .filter_map(|line| line.strip_prefix('"')?.split('"').next())
        .filter_map(|name| name.strip_suffix(".exe"))
        .map(str::to_owned)
        .collect())
}

fn crosshairs_path(app: &AppHandle) -> Result<PathBuf, String> {
    Ok(data_dir(app)?.join("crosshairs.json"))
}

#[tauri::command]
pub fn crosshairs_list(app: AppHandle) -> Result<Vec<CrosshairDesign>, String> {
    let path = crosshairs_path(&app)?;
    if path.exists() { read_json(&path) } else { Ok(Vec::new()) }
}

#[tauri::command]
pub fn crosshairs_save(app: AppHandle, design: CrosshairDesign) -> Result<Vec<CrosshairDesign>, String> {
    if design.name.trim().is_empty() || design.size == 0 || design.thickness == 0 {
        return Err("Crosshair needs a name, non-zero size and thickness".into());
    }
    if design.pixels.len() > 4096 {
        return Err("A pixel crosshair can contain up to 4096 points".into());
    }
    let path = crosshairs_path(&app)?;
    let mut designs: Vec<CrosshairDesign> = if path.exists() { read_json(&path)? } else { Vec::new() };
    if let Some(index) = designs.iter().position(|item| item.id == design.id) {
        designs[index] = design;
    } else {
        designs.push(design);
    }
    write_json(&path, &designs)?;
    Ok(designs)
}

#[tauri::command]
pub fn crosshairs_delete(app: AppHandle, id: String) -> Result<Vec<CrosshairDesign>, String> {
    let path = crosshairs_path(&app)?;
    let mut designs: Vec<CrosshairDesign> = if path.exists() { read_json(&path)? } else { Vec::new() };
    designs.retain(|item| item.id != id);
    write_json(&path, &designs)?;
    Ok(designs)
}

fn clip_dir(app: &AppHandle) -> Result<PathBuf, String> {
    let legacy = std::env::var_os("LOCALAPPDATA")
        .map(PathBuf::from)
        .map(|path| path.join("SLIPI CONTROL"));
    let configured = legacy
        .as_ref()
        .map(|root| root.join("record-folder.txt"))
        .filter(|path| path.is_file())
        .and_then(|path| fs::read_to_string(path).ok())
        .map(|value| value.trim().to_owned())
        .filter(|value| !value.is_empty())
        .map(PathBuf::from);
    let path = if let Some(path) = configured {
        path
    } else {
        app.path()
            .video_dir()
            .unwrap_or(data_dir(app)?)
            .join("SLIPI")
    };
    fs::create_dir_all(&path).map_err(|e| e.to_string())?;
    Ok(path)
}

fn ffmpeg_path(app: &AppHandle) -> Result<PathBuf, String> {
    let sibling = std::env::current_exe()
        .map_err(|e| e.to_string())?
        .with_file_name("ffmpeg.exe");
    if sibling.is_file() {
        return Ok(sibling);
    }
    if let Some(local) = std::env::var_os("LOCALAPPDATA") {
        let legacy = PathBuf::from(local).join("SLIPI CONTROL").join("ffmpeg.exe");
        if legacy.is_file() {
            return Ok(legacy);
        }
    }
    let output = Command::new("where.exe")
        .arg("ffmpeg.exe")
        .output()
        .map_err(|_| "FFmpeg is missing. Install FFmpeg and add ffmpeg.exe to PATH, or place it beside SLIPI CONTROL.".to_string())?;
    let found = String::from_utf8_lossy(&output.stdout)
        .lines()
        .map(str::trim)
        .find(|line| !line.is_empty())
        .map(PathBuf::from)
        .ok_or_else(|| "FFmpeg is missing. Install FFmpeg and add ffmpeg.exe to PATH, or place it beside SLIPI CONTROL.".to_string())?;
    let _ = app;
    Ok(found)
}

#[tauri::command]
pub fn clips_list(app: AppHandle) -> Result<Vec<ClipItem>, String> {
    let folder = clip_dir(&app)?;
    let mut items = Vec::new();
    for entry in fs::read_dir(folder).map_err(|e| e.to_string())? {
        let entry = entry.map_err(|e| e.to_string())?;
        let path = entry.path();
        if !path.is_file() || !path.extension().is_some_and(|ext| ext.eq_ignore_ascii_case("mp4")) {
            continue;
        }
        let meta = entry.metadata().map_err(|e| e.to_string())?;
        let modified_unix = meta
            .modified()
            .unwrap_or(UNIX_EPOCH)
            .duration_since(UNIX_EPOCH)
            .unwrap_or_default()
            .as_secs();
        items.push(ClipItem {
            name: entry.file_name().to_string_lossy().into_owned(),
            path: path.to_string_lossy().into_owned(),
            bytes: meta.len(),
            modified_unix,
        });
    }
    items.sort_by(|a, b| b.modified_unix.cmp(&a.modified_unix));
    Ok(items)
}

#[tauri::command]
pub fn clips_start(app: AppHandle, state: State<'_, RecorderState>, fps: Option<u32>, bitrate_mbps: Option<u32>) -> Result<String, String> {
    let mut active = state.0.lock().map_err(|_| "Recorder state unavailable")?;
    if active.is_some() {
        return Err("A recording is already in progress".into());
    }
    let folder = clip_dir(&app)?;
    let file = folder.join(format!("SLIPI_{}.mp4", chrono_stamp()));
    let ffmpeg = ffmpeg_path(&app)?;
    let rate = fps.unwrap_or(60).clamp(24, 120).to_string();
    let bitrate = format!("{}M", bitrate_mbps.unwrap_or(12).clamp(4, 40));
    let child = Command::new(ffmpeg)
        .args(["-y", "-f", "gdigrab", "-framerate"])
        .arg(rate)
        .args(["-i", "desktop", "-an", "-c:v", "libx264", "-preset", "veryfast", "-b:v"])
        .arg(bitrate)
        .args(["-pix_fmt", "yuv420p", "-movflags", "+faststart", "-f", "mp4"])
        .arg(&file)
        .stdin(Stdio::piped())
        .stdout(Stdio::null())
        .stderr(Stdio::null())
        .spawn()
        .map_err(|e| format!("Could not start FFmpeg recording: {e}"))?;
    *active = Some(child);
    Ok(file.to_string_lossy().into_owned())
}

#[tauri::command]
pub fn clips_stop(state: State<'_, RecorderState>) -> Result<(), String> {
    let mut active = state.0.lock().map_err(|_| "Recorder state unavailable")?;
    let mut child = active.take().ok_or_else(|| "No recording is running".to_string())?;
    if let Some(mut stdin) = child.stdin.take() {
        stdin.write_all(b"q\n").map_err(|e| e.to_string())?;
    }
    let status = child.wait().map_err(|e| e.to_string())?;
    if status.success() { Ok(()) } else { Err(format!("FFmpeg stopped with {status}")) }
}

#[tauri::command]
pub fn clips_is_recording(state: State<'_, RecorderState>) -> Result<bool, String> {
    let active = state.0.lock().map_err(|_| "Recorder state unavailable")?;
    Ok(active.is_some())
}

#[tauri::command]
pub fn clips_open(app: AppHandle, path: String) -> Result<(), String> {
    let folder = clip_dir(&app)?;
    let candidate = PathBuf::from(path).canonicalize().map_err(|e| e.to_string())?;
    let base = folder.canonicalize().map_err(|e| e.to_string())?;
    if !candidate.starts_with(base) {
        return Err("Clip path is outside the SLIPI clips folder".into());
    }
    norbanner_shell::launcher::open(&candidate.to_string_lossy()).map_err(|e| e.to_string())
}

#[tauri::command]
pub fn clips_delete(app: AppHandle, path: String) -> Result<(), String> {
    let folder = clip_dir(&app)?;
    let candidate = PathBuf::from(path).canonicalize().map_err(|e| e.to_string())?;
    let base = folder.canonicalize().map_err(|e| e.to_string())?;
    if !candidate.starts_with(base) {
        return Err("Clip path is outside the SLIPI clips folder".into());
    }
    fs::remove_file(candidate).map_err(|e| e.to_string())
}

fn chrono_stamp() -> String {
    // Epoch-based names avoid a clock dependency and collisions.
    SystemTime::now()
        .duration_since(UNIX_EPOCH)
        .unwrap_or_default()
        .as_millis()
        .to_string()
}
