#![windows_subsystem = "windows"]

mod boot;
mod companion;
mod context_menu;
mod controlcenter;
mod dock;
mod drop_win;
mod files;
mod fx;
mod hotcorners;
mod hud;
mod launchpad;
mod macshortcuts;
mod mainwin;
mod menubar;
mod menulogo;
mod mission;
mod motion;
mod netmenu;
mod notch;
mod paths;
mod popup;
mod prefs;
mod services;
mod settings_win;
mod single_instance;
mod spotlight;
mod stage;
mod strip;
mod switcher;
mod tasks;
mod themes;
mod topmost;
mod widgets;
mod wintap;

use nacre_core::visibility::policy::Mode;
use nacre_platform::{log, shell::taskbar};
use nacre_ui::glass::Tier;
use windows::core::{w, BOOL};
use windows::Win32::Foundation::HINSTANCE;
use windows::Win32::System::Console::{
    SetConsoleCtrlHandler, CTRL_BREAK_EVENT, CTRL_CLOSE_EVENT, CTRL_C_EVENT,
};
use windows::Win32::System::LibraryLoader::GetModuleHandleW;
use windows::Win32::UI::HiDpi::{
    SetProcessDpiAwarenessContext, DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2,
};
use windows::Win32::UI::WindowsAndMessaging::*;

struct Args {
    hide_taskbar: bool,
    demo_surface: bool,
    no_dock: bool,
    no_island: bool,
    no_hud: bool,
    appbar: bool,
    dock_mode: Option<Mode>,
    island_mode: Option<Mode>,
    keep_taskbar: bool,
    open_settings: bool,
    open_widgets: bool,
    add_app: Option<String>,
    set_icon: Option<(String, String)>,
    glass: Option<Tier>,
    exit_after: Option<u32>,
    after: Option<u32>,
}

fn flag_value(v: &[String], name: &str) -> Option<String> {
    v.iter()
        .position(|a| a == name)
        .and_then(|i| v.get(i + 1))
        .cloned()
}

fn parse_args() -> Args {
    let v: Vec<String> = std::env::args().skip(1).collect();
    Args {
        hide_taskbar: v.iter().any(|a| a == "--hide-taskbar"),
        demo_surface: v.iter().any(|a| a == "--demo-surface"),
        no_dock: v.iter().any(|a| a == "--no-dock"),
        no_island: v.iter().any(|a| a == "--no-island"),
        no_hud: v.iter().any(|a| a == "--no-hud"),
        appbar: v.iter().any(|a| a == "--appbar"),
        island_mode: flag_value(&v, "--island-mode").and_then(|s| Mode::parse(&s)),
        dock_mode: flag_value(&v, "--dock-mode").and_then(|s| Mode::parse(&s)),
        add_app: flag_value(&v, "--add-app"),
        set_icon: v
            .iter()
            .position(|a| a == "--set-icon")
            .and_then(|i| Some((v.get(i + 1)?.clone(), v.get(i + 2)?.clone()))),
        open_settings: v.iter().any(|a| a == "--open-settings"),
        open_widgets: v.iter().any(|a| a == "--open-widgets"),
        keep_taskbar: v.iter().any(|a| a == "--keep-taskbar"),
        glass: flag_value(&v, "--glass").and_then(|s| match s.as_str() {
            "full" => Some(Tier::Full),
            "light" => Some(Tier::Light),
            "solid" => Some(Tier::Solid),
            _ => None,
        }),
        exit_after: v
            .iter()
            .position(|a| a == "--exit-after")
            .and_then(|i| v.get(i + 1))
            .and_then(|s| s.parse().ok()),
        after: flag_value(&v, "--after").and_then(|s| s.parse().ok()),
    }
}

fn release_all(why: &str) {
    log::line("exit", why);
    nacre_platform::shell::appbar::release();
    log::line("exit", "appbar ok");
    nacre_platform::brightness::restore();
    fx::restore_all();
    log::line("exit", "fx ok");
    taskbar::restore();
    log::line("exit", "taskbar ok");
}

unsafe extern "system" fn ctrl_handler(t: u32) -> BOOL {
    if t == CTRL_C_EVENT || t == CTRL_BREAK_EVENT || t == CTRL_CLOSE_EVENT {
        release_all("ctrl-handler");
    }
    BOOL(0)
}

struct ExitGuard;
impl Drop for ExitGuard {
    fn drop(&mut self) {
        release_all("drop");
    }
}

