// Preserve the original island. Only manage processes started by this shell.
use std::{
    fs, io,
    os::windows::io::AsRawHandle,
    path::PathBuf,
    process::{Child, Command},
    sync::Mutex,
};
use windows::Win32::{Foundation::*, System::JobObjects::*, UI::WindowsAndMessaging::*};
#[cfg(not(bundled_island))]
#[path = "../compile_island.rs"]
mod compiler;
static CHILDREN: Mutex<[Option<Child>; 2]> = Mutex::new([None, None]);
fn prepare(launcher: bool) -> io::Result<PathBuf> {
    let root = PathBuf::from(std::env::var_os("LOCALAPPDATA").ok_or(io::ErrorKind::NotFound)?)
        .join("ARS")
        .join("DynamicCyae-ars10");
    fs::create_dir_all(&root)?;
    let target = root.join(if launcher {
        "ARS Launcher.exe"
    } else {
        "DynamicCyae.exe"
    });
    #[cfg(bundled_island)]
    {
        let bytes: &[u8] = if launcher {
            include_bytes!(concat!(env!("OUT_DIR"), "/ARS Launcher.exe"))
        } else {
            include_bytes!(concat!(env!("OUT_DIR"), "/DynamicCyae.exe"))
        };
        if fs::read(&target).ok().as_deref() != Some(bytes) {
            fs::write(&target, bytes)?;
        }
    }
    #[cfg(not(bundled_island))]
    {
        if !target.is_file() {
            macro_rules! source {($($name:literal),*)=>{$(fs::write(root.join($name),include_bytes!(concat!("../../../vendor/DynamicCyae/",$name)))?;)*};}
            source!(
                "DynamicCyae.cs",
                "Pages.cs",
                "Fx.cs",
                "Notif.cs",
                "Config.cs",
                "Atur.cs",
                "Maskot.cs",
                "Deco.cs",
                "Pesan.cs",
                "Hello.cs",
                "Notch.cs",
                "Style.cs"
            );
            fs::write(
                root.join("ArsLauncher.cs"),
                include_bytes!("../ArsLauncher.cs"),
            )?;
            compiler::compile(&root, launcher)?;
        }
    }
    Ok(target)
}
fn attach(child: &Child) -> windows::core::Result<()> {
    unsafe {
        // One job for all shell-owned instances, closed by Windows on process exit.
        static JOB: std::sync::OnceLock<windows::core::Result<std::os::windows::io::OwnedHandle>> =
            std::sync::OnceLock::new();
        let job = JOB
            .get_or_init(|| {
                use std::os::windows::io::FromRawHandle;
                let job = CreateJobObjectW(None, None)?;
                let owned = std::os::windows::io::OwnedHandle::from_raw_handle(job.0);
                let mut limits = JOBOBJECT_EXTENDED_LIMIT_INFORMATION::default();
                limits.BasicLimitInformation.LimitFlags =
                    JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE | JOB_OBJECT_LIMIT_SILENT_BREAKAWAY_OK;
                SetInformationJobObject(
                    job,
                    JobObjectExtendedLimitInformation,
                    (&limits as *const JOBOBJECT_EXTENDED_LIMIT_INFORMATION).cast(),
                    std::mem::size_of_val(&limits) as u32,
                )?;
                Ok(owned)
            })
            .as_ref()
            .map_err(Clone::clone)?;
        AssignProcessToJobObject(HANDLE(job.as_raw_handle()), HANDLE(child.as_raw_handle()))
    }
}
// The existing editor may contain unsaved changes. Ask it to switch pages.
unsafe extern "system" fn activate_editor(h: HWND, target: LPARAM) -> windows::core::BOOL {
    let mut pid = 0;
    GetWindowThreadProcessId(h, Some(&mut pid));
    if pid as isize == target.0 >> 1 && GetWindowTextLengthW(h) > 0 {
        let mut title = [0u16; 40];
        let n = GetWindowTextW(h, &mut title) as usize;
        if String::from_utf16_lossy(&title[..n]) == "ARS · Studio Island" {
            let _ = PostMessageW(
                Some(h),
                WM_APP + 333,
                WPARAM((target.0 & 1) as usize),
                LPARAM(0),
            );
            return false.into();
        }
    }
    true.into()
}
pub fn customize() {
    spawn(true, true)
}
pub fn launch(launcher: bool) {
    spawn(launcher, false)
}
fn spawn(launcher: bool, customize: bool) {
    std::thread::spawn(move || {
        let mut children = CHILDREN.lock().unwrap();
        let slot = &mut children[launcher as usize];
        if slot
            .as_mut()
            .is_some_and(|c| matches!(c.try_wait(), Ok(None)))
        {
            if launcher {
                if let Some(child) = slot {
                    let request = ((child.id() as isize) << 1) | (customize as isize);
                    unsafe {
                        let _ = EnumWindows(Some(activate_editor), LPARAM(request));
                    }
                }
            }
            return;
        }
        let result = (if launcher {
            prepare(false).and_then(|_| prepare(true))
        } else {
            prepare(false)
        })
        .and_then(|path| {
            let mut cmd = Command::new(&path);
            if customize {
                cmd.arg("--island-text");
            }
            cmd.env("ARS_SHELL", std::env::current_exe()?)
                .env("ARS_SESSION", std::process::id().to_string())
                .current_dir(path.parent().unwrap())
                .spawn()
        });
        match result {
            Ok(child) => {
                if let Err(e) = attach(&child) {
                    nacre_platform::log::line("job", &e.to_string());
                }
                *slot = Some(child);
                if !launcher {
                    crate::topmost::request_raise();
                }
            }
            Err(e) => {
                nacre_platform::log::line("DynamicCyae", &e.to_string());
                crate::mainwin::balloon(
                    "DynamicCyae",
                    &format!("{e} · Settings → Dynamic Island → Visor"),
                );
            }
        }
    });
}
pub fn shutdown() {
    unsafe extern "system" fn close(h: HWND, p: LPARAM) -> windows::core::BOOL {
        let mut pid = 0;
        GetWindowThreadProcessId(h, Some(&mut pid));
        if pid == p.0 as u32 {
            let _ = PostMessageW(Some(h), WM_CLOSE, WPARAM(0), LPARAM(0));
        }
        true.into()
    }
    if let Ok(mut children) = CHILDREN.try_lock() {
        for child in children.iter_mut().flatten() {
            if matches!(child.try_wait(), Ok(None)) {
                unsafe {
                    let _ = EnumWindows(Some(close), LPARAM(child.id() as isize));
                }
            }
        }
        for _ in 0..20 {
            if children
                .iter_mut()
                .flatten()
                .all(|c| !matches!(c.try_wait(), Ok(None)))
            {
                break;
            }
            std::thread::sleep(std::time::Duration::from_millis(25));
        }
    }
}
