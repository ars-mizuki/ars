use windows::Win32::Foundation::{HWND, LPARAM, WPARAM};
use windows::Win32::UI::WindowsAndMessaging::{
    BringWindowToTop, FlashWindow, GetAncestor, GetForegroundWindow, GetLastActivePopup,
    IsHungAppWindow, IsIconic, IsWindow, IsWindowVisible, PostMessageW, SetForegroundWindow,
    ShowWindow, ShowWindowAsync, GA_ROOTOWNER, SW_MINIMIZE, SW_RESTORE, SW_SHOW, WM_CLOSE,
};

pub fn is_flyout_host(exe: &str) -> bool {
    exe.rsplit(['\\', '/'])
        .next()
        .is_some_and(|n| n.eq_ignore_ascii_case("ShellExperienceHost.exe"))
}

pub fn shell_flyout_in_front() -> bool {
    unsafe {
        let fg = GetForegroundWindow();
        if fg.0.is_null() {
            return false;
        }
        let mut pid = 0u32;
        windows::Win32::UI::WindowsAndMessaging::GetWindowThreadProcessId(fg, Some(&mut pid));
        pid != 0 && super::enumerate::exe_path_of_pid(pid).is_some_and(|p| is_flyout_host(&p))
    }
}

pub fn dismiss_shell_flyout() -> bool {
    if shell_flyout_in_front() {
        crate::keys::chord(&[0x1B]);
        return true;
    }
    false
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn minimized_window_returns_after_switching_to_another_window() {
        use windows::core::w;
        use windows::Win32::UI::Input::KeyboardAndMouse::GetActiveWindow;
        use windows::Win32::UI::WindowsAndMessaging::{
            CreateWindowExW, DestroyWindow, DispatchMessageW, PeekMessageW, MSG, PM_REMOVE,
            WS_OVERLAPPEDWINDOW, WS_VISIBLE,
        };
        struct TestWindow(HWND);
        impl Drop for TestWindow {
            fn drop(&mut self) {
                unsafe {
                    let _ = DestroyWindow(self.0);
                }
            }
        }
        let window = |x| {
            TestWindow(unsafe {
                CreateWindowExW(
                    Default::default(),
                    w!("STATIC"),
                    w!("ARS restore test"),
                    WS_OVERLAPPEDWINDOW | WS_VISIBLE,
                    x,
                    48,
                    200,
                    135,
                    None,
                    None,
                    None,
                    None,
                )
                .unwrap()
            })
        };
        let a = window(48);
        let target = a.0 .0 as isize;
        assert!(minimize(target));
        let mut msg = MSG::default();
        for _ in 0..100 {
            while unsafe { PeekMessageW(&mut msg, None, 0, 0, PM_REMOVE).as_bool() } {
                unsafe {
                    DispatchMessageW(&msg);
                }
            }
            if is_minimized(target) {
                break;
            }
            std::thread::sleep(std::time::Duration::from_millis(5));
        }
        assert!(is_minimized(target));
        let b = window(260);
        assert_eq!(unsafe { GetActiveWindow() }, b.0);
        assert!(is_minimized(target));
        // A repeated preview click must never reverse the restore.
        for _ in 0..2 {
            raise(target);
            assert_eq!(unsafe { GetActiveWindow() }, a.0);
            assert!(!is_minimized(target));
            assert!(!is_minimized(b.0 .0 as isize));
        }
        drop(a);
        assert!(!raise(target));
        assert!(!minimize(target));
    }

    #[test]
    fn only_the_windows_flyout_host_counts() {
        assert!(is_flyout_host(
            r"C:\Windows\SystemApps\ShellExperienceHost_cw5n1h2txyewy\ShellExperienceHost.exe"
        ));
        assert!(is_flyout_host("shellexperiencehost.exe"));
        assert!(!is_flyout_host(r"C:\Windows\explorer.exe"));
        assert!(!is_flyout_host(r"C:\Tools\NotShellExperienceHost.exe"));
        assert!(!is_flyout_host(""));
    }
}

fn h(x: isize) -> HWND {
    HWND(x as *mut _)
}

pub fn is_alive(hwnd: isize) -> bool {
    unsafe { IsWindow(Some(h(hwnd))).as_bool() }
}

pub fn title(hwnd: isize) -> String {
    let mut buf = [0u16; 256];
    let n = unsafe { windows::Win32::UI::WindowsAndMessaging::GetWindowTextW(h(hwnd), &mut buf) };
    String::from_utf16_lossy(&buf[..n.max(0) as usize])
}