fn main() {
    if std::env::args_os().nth(1).as_deref() == Some(std::ffi::OsStr::new("--ars-guard")) {
        return nacre_platform::shell::recovery::run(std::env::args_os().skip(2));
    }
    let args = parse_args();
    unsafe {
        let _ = SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
    }
    if std::env::args_os().nth(1).as_deref() == Some(std::ffi::OsStr::new("--files")) {
        return files::run();
    }
    if std::env::args_os().nth(1).as_deref() == Some(std::ffi::OsStr::new("--register-login")) {
        if let Ok(exe) = std::env::current_exe() {
            prefs::init();
            if nacre_platform::startup::set(true, &exe).is_ok() {
                prefs::update(|s| s.autostart = true);
                return;
            }
        }
        std::process::exit(1);
    }
    if std::env::args_os().nth(1).as_deref() == Some(std::ffi::OsStr::new("--test-intro")) {
        return boot::probe();
    }
    if let Some(pid) = args.after {
        let mut waited = 0;
        while waited < 150 && nacre_platform::process::is_alive(pid) {
            std::thread::sleep(std::time::Duration::from_millis(100));
            waited += 1;
        }
        log::line(
            "start",
            &format!("menunggu proses {pid} selesai: {} ms", waited * 100),
        );
    }

    let mut tries = if args.after.is_some() { 25 } else { 1 };
    let (mutex, event) = loop {
        tries -= 1;
        match single_instance::acquire() {
            single_instance::Role::Primary(m, e) => break (m, e),
            single_instance::Role::Secondary if tries > 0 => {
                std::thread::sleep(std::time::Duration::from_millis(200))
            }
            single_instance::Role::Secondary => return,
        }
    };
    let _keep = mutex;
    let intro = if args.exit_after.is_none() && !args.open_settings && args.after.is_none() {
        boot::start()
    } else {
        None
    };
    log::init(paths::log());
    log::line(
        "start",
        &format!("hide={} demo={}", args.hide_taskbar, args.demo_surface),
    );

    taskbar::recover_leftover(&paths::marker());

    std::panic::set_hook(Box::new(|info| {
        log::line("panic", &info.to_string());
        release_all("panic");
    }));
    unsafe {
        let _ = SetConsoleCtrlHandler(Some(ctrl_handler), true);
    }
    let _exit = ExitGuard;

    unsafe {
        let _ = windows::Win32::System::Com::CoInitializeEx(
            None,
            windows::Win32::System::Com::COINIT_APARTMENTTHREADED,
        );
    }

    prefs::init();
    nacre_platform::text::prefer(prefs::get().font.faces());
    let pref = prefs::get();
    let island = !args.no_island && pref.dynamic && pref.notch_enabled;
    boot::configure(island, pref.reduce_motion);
    if island {
        companion::launch(false);
    }
    let host = match nacre_ui::host::Host::new() {
        Ok(h) => h,
        Err(e) => {
            log::line("host", &format!("gagal: {e}"));
            return;
        }
    };

    let Ok(main_hwnd) = mainwin::create() else {
        return;
    };
    mainwin::set_compositor(&host.compositor);
    mainwin::watch_displays(main_hwnd);
    single_instance::listen(event, main_hwnd);
    mainwin::add_tray(main_hwnd);
    if let Some(s) = args.exit_after {
        mainwin::set_exit_timer(main_hwnd, s);
    }
    mainwin::set_test_block(main_hwnd);

    if !args.no_dock {
        let created = dock::Dock::create(
            &host,
            main_hwnd,
            dock::Options {
                appbar: args.appbar || (args.dock_mode.is_none() && pref.dock.reserves()),
                mode: args.dock_mode.unwrap_or(pref.dock.mode()),
                glass: args.glass,
            },
        );
        match created {
            Ok(h) => dock::cli_commands(h, args.add_app.clone(), args.set_icon.clone()),
            Err(e) => log::line("dock", &format!("gagal dibuat: {e}")),
        }
    }

    if !args.no_island && !pref.dynamic {
        if let Err(e) = notch::Notch::create(
            &host,
            notch::Options {
                glass: args.glass,
                mode: args.island_mode.unwrap_or(pref.notch.mode()),
                reserve: args.island_mode.is_none() && pref.notch.reserves(),
            },
        ) {
            log::line("notch", &format!("gagal dibuat: {e}"));
        }
    }

    if args.open_settings {
        settings_win::open(&host.compositor);
    }
    if let Err(e) = mission::init(&host.compositor) {
        log::line("mission", &format!("gagal: {e}"));
    }
    if let Err(e) = launchpad::init(&host.compositor) {
        log::line("launchpad", &format!("gagal: {e}"));
    }
    if nacre_platform::cursors::recover_leftover(&paths::config_dir().join("cursors_replaced.flag"))
    {
        log::line("cursor", "kursor sistem dipulihkan");
    }
    if let Err(e) = macshortcuts::init() {
        log::line("macshortcuts", &format!("gagal: {e}"));
    }
    nacre_platform::clipboard::set_store(paths::config_dir());
    if let Err(e) = nacre_platform::clipboard::init() {
        log::line("clipboard", &format!("gagal: {e}"));
    }
    if let Err(e) = spotlight::init(&host.compositor) {
        log::line("spotlight", &format!("gagal: {e}"));
    }

    if let Err(e) = stage::init(&host.compositor) {
        log::line("stage", &format!("gagal: {e}"));
    }
    if let Err(e) = controlcenter::init(&host.compositor) {
        log::line("controlcenter", &format!("gagal: {e}"));
    }
    if let Err(e) = switcher::init(&host.compositor) {
        log::line("switcher", &format!("gagal: {e}"));
    }
    if let Err(e) = menubar::init(&host.compositor) {
        log::line("menubar", &format!("gagal: {e}"));
    }
    if let Err(e) = topmost::init() {
        log::line("topmost", &format!("gagal: {e}"));
    }
    if let Err(e) = hotcorners::init() {
        log::line("hotcorner", &format!("gagal: {e}"));
    }
    if let Err(e) = fx::init(&host) {
        log::line("fx", &format!("gagal: {e}"));
    }
    if let Err(e) = widgets::init(&host.compositor) {
        log::line("widgets", &format!("gagal: {e}"));
    }
    nacre_platform::sys::trim_later(20_000);
    if args.open_widgets {
        widgets::open_gallery();
    }
    services::init();
    let _hud = if args.no_hud {
        None
    } else {
        hud::Hud::create(&host, args.glass).ok()
    };

    let _demo = if args.demo_surface {
        demo_surface(&host).ok()
    } else {
        None
    };

    mainwin::TAKEOVER_ALLOWED.store(
        !args.no_dock && !args.keep_taskbar,
        std::sync::atomic::Ordering::Relaxed,
    );
    prefs::listen(main_hwnd);
    if pref.autostart {
        mainwin::apply_autostart();
    }
    if args.hide_taskbar
        || (pref.takeover && pref.dock_enabled && !args.no_dock && !args.keep_taskbar)
    {
        mainwin::set_taskbar_hidden(true);
    }

    // Release the overlay only after the shell dispatcher has started.
    if intro.is_some() {
        unsafe {
            let _ = PostMessageW(
                Some(main_hwnd),
                boot::SHELL_READY,
                windows::Win32::Foundation::WPARAM(0),
                windows::Win32::Foundation::LPARAM(0),
            );
        }
    }
    if !pref.drop_asked && args.exit_after.is_none() {
        if let Some(thread) = intro {
            let target = main_hwnd.0 as isize;
            std::thread::spawn(move || {
                let _ = thread.join();
                unsafe {
                    let _ = PostMessageW(
                        Some(windows::Win32::Foundation::HWND(target as *mut _)),
                        boot::OFFER,
                        windows::Win32::Foundation::WPARAM(0),
                        windows::Win32::Foundation::LPARAM(0),
                    );
                }
            });
        } else {
            drop_win::offer();
        }
    }
    unsafe {
        let mut msg = MSG::default();
        while GetMessageW(&mut msg, None, 0, 0).as_bool() {
            let _ = TranslateMessage(&msg);
            DispatchMessageW(&msg);
        }
    }
    companion::shutdown();
    switcher::shutdown();
    stage::shutdown();
    nacre_platform::clipboard::shutdown();
    macshortcuts::shutdown();
    release_all("exit");
    unsafe {
        let _ = windows::Win32::System::Threading::TerminateProcess(
            windows::Win32::System::Threading::GetCurrentProcess(),
            0,
        );
    }
    std::process::exit(0);
}

