use windows::core::{w, HSTRING};
use windows::Win32::Foundation::{LPARAM, WPARAM};
use windows::Win32::UI::Input::KeyboardAndMouse::{
    SendInput, INPUT, INPUT_0, INPUT_KEYBOARD, KEYBDINPUT, KEYEVENTF_KEYUP, VK_ESCAPE,
};
use windows::Win32::UI::Shell::ShellExecuteW;
use windows::Win32::UI::WindowsAndMessaging::{
    FindWindowW, GetForegroundWindow, GetWindowThreadProcessId, PostMessageW, SC_TASKLIST,
    SW_SHOWNORMAL, WM_SYSCOMMAND,
};

fn off_thread(job: impl FnOnce() + Send + 'static) {
    let spawned = std::thread::Builder::new()
        .name("abra-launch".into())
        .spawn(move || {
            use windows::Win32::System::Com::{
                CoInitializeEx, CoUninitialize, COINIT_APARTMENTTHREADED, COINIT_DISABLE_OLE1DDE,
            };
            let com =
                unsafe { CoInitializeEx(None, COINIT_APARTMENTTHREADED | COINIT_DISABLE_OLE1DDE) }
                    .is_ok();
            job();
            if com {
                unsafe { CoUninitialize() };
            }
        });
    if let Err(e) = spawned {
        crate::log::line("launch", &format!("thread gagal: {e}"));
    }
}

pub fn open(path: &str) {
    let path = if path.contains("://") {
        path
    } else {
        path.split('?').next().unwrap_or(path)
    }
    .to_string();
    if std::path::Path::new(&path)
        .file_name()
        .is_some_and(|n| n.eq_ignore_ascii_case("explorer.exe"))
    {
        explorer(None);
        return;
    }
    off_thread(move || unsafe {
        use windows::Win32::UI::Shell::{
            SHParseDisplayName, ShellExecuteExW, SEE_MASK_INVOKEIDLIST, SHELLEXECUTEINFOW,
        };
        let name = HSTRING::from(path.as_str());
        if path.starts_with("shell:AppsFolder") {
            let mut id = std::ptr::null_mut();
            if SHParseDisplayName(&name, None, &mut id, 0, None).is_ok() && !id.is_null() {
                let mut exec = SHELLEXECUTEINFOW {
                    cbSize: std::mem::size_of::<SHELLEXECUTEINFOW>() as u32,
                    fMask: SEE_MASK_INVOKEIDLIST,
                    lpIDList: id.cast(),
                    nShow: SW_SHOWNORMAL.0,
                    ..Default::default()
                };
                let done = ShellExecuteExW(&mut exec).is_ok();
                windows::Win32::System::Com::CoTaskMemFree(Some(id.cast()));
                if done {
                    return;
                }
            }
        }
        let result = ShellExecuteW(None, None, &name, None, None, SW_SHOWNORMAL);
        if result.0 as isize <= 32 {
            crate::log::line("launch", &format!("Shell error {}", result.0 as isize));
            if path.starts_with("shell:AppsFolder") {
                explorer(Some(path));
            }
        }
    });
}

pub fn explorer(folder: Option<String>) {
    off_thread(move || {
        let exe = system_tool("explorer.exe");
        let target = folder.as_deref().unwrap_or("shell:MyComputerFolder");
        if let Err(e) = std::process::Command::new(&exe).arg(target).spawn() {
            crate::log::line("explorer", &e.to_string());
            unsafe {
                ShellExecuteW(
                    None,
                    w!("open"),
                    &HSTRING::from(target),
                    None,
                    None,
                    SW_SHOWNORMAL,
                );
            }
        }
    });
}

pub fn is_start_open() -> bool {
    let mut pid = 0u32;
    unsafe {
        let fg = GetForegroundWindow();
        if fg.0.is_null() {
            return false;
        }
        GetWindowThreadProcessId(fg, Some(&mut pid));
    }
    let Some(path) = crate::wins::enumerate::exe_path_of_pid(pid) else {
        return false;
    };
    let file = path.rsplit('\\').next().unwrap_or("").to_lowercase();
    file == "startmenuexperiencehost.exe" || file == "searchhost.exe"
}

