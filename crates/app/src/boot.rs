//! First frame uses only User32 and GDI. No CLR, file reads or compositor setup.
use std::{
    sync::atomic::{AtomicBool, Ordering},
    time::Instant,
};
use windows::{
    core::{w, HSTRING},
    Win32::{
        Foundation::*,
        Graphics::Gdi::*,
        System::{
            LibraryLoader::GetModuleHandleW,
            Threading::{CreateEventW, WaitForSingleObject},
        },
        UI::WindowsAndMessaging::*,
    },
};

pub const OFFER: u32 = WM_APP + 192;
pub const SHELL_READY: u32 = WM_APP + 191;
static READY: AtomicBool = AtomicBool::new(false);
static ISLAND: AtomicBool = AtomicBool::new(false);
static REDUCED: AtomicBool = AtomicBool::new(false);
pub fn ready() {
    READY.store(true, Ordering::Release);
}
pub fn configure(island: bool, reduced: bool) {
    ISLAND.store(island, Ordering::Release);
    REDUCED.store(reduced, Ordering::Release);
}

pub fn start() -> Option<std::thread::JoinHandle<()>> {
    // Create before spawning the island so that its first paint cannot race the listener.
    let name = HSTRING::from(format!("Local\\ARS.Island.{}", std::process::id()));
    let event = unsafe { CreateEventW(None, true, false, &name) }
        .ok()
        .map(|h| {
            use std::os::windows::io::{FromRawHandle, OwnedHandle};
            unsafe { OwnedHandle::from_raw_handle(h.0) }
        });
    std::thread::Builder::new()
        .name("ars-intro".into())
        .spawn(move || {
            use std::os::windows::io::AsRawHandle;
            let h = event.as_ref().map(|e| HANDLE(e.as_raw_handle()));
            unsafe { run(h) }
        })
        .ok()
}

fn can_reveal(shell: bool, island: bool, painted: bool, waiting: u128) -> bool {
    shell && (!island || painted || waiting >= 8000)
}

unsafe fn run(event: Option<HANDLE>) {
    let class = w!("ARS.Startup");
    let Ok(module) = GetModuleHandleW(None) else {
        return;
    };
    let instance = HINSTANCE(module.0);
    let wc = WNDCLASSW {
        lpfnWndProc: Some(proc),
        hInstance: instance,
        lpszClassName: class,
        hbrBackground: HBRUSH(GetStockObject(BLACK_BRUSH).0),
        ..Default::default()
    };
    if RegisterClassW(&wc) == 0 {
        return;
    }
    let Ok(hwnd) = CreateWindowExW(
        WS_EX_TOOLWINDOW | WS_EX_TOPMOST | WS_EX_LAYERED,
        class,
        w!("ARS"),
        WS_POPUP,
        GetSystemMetrics(SM_XVIRTUALSCREEN),
        GetSystemMetrics(SM_YVIRTUALSCREEN),
        GetSystemMetrics(SM_CXVIRTUALSCREEN),
        GetSystemMetrics(SM_CYVIRTUALSCREEN),
        None,
        None,
        Some(instance),
        None,
    ) else {
        return;
    };
    let begin = Instant::now();
    let _ = SetLayeredWindowAttributes(hwnd, COLORREF(0), 255, LWA_ALPHA);
    let _ = ShowWindow(hwnd, SW_SHOW);
    let _ = UpdateWindow(hwnd);
    let _ = GdiFlush();

    if SetTimer(Some(hwnd), 1, 16, None) == 0 {
        let _ = DestroyWindow(hwnd);
        return;
    }
    let mut msg = MSG::default();
    let mut fade = None;
    let mut shell_at = None;
    let mut next_raise = 0;
    while GetMessageW(&mut msg, None, 0, 0).0 > 0 {
        if msg.message == WM_TIMER {
            let ms = begin.elapsed().as_millis();
            let shell = READY.load(Ordering::Acquire);
            if shell {
                shell_at.get_or_insert(ms);
            }
            let painted = event.is_none_or(|h| WaitForSingleObject(h, 0) == WAIT_OBJECT_0);
            let reduced = REDUCED.load(Ordering::Acquire);
            let show = can_reveal(
                shell,
                ISLAND.load(Ordering::Acquire),
                painted,
                ms - shell_at.unwrap_or(ms),
            );
            if ms >= 30000 || (reduced && show) {
                break;
            }
            if fade.is_none() && (ms >= next_raise || show) {
                // Shell surfaces are also topmost and are created during this interval.
                let _ = SetWindowPos(
                    hwnd,
                    Some(HWND_TOPMOST),
                    0,
                    0,
                    0,
                    0,
                    SWP_NOACTIVATE | SWP_NOMOVE | SWP_NOSIZE,
                );
                next_raise = ms + 100;
            }
            if show {
                let dt = ms - *fade.get_or_insert(ms);
                if dt >= 220 {
                    break;
                }
                let _ = SetLayeredWindowAttributes(
                    hwnd,
                    COLORREF(0),
                    (255 - dt * 255 / 220) as u8,
                    LWA_ALPHA,
                );
            }
            if !reduced {
                SetWindowLongPtrW(hwnd, GWLP_USERDATA, if show { -1 } else { ms as isize });
                let _ = InvalidateRect(Some(hwnd), Some(&tile()), false);
            }
        } else {
            DispatchMessageW(&msg);
        }
    }
    let _ = DestroyWindow(hwnd);
}