fn demo_surface(host: &nacre_ui::host::Host) -> windows::core::Result<nacre_ui::host::Surface> {
    unsafe {
        let hi: HINSTANCE = GetModuleHandleW(None)?.into();
        let class = w!("NacreDemo");
        unsafe extern "system" fn dp(
            h: windows::Win32::Foundation::HWND,
            m: u32,
            w: windows::Win32::Foundation::WPARAM,
            l: windows::Win32::Foundation::LPARAM,
        ) -> windows::Win32::Foundation::LRESULT {
            DefWindowProcW(h, m, w, l)
        }
        RegisterClassW(&WNDCLASSW {
            lpfnWndProc: Some(dp),
            hInstance: hi,
            lpszClassName: class,
            ..Default::default()
        });
        let (sw, sh) = (GetSystemMetrics(SM_CXSCREEN), GetSystemMetrics(SM_CYSCREEN));
        let (w_, h_) = (520, 72);
        let hwnd = CreateWindowExW(
            WS_EX_NOREDIRECTIONBITMAP | WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE,
            class,
            w!("nacre-demo"),
            WS_POPUP | WS_VISIBLE,
            sw / 2 - w_ / 2,
            sh - 12 - h_,
            w_,
            h_,
            None,
            None,
            Some(hi),
            None,
        )?;
        let surface = host.attach(hwnd, (w_ as f32, h_ as f32))?;
        nacre_ui::glass::add_panel(
            &host.compositor,
            &surface.root,
            nacre_ui::glass::GlassParams::light((w_ as f32, h_ as f32), 24.0),
        )?;
        Ok(surface)
    }
}
