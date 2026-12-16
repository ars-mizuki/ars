use nacre_platform::hookthread::{HookThread, Kind};
use std::sync::{
    atomic::{AtomicIsize, Ordering},
    Mutex,
};
use windows::Win32::{
    Foundation::*,
    UI::{Input::KeyboardAndMouse::GetAsyncKeyState, WindowsAndMessaging::*},
};
static HOOK: Mutex<Option<HookThread>> = Mutex::new(None);
static TARGET: AtomicIsize = AtomicIsize::new(0);
thread_local! {static TAP:std::cell::Cell<Tap>=const{std::cell::Cell::new(Tap{held:0,solo:false})};}
#[derive(Default, Copy, Clone)]
struct Tap {
    held: u32,
    solo: bool,
}
impl Tap {
    fn update(&mut self, k: u32, down: bool, modified: bool) -> bool {
        if !matches!(k, 0x5b | 0x5c) {
            self.solo = false;
            return false;
        }
        let bit = 1 << (k - 0x5b);
        if down {
            if self.held & bit == 0 {
                self.solo = self.held == 0 && !modified;
                self.held |= bit;
            }
            false
        } else {
            let fire = self.solo && self.held == bit && !modified;
            self.held &= !bit;
            self.solo = false;
            fire
        }
    }
}
unsafe extern "system" fn proc(code: i32, wp: WPARAM, lp: LPARAM) -> LRESULT {
    if code >= 0 {
        let event = &*(lp.0 as *const KBDLLHOOKSTRUCT);
        if !event.flags.contains(LLKHF_INJECTED) {
            let vk = event.vkCode;
            let mods = matches!(vk, 0x5b | 0x5c)
                && [16, 17, 18, 1, 2].iter().any(|&k| GetAsyncKeyState(k) < 0);
            let mut tap = TAP.get();
            let fire = tap.update(vk, matches!(wp.0 as u32, WM_KEYDOWN | WM_SYSKEYDOWN), mods);
            TAP.set(tap);
            if fire && nacre_platform::keys::finish_win(vk as u16) {
                let _ = PostMessageW(
                    Some(HWND(TARGET.load(Ordering::Relaxed) as *mut _)),
                    WM_HOTKEY,
                    WPARAM(0),
                    LPARAM(0),
                );
                return LRESULT(1);
            }
        }
    }
    CallNextHookEx(None, code, wp, lp)
}
pub fn set(hwnd: Option<HWND>) {
    let mut hook = HOOK.lock().unwrap_or_else(|e| e.into_inner());
    if let Some(h) = hwnd {
        TARGET.store(h.0 as isize, Ordering::Relaxed);
        if hook.is_none() {
            *hook = HookThread::start(Kind::Keyboard, Some(proc));
        }
    } else {
        *hook = None;
    }
}
#[test]
fn only_bare_windows_taps() {
    let mut tap = Tap::default();
    for k in [91, 92] {
        assert!(!tap.update(k, true, false));
        assert!(!tap.update(k, true, false));
        assert!(tap.update(k, false, false));
        tap.update(k, true, false);
        tap.update(69, true, false);
        tap.update(69, false, false);
        assert!(!tap.update(k, false, false));
        tap.update(k, true, true);
        assert!(!tap.update(k, false, false));
    }
}