unsafe fn tile() -> RECT {
    let w = GetSystemMetrics(SM_CXSCREEN);
    let h = GetSystemMetrics(SM_CYSCREEN);
    let k = (w / 6).min(h / 4).clamp(140, 600);
    let left = w / 2 - GetSystemMetrics(SM_XVIRTUALSCREEN) - k / 2;
    let top = h / 2 - GetSystemMetrics(SM_YVIRTUALSCREEN) - k / 2;
    RECT {
        left,
        top,
        right: left + k,
        bottom: top + k,
    }
}

// Owned by the splash thread. Reuse its back buffer until the window closes.
struct Tile {
    dc: HDC,
    bitmap: HBITMAP,
    previous: HGDIOBJ,
    pens: [HPEN; 3],
}
impl Tile {
    unsafe fn new(screen: HDC) -> Self {
        let dc = CreateCompatibleDC(Some(screen));
        let bitmap = CreateCompatibleBitmap(screen, 500, 500);
        let previous = SelectObject(dc, HGDIOBJ(bitmap.0));
        let pens = [
            CreatePen(PS_SOLID, 20, COLORREF(0xfff6ed)),
            CreatePen(PS_SOLID, 10, COLORREF(0x443b36)),
            CreatePen(PS_SOLID, 10, COLORREF(0xffffff)),
        ];
        Self {
            dc,
            bitmap,
            previous,
            pens,
        }
    }
}
impl Drop for Tile {
    fn drop(&mut self) {
        unsafe {
            SelectObject(self.dc, self.previous);
            for pen in self.pens {
                let _ = DeleteObject(HGDIOBJ(pen.0));
            }
            let _ = DeleteObject(HGDIOBJ(self.bitmap.0));
            let _ = DeleteDC(self.dc);
        }
    }
}
thread_local! {static BUFFER:std::cell::OnceCell<Tile>=const{std::cell::OnceCell::new()};}