pub fn is_minimized(hwnd: isize) -> bool {
    unsafe { IsIconic(h(hwnd)).as_bool() }
}

pub fn foreground() -> isize {
    unsafe { GetForegroundWindow().0 as isize }
}

/// Only the main Dock icon toggles an already foreground single window.
/// Selecting a particular preview always brings it forward.
pub fn is_front(target: isize) -> bool {
    unsafe {
        let fg = GetForegroundWindow();
        target != 0
            && (fg == h(target) || (!fg.0.is_null() && GetAncestor(fg, GA_ROOTOWNER) == h(target)))
    }
}

pub fn minimize(target: isize) -> bool {
    if !is_alive(target) {
        return false;
    }
    if is_minimized(target) {
        return true;
    }
    // Let the owner process handle the operation without blocking the Dock.
    unsafe { ShowWindowAsync(h(target), SW_MINIMIZE).as_bool() }
}

/// Run in the user input handler, never from an animation timer. This is
/// idempotent even if Windows already restored the target after the click.
pub fn raise(target: isize) -> bool {
    unsafe {
        let hwnd = h(target);
        if !IsWindow(Some(hwnd)).as_bool() {
            return false;
        }
        let iconic = IsIconic(hwnd).as_bool();
        if IsHungAppWindow(hwnd).as_bool() {
            return ShowWindowAsync(hwnd, if iconic { SW_RESTORE } else { SW_SHOW }).as_bool();
        }
        if iconic {
            let _ = ShowWindow(hwnd, SW_RESTORE);
        } else if !IsWindowVisible(hwnd).as_bool() {
            let _ = ShowWindow(hwnd, SW_SHOW);
        }
        if IsIconic(hwnd).as_bool() {
            return ShowWindowAsync(hwnd, SW_RESTORE).as_bool();
        }
        // A disabled owner may be waiting for input in its modal dialog.
        let popup = GetLastActivePopup(hwnd);
        let active = if popup != hwnd
            && !popup.0.is_null()
            && IsWindowVisible(popup).as_bool()
            && GetAncestor(popup, GA_ROOTOWNER) == hwnd
            && !IsIconic(popup).as_bool()
        {
            popup
        } else {
            hwnd
        };
        if GetForegroundWindow() == active || SetForegroundWindow(active).as_bool() {
            return true;
        }
        let _ = BringWindowToTop(active);
        if is_front(target) || SetForegroundWindow(active).as_bool() {
            return true;
        }
        let _ = FlashWindow(hwnd, true);
        false
    }
}

pub fn request_close(hwnd: isize) {
    unsafe {
        let _ = PostMessageW(Some(h(hwnd)), WM_CLOSE, WPARAM(0), LPARAM(0));
    }
}

pub fn force_foreground(target: isize) -> bool {
    use windows::Win32::System::Threading::{AttachThreadInput, GetCurrentThreadId};
    use windows::Win32::UI::Input::KeyboardAndMouse::{
        keybd_event, KEYBD_EVENT_FLAGS, KEYEVENTF_KEYUP, VK_MENU,
    };
    use windows::Win32::UI::WindowsAndMessaging::GetWindowThreadProcessId;
    unsafe {
        let hwnd = h(target);
        if !IsWindow(Some(hwnd)).as_bool() {
            return false;
        }
        if !IsWindowVisible(hwnd).as_bool() {
            let _ = ShowWindow(hwnd, SW_SHOW);
        }
        if IsIconic(hwnd).as_bool() {
            let _ = ShowWindow(hwnd, SW_RESTORE);
        }
        if GetForegroundWindow() == hwnd {
            return true;
        }
        let fg = GetForegroundWindow();
        let (me, other) = (GetCurrentThreadId(), GetWindowThreadProcessId(fg, None));
        let attached = other != 0 && other != me && AttachThreadInput(me, other, true).as_bool();
        let _ = BringWindowToTop(hwnd);
        let mut ok = SetForegroundWindow(hwnd).as_bool() && GetForegroundWindow() == hwnd;
        if attached {
            let _ = AttachThreadInput(me, other, false);
        }
        if !ok {
            keybd_event(VK_MENU.0 as u8, 0, KEYBD_EVENT_FLAGS(0), 0);
            keybd_event(VK_MENU.0 as u8, 0, KEYEVENTF_KEYUP, 0);
            let _ = BringWindowToTop(hwnd);
            ok = SetForegroundWindow(hwnd).as_bool() && GetForegroundWindow() == hwnd;
        }
        if !ok {
            let _ = FlashWindow(hwnd, true);
        }
        ok
    }
}
