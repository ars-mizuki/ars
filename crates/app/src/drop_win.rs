use crate::prefs::{get, tr};
use nacre_platform::sendsrv::{Progress, Server};
use std::cell::RefCell;
use windows::core::{w, HSTRING};
use windows::Win32::{
    Foundation::*,
    Graphics::Gdi::*,
    System::LibraryLoader::GetModuleHandleW,
    UI::{
        Controls::*,
        Shell::{DragAcceptFiles, DragFinish, DragQueryFileW, HDROP},
        WindowsAndMessaging::*,
    },
};

pub fn offer() {
    let buttons = [
        TASKDIALOG_BUTTON {
            nButtonID: 101,
            pszButtonText: w!("Install"),
        },
        TASKDIALOG_BUTTON {
            nButtonID: 102,
            pszButtonText: w!("Maybe Later"),
        },
    ];
    let cfg = TASKDIALOGCONFIG {
 cbSize: std::mem::size_of::<TASKDIALOGCONFIG>() as u32,
 pszWindowTitle: w!("ARS"),
 pszMainInstruction: w!("Install ARS Drop?"),
 pszContent: w!("Share selected files on a trusted local network via QR. You can change this later in Settings."),
 pButtons: buttons.as_ptr(),
 cButtons: 2,
 nDefaultButton: 102,
 dwFlags: TDF_ALLOW_DIALOG_CANCELLATION,
 ..Default::default()
};
    let mut choice = 0;
    unsafe {
        let _ = TaskDialogIndirect(&cfg, Some(&mut choice), None, None);
    }
    crate::prefs::update(|s| {
        s.notch_send = choice == 101;
        s.drop_asked = true;
    });
}
pub fn confirm(paths: &[String]) -> bool {
    if paths.is_empty() {
        return false;
    }
    let names = paths.iter().take(8).cloned().collect::<Vec<_>>().join("\n");
    let msg = format!(
        "{} ({})\n\n{}{}",
        tr("Bagikan berkas ini di LAN?"),
        paths.len(),
        names,
        if paths.len() > 8 { "\n…" } else { "" }
    );
    unsafe {
        MessageBoxW(
            None,
            &HSTRING::from(msg),
            w!("ARS Drop · HTTP"),
            MB_YESNO | MB_DEFBUTTON2 | MB_TOPMOST,
        ) == IDYES
    }
}
struct Transfer {
    server: Server,
    qr: nacre_core::qr::Matrix,
    progress: Progress,
}
thread_local! {
    static WINDOW:std::cell::Cell<HWND>=const{std::cell::Cell::new(HWND(std::ptr::null_mut()))};
    static ACTIVE:RefCell<Option<Transfer>>=const{RefCell::new(None)};
}
const PROGRESS: u32 = WM_APP + 190;
pub fn close() {
    let h = WINDOW.get();
    if !h.is_invalid() {
        unsafe {
            let _ = DestroyWindow(h);
        }
    }
}
pub fn open() {
    if !get().notch_send {
        return;
    }
    unsafe {
        let h = WINDOW.get();
        if !h.is_invalid() {
            let _ = SetForegroundWindow(h);
            return;
        }
        let hi: HINSTANCE = GetModuleHandleW(None).unwrap_or_default().into();
        let class = w!("ARS.Drop");
        RegisterClassW(&WNDCLASSW {
            lpfnWndProc: Some(proc),
            hInstance: hi,
            lpszClassName: class,
            hCursor: LoadCursorW(None, IDC_ARROW).unwrap_or_default(),
            hbrBackground: GetSysColorBrush(COLOR_WINDOW),
            ..Default::default()
        });
        let dpi = windows::Win32::UI::HiDpi::GetDpiForSystem() as i32;
        let (width, height) = (380 * dpi / 96, 430 * dpi / 96);
        if let Ok(h) = CreateWindowExW(
            WS_EX_TOPMOST,
            class,
            w!("ARS Drop"),
            WS_CAPTION | WS_SYSMENU | WS_VISIBLE,
            (GetSystemMetrics(SM_CXSCREEN) - width) / 2,
            (GetSystemMetrics(SM_CYSCREEN) - height) / 2,
            width,
            height,
            None,
            None,
            Some(hi),
            None,
        ) {
            WINDOW.set(h);
            DragAcceptFiles(h, true);
        }
    }
}
fn send(h: HWND, paths: Vec<String>) {
    if !get().notch_send || !confirm(&paths) || WINDOW.get() != h {
        return;
    }
    let raw = h.0 as isize;
    let result = nacre_platform::sendsrv::start(&paths, get().lang, move || unsafe {
        let _ = PostMessageW(Some(HWND(raw as *mut _)), PROGRESS, WPARAM(0), LPARAM(0));
    });
    match result {
        Ok(server) => {
            if let Some(qr) = nacre_core::qr::encode(&server.url) {
                ACTIVE.replace(Some(Transfer {
                    server,
                    qr,
                    progress: Progress::default(),
                }));
                unsafe {
                    SetTimer(Some(h), 1, 600_000, None);
                    let _ = InvalidateRect(Some(h), None, true);
                }
            }
        }
        Err(e) => unsafe {
            let _ = MessageBoxW(Some(h), &HSTRING::from(e), w!("ARS Drop"), MB_ICONERROR);
        },
    }
}
unsafe extern "system" fn proc(h: HWND, msg: u32, wp: WPARAM, lp: LPARAM) -> LRESULT {
    match msg {
        WM_DESTROY => {
            ACTIVE.replace(None);
            WINDOW.set(HWND::default());
        }
        WM_TIMER => close(),
        WM_DROPFILES => {
            let drop = HDROP(wp.0 as *mut _);
            let mut paths = Vec::new();
            for i in 0..DragQueryFileW(drop, u32::MAX, None) {
                let mut buf = vec![0u16; DragQueryFileW(drop, i, None) as usize + 1];
                let n = DragQueryFileW(drop, i, Some(&mut buf)) as usize;
                if let Ok(path) = String::from_utf16(&buf[..n]) {
                    paths.push(path);
                }
            }
            DragFinish(drop);
            send(h, paths);
        }
        WM_LBUTTONUP | WM_KEYDOWN if msg == WM_LBUTTONUP || wp.0 == 13 || wp.0 == 27 => {
            if msg == WM_KEYDOWN && wp.0 == 27 {
                close();
            } else if ACTIVE.with_borrow(Option::is_some) {
                let mut rect = RECT::default();
                let _ = GetClientRect(h, &mut rect);
                if msg == WM_KEYDOWN || ((lp.0 >> 16) as i16 as i32) > rect.bottom * 86 / 100 {
                    close();
                }
            } else if let Some(path) =
                nacre_platform::pick::open_file("ARS Drop", &[("Files", "*.*")])
            {
                send(h, vec![path]);
            }
        }
        PROGRESS => {
            ACTIVE.with_borrow_mut(|state| {
                if let Some(t) = state {
                    while let Ok(p) = t.server.progress.try_recv() {
                        t.progress = p;
                    }
                }
            });
            let _ = InvalidateRect(Some(h), None, false);
        }
        WM_PAINT => {
            let mut ps = PAINTSTRUCT::default();
            let dc = BeginPaint(h, &mut ps);
            let mut r = RECT::default();
            let _ = GetClientRect(h, &mut r);
            let (w, height) = (r.right, r.bottom);
            FillRect(dc, &r, HBRUSH(GetStockObject(WHITE_BRUSH).0));
            let text = |s: &str, y: i32| {
                let mut rect = RECT {
                    top: y,
                    left: 0,
                    right: w,
                    bottom: height,
                };
                DrawTextW(
                    dc,
                    &mut s.encode_utf16().collect::<Vec<u16>>(),
                    &mut rect,
                    DT_CENTER | DT_NOPREFIX | DT_SINGLELINE,
                );
            };
            ACTIVE.with_borrow(|state| {
                if let Some(t) = state {
                    let n = t.qr.size as i32;
                    let step = (w.min(height * 3 / 4) / (n + 8)).max(1);
                    let left = (w - step * n) / 2;
                    let top = (height * 3 / 4 - step * n) / 2;
                    let black = HBRUSH(GetStockObject(BLACK_BRUSH).0);
                    for y in 0..n {
                        for x in 0..n {
                            if t.qr.get(x as usize, y as usize) {
                                let (l, b) = (left + x * step, top + y * step);
                                FillRect(
                                    dc,
                                    &RECT {
                                        left: l,
                                        top: b,
                                        right: l + step,
                                        bottom: b + step,
                                    },
                                    black,
                                );
                            }
                        }
                    }
                    let p = t.progress;
                    let fraction = nacre_core::notch::send::fraction(p.sent, p.total);
                    text(
                        &format!(
                            "Wi-Fi  ·  {:.0}%  ·  {} / {} B",
                            100. * fraction,
                            p.sent,
                            p.total
                        ),
                        height * 3 / 4,
                    );
                    FillRect(
                        dc,
                        &RECT {
                            left: w / 10,
                            right: w / 10 + (w as f32 * 0.8 * fraction) as i32,
                            top: height * 84 / 100,
                            bottom: height * 84 / 100 + 4,
                        },
                        GetSysColorBrush(COLOR_HIGHLIGHT),
                    );
                    text(tr("Batalkan"), height * 9 / 10);
                } else {
                    text("ARS Drop  ·  Wi-Fi", height * 4 / 10);
                    text(tr("Pilih berkas atau seret ke sini"), height / 2);
                }
            });
            let _ = EndPaint(h, &ps);
        }
        _ => return DefWindowProcW(h, msg, wp, lp),
    }
    LRESULT(0)
}