unsafe extern "system" fn proc(hwnd: HWND, m: u32, wp: WPARAM, lp: LPARAM) -> LRESULT {
    match m {
        WM_PAINT => {
            let mut ps = PAINTSTRUCT::default();
            let dc = BeginPaint(hwnd, &mut ps);
            let r = tile();
            let ms = GetWindowLongPtrW(hwnd, GWLP_USERDATA);
            let t = ms.max(0) as f32 / 1000.;
            let f = if ms < 0 {
                1.
            } else {
                1. - 0.35 * (-8. * t).exp()
            };
            let end = if ms < 0 {
                416
            } else {
                90 + (300. * (1. - (-2.2 * t).exp())) as i32
            };
            // Supersample only the small logo tile, not the virtual desktop.
            BUFFER.with(|cache| {
                let tile = cache.get_or_init(|| Tile::new(dc));
                let buf = tile.dc;
                let _ = PatBlt(buf, 0, 0, 500, 500, BLACKNESS);
                let pt = |x, y| POINT { x, y };
                let draw = |i: usize, path: &[POINT]| {
                    let prev = SelectObject(buf, HGDIOBJ(tile.pens[i].0));
                    let _ = Polyline(buf, path);
                    SelectObject(buf, prev);
                };
                draw(
                    0,
                    &[pt(164, 275), pt(250, 275 - (152. * f) as i32), pt(336, 275)],
                );
                draw(0, &[pt(224, 229), pt(250, 275), pt(276, 229)]);
                draw(1, &[pt(84, 400), pt(416, 400)]);
                draw(2, &[pt(84, 400), pt(end, 400)]);
                SetStretchBltMode(dc, HALFTONE);
                let drawn = StretchBlt(
                    dc,
                    r.left,
                    r.top,
                    r.right - r.left,
                    r.bottom - r.top,
                    Some(buf),
                    0,
                    0,
                    500,
                    500,
                    SRCCOPY,
                );
                if drawn.as_bool() {
                    PAINTED.store(true, Ordering::Release);
                }
            });
            let _ = EndPaint(hwnd, &ps);
            LRESULT(0)
        }
        WM_DISPLAYCHANGE => {
            let _ = SetWindowPos(
                hwnd,
                Some(HWND_TOPMOST),
                GetSystemMetrics(SM_XVIRTUALSCREEN),
                GetSystemMetrics(SM_YVIRTUALSCREEN),
                GetSystemMetrics(SM_CXVIRTUALSCREEN),
                GetSystemMetrics(SM_CYVIRTUALSCREEN),
                SWP_NOACTIVATE,
            );
            let _ = InvalidateRect(Some(hwnd), None, true);
            LRESULT(0)
        }
        WM_CLOSE => {
            PostQuitMessage(0);
            LRESULT(0)
        }
        WM_KEYDOWN if wp.0 == 27 => {
            PostQuitMessage(0);
            LRESULT(0)
        }
        _ => DefWindowProcW(hwnd, m, wp, lp),
    }
}
#[test]
fn handoff_requires_shell_and_optional_island() {
    assert!(!can_reveal(false, true, true, 9000));
    assert!(!can_reveal(true, true, false, 7999));
    assert!(can_reveal(true, true, true, 0));
    assert!(can_reveal(true, false, false, 0));
    assert!(can_reveal(true, true, false, 8000));
}

static PAINTED: AtomicBool = AtomicBool::new(false);
// Installer smoke test: no shell takeover, tray, or preference changes.
pub fn probe() {
    configure(true, false);
    let Some(thread) = start() else {
        std::process::exit(2)
    };
    let start = Instant::now();
    while !PAINTED.load(Ordering::Acquire) && start.elapsed().as_secs() < 5 {
        std::thread::sleep(std::time::Duration::from_millis(5));
    }
    if !PAINTED.load(Ordering::Acquire) || thread.is_finished() {
        std::process::exit(3)
    }
    ready();
    // Hold the island gate past the normal fade duration, then simulate its first paint.
    std::thread::sleep(std::time::Duration::from_millis(400));
    if thread.is_finished() {
        std::process::exit(5)
    }
    unsafe {
        use windows::Win32::System::Threading::{OpenEventW, SetEvent, EVENT_MODIFY_STATE};
        let name = HSTRING::from(format!("Local\\ARS.Island.{}", std::process::id()));
        let Ok(h) = OpenEventW(EVENT_MODIFY_STATE, false, &name) else {
            std::process::exit(6)
        };
        let _ = SetEvent(h);
        let _ = CloseHandle(h);
    }
    if thread.join().is_err() || start.elapsed().as_secs() >= 7 {
        std::process::exit(4)
    }
}