fn tap(vk: windows::Win32::UI::Input::KeyboardAndMouse::VIRTUAL_KEY) {
    let key = |flags| INPUT {
        r#type: INPUT_KEYBOARD,
        Anonymous: INPUT_0 {
            ki: KEYBDINPUT {
                wVk: vk,
                wScan: 0,
                dwFlags: flags,
                time: 0,
                dwExtraInfo: 0,
            },
        },
    };
    let seq = [key(Default::default()), key(KEYEVENTF_KEYUP)];
    unsafe {
        SendInput(&seq, std::mem::size_of::<INPUT>() as i32);
    }
}

pub fn toggle_start(was_open_at_press: bool) {
    if is_start_open() {
        tap(VK_ESCAPE);
    } else if !was_open_at_press {
        unsafe {
            if let Ok(tray) = FindWindowW(w!("Shell_TrayWnd"), None) {
                let _ = PostMessageW(
                    Some(tray),
                    WM_SYSCOMMAND,
                    WPARAM(SC_TASKLIST as usize),
                    LPARAM(0),
                );
            }
        }
    }
}

pub fn properties(path: &str) -> bool {
    use windows::Win32::UI::Shell::{ShellExecuteExW, SEE_MASK_INVOKEIDLIST, SHELLEXECUTEINFOW};
    let file = HSTRING::from(path);
    let mut info = SHELLEXECUTEINFOW {
        cbSize: std::mem::size_of::<SHELLEXECUTEINFOW>() as u32,
        fMask: SEE_MASK_INVOKEIDLIST,
        lpVerb: w!("properties"),
        lpFile: windows::core::PCWSTR(file.as_ptr()),
        nShow: SW_SHOWNORMAL.0,
        ..Default::default()
    };
    unsafe { ShellExecuteExW(&mut info).is_ok() }
}

pub fn run_visible(file: &str, params: &str) -> bool {
    use windows::Win32::System::Com::{
        CoInitializeEx, COINIT_APARTMENTTHREADED, COINIT_DISABLE_OLE1DDE,
    };
    unsafe {
        let _ = CoInitializeEx(None, COINIT_APARTMENTTHREADED | COINIT_DISABLE_OLE1DDE);
        let r = ShellExecuteW(
            None,
            w!("open"),
            &HSTRING::from(file),
            &HSTRING::from(params),
            None,
            SW_SHOWNORMAL,
        );
        r.0 as isize > 32
    }
}

pub fn show(file: &str, params: &str) {
    let file = system_tool(file);
    let params = params.to_string();
    off_thread(move || unsafe {
        let r = ShellExecuteW(
            None,
            w!("open"),
            &HSTRING::from(file.as_str()),
            &HSTRING::from(params.as_str()),
            None,
            SW_SHOWNORMAL,
        );
        if r.0 as isize <= 32 {
            crate::log::line(
                "launch",
                &format!("{file} gagal dibuka (kode {})", r.0 as isize),
            );
        }
    });
}

pub fn run(file: &str, params: &str) {
    let file = system_tool(file);
    let params = params.to_string();
    off_thread(move || unsafe {
        ShellExecuteW(
            None,
            w!("open"),
            &HSTRING::from(file.as_str()),
            &HSTRING::from(params.as_str()),
            None,
            windows::Win32::UI::WindowsAndMessaging::SW_HIDE,
        );
    });
}

fn system_tool(file: &str) -> String {
    if file.contains(['\\', '/', ':']) {
        return file.to_string();
    }
    if let Some(root) = std::env::var_os("SystemRoot") {
        if file.eq_ignore_ascii_case("explorer.exe") {
            return std::path::Path::new(&root)
                .join(file)
                .to_string_lossy()
                .into_owned();
        }
        let p = std::path::Path::new(&root).join("System32").join(file);
        if p.is_file() {
            return p.to_string_lossy().to_string();
        }
    }
    file.to_string()
}

#[cfg(test)]
mod tests {
    use super::system_tool;

    #[test]
    fn explorer_uses_windows_directory() {
        let root = std::env::var_os("SystemRoot").unwrap();
        assert_eq!(
            std::path::PathBuf::from(system_tool("explorer.exe")),
            std::path::PathBuf::from(root).join("explorer.exe")
        );
    }
    #[test]
    fn bare_tools_resolve_to_system32() {
        let p = system_tool("rundll32.exe");
        assert!(p.to_lowercase().ends_with("system32\\rundll32.exe"), "{p}");
        assert_eq!(system_tool("C:\\x\\y.exe"), "C:\\x\\y.exe");
        assert_eq!(system_tool("tidak-ada-xyz.exe"), "tidak-ada-xyz.exe");
    }
}
