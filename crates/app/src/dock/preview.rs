use crate::popup::Popup;
use nacre_platform::text::{render, Style};
use nacre_platform::wins::thumbnail;
use nacre_ui::gfx::Gfx;

use std::sync::atomic::{AtomicBool, AtomicIsize, Ordering};
use windows::core::w;
use windows::Win32::Foundation::{HWND, LPARAM, LRESULT, WPARAM};
use windows::Win32::UI::Input::KeyboardAndMouse::{TrackMouseEvent, TME_LEAVE, TRACKMOUSEEVENT};
use windows::Win32::UI::WindowsAndMessaging::*;
use windows::UI::Composition::{CompositionDrawingSurface, CompositionStretch, Compositor};
use windows_core::Result;
use windows_numerics::{Vector2, Vector3};

pub const PREVIEW_CLICK: u32 = WM_APP + 7;
pub const PREVIEW_ENTER: u32 = WM_APP + 8;
pub const PREVIEW_LEAVE: u32 = WM_APP + 9;
const WM_MOUSELEAVE: u32 = 0x02A3;

static TARGET: AtomicIsize = AtomicIsize::new(0);
static INSIDE: AtomicBool = AtomicBool::new(false);

unsafe extern "system" fn proc(h: HWND, m: u32, w: WPARAM, l: LPARAM) -> LRESULT {
    let target = HWND(TARGET.load(Ordering::Relaxed) as *mut _);
    match m {
        WM_MOUSEACTIVATE => LRESULT(MA_NOACTIVATE as isize),
        WM_MOUSEMOVE => {
            if !INSIDE.swap(true, Ordering::Relaxed) {
                let mut t = TRACKMOUSEEVENT {
                    cbSize: std::mem::size_of::<TRACKMOUSEEVENT>() as u32,
                    dwFlags: TME_LEAVE,
                    hwndTrack: h,
                    dwHoverTime: 0,
                };
                let _ = TrackMouseEvent(&mut t);
                let _ = PostMessageW(Some(target), PREVIEW_ENTER, WPARAM(0), LPARAM(0));
            }
            LRESULT(0)
        }
        WM_MOUSELEAVE => {
            INSIDE.store(false, Ordering::Relaxed);
            let _ = PostMessageW(Some(target), PREVIEW_LEAVE, WPARAM(0), LPARAM(0));
            LRESULT(0)
        }
        WM_LBUTTONUP => {
            let _ = PostMessageW(
                Some(target),
                PREVIEW_CLICK,
                WPARAM((l.0 as i16) as isize as usize),
                LPARAM((l.0 >> 16) as i16 as isize),
            );
            LRESULT(0)
        }
        _ => DefWindowProcW(h, m, w, l),
    }
}

struct Cell {
    left: i32,
    right: i32,
    hwnd: isize,
    thumb: Option<isize>,
    close: (i32, i32, i32),
    pid: u32,
}

pub struct Preview {
    popup: Popup,
    cells: Vec<Cell>,
    dpi: f32,
}

impl Preview {
    pub fn new(comp: &Compositor, dock_hwnd: HWND, dpi: f32) -> Result<Preview> {
        TARGET.store(dock_hwnd.0 as isize, Ordering::Relaxed);
        let popup = Popup::new(
            comp,
            w!("NacrePreview"),
            Some(proc),
            WINDOW_EX_STYLE(0),
            crate::prefs::glass((10.0, 10.0), 18.0 * dpi, crate::prefs::Role::Dark),
        )?;
        Ok(Preview {
            popup,
            cells: vec![],
            dpi,
        })
    }

    pub fn panel_mut(&mut self) -> &mut nacre_ui::glass::GlassPanel {
        &mut self.popup.panel
    }

    pub fn is_visible(&self) -> bool {
        self.popup.is_visible()
    }

    pub fn show(
        &mut self,
        comp: &Compositor,
        gfx: &Gfx,
        windows: &[(isize, String, bool)],
        icon: Option<&CompositionDrawingSurface>,
        cx: i32,
        bottom: i32,
    ) -> Result<()> {
        self.clear();
        let d = self.dpi;
        let n = windows.len().min(6);
        if n == 0 {
            return Ok(());
        }
        let (tw, th) = ((200.0 * d) as i32, (125.0 * d) as i32);
        let (pad, gap, title_h) = ((12.0 * d) as i32, (6.0 * d) as i32, (26.0 * d) as i32);
        let tw = tw.min(
            ((nacre_platform::monitors::at(cx, bottom - 1).area.w - 8 - pad) / n as i32 - pad)
                .max(title_h + 4),
        );
        let w = pad + n as i32 * (tw + pad);
        let h = pad + th + gap + title_h + pad;
        let x = nacre_platform::monitors::at(cx, bottom - 1)
            .area
            .clamp_x(cx - w / 2, w, 4);
        self.popup.set_rect(x, bottom - h, w, h)?;
        self.popup.panel.set_radius(18.0 * d)?;
        self.popup.show();

        let style = Style {
            px: (12.0 * d).round() as i32,
            weight: 500,
        };
        for (i, (hwnd, title, minimized)) in windows.iter().take(n).enumerate() {
            let x0 = pad + i as i32 * (tw + pad);
            let thumb = if *minimized {
                None
            } else {
                thumbnail::register(self.popup.hwnd.0 as isize, *hwnd)
            };
            if *minimized {
                if let Some(s) = icon {
                    let sz = (64.0 * d) as i32;
                    let brush = comp.CreateSurfaceBrushWithSurface(s)?;
                    brush.SetStretch(CompositionStretch::Uniform)?;
                    let sprite = comp.CreateSpriteVisual()?;
                    sprite.SetBrush(&brush)?;
                    sprite.SetSize(Vector2 {
                        X: sz as f32,
                        Y: sz as f32,
                    })?;
                    sprite.SetOffset(Vector3 {
                        X: (x0 + (tw - sz) / 2) as f32,
                        Y: (pad + (th - sz) / 2) as f32,
                        Z: 0.0,
                    })?;
                    sprite.SetOpacity(0.55)?;
                    self.popup.content.Children()?.InsertAtTop(&sprite)?;
                }
            }
            if let Some(t) = thumb {
                let (sw, sh) = thumbnail::source_size(t)
                    .filter(|s| s.0 > 0 && s.1 > 0)
                    .unwrap_or((tw, th));
                let k = (tw as f32 / sw as f32).min(th as f32 / sh as f32).min(1.0);
                let (dw, dh) = (
                    ((sw as f32 * k) as i32).max(1),
                    ((sh as f32 * k) as i32).max(1),
                );
                let (dx, dy) = (x0 + (tw - dw) / 2, pad + (th - dh) / 2);
                thumbnail::place(t, (dx, dy, dx + dw, dy + dh), 255);
            }
            let left = x0 + tw - title_h;
            let top = pad + th + gap;
            let button = comp.CreateSpriteVisual()?;
            button.SetSize(Vector2 {
                X: title_h as f32,
                Y: title_h as f32,
            })?;
            button.SetOffset(Vector3 {
                X: left as f32,
                Y: top as f32,
                Z: 0.,
            })?;
            let image = close_pixels(title_h);
            let sf = gfx.surface_from_bgra(title_h as u32, title_h as u32, &image)?;
            button.SetBrush(&comp.CreateSurfaceBrushWithSurface(&sf)?)?;
            self.popup.content.Children()?.InsertAtTop(&button)?;
            let label = (tw - title_h - gap).max(1);
            if let Some(bmp) = render(title, &style, label, title_h) {
                let surface = gfx.surface_from_bgra(bmp.w, bmp.h, &bmp.bgra)?;
                let brush = comp.CreateSurfaceBrushWithSurface(&surface)?;
                brush.SetStretch(CompositionStretch::None)?;
                let sprite = comp.CreateSpriteVisual()?;
                sprite.SetBrush(&brush)?;
                sprite.SetSize(Vector2 {
                    X: label as f32,
                    Y: title_h as f32,
                })?;
                sprite.SetOffset(Vector3 {
                    X: x0 as f32,
                    Y: (pad + th + gap) as f32,
                    Z: 0.0,
                })?;
                self.popup.content.Children()?.InsertAtTop(&sprite)?;
            }
            let mut pid = 0;
            unsafe {
                GetWindowThreadProcessId(HWND(*hwnd as *mut _), Some(&mut pid));
            }
            self.cells.push(Cell {
                close: (left, top, title_h),
                pid,
                left: x0 - pad / 2,
                right: x0 + tw + pad / 2,
                hwnd: *hwnd,
                thumb,
            });
        }
        Ok(())
    }

    pub fn hit(&self, x: i32, y: i32) -> Option<(isize, bool)> {
        if !self.is_visible() {
            return None;
        }
        let c = self.cells.iter().find(|c| x >= c.left && x < c.right)?;
        let mut pid = 0;
        unsafe {
            GetWindowThreadProcessId(HWND(c.hwnd as *mut _), Some(&mut pid));
        }
        if pid == 0 || pid != c.pid {
            return None;
        }
        Some((c.hwnd, in_button(c.close, x, y)))
    }

    fn clear(&mut self) {
        for c in self.cells.drain(..) {
            if let Some(t) = c.thumb {
                thumbnail::unregister(t);
            }
        }
        if let Ok(kids) = self.popup.content.Children() {
            let _ = kids.RemoveAll();
        }
    }

    pub fn hide(&mut self) {
        if self.popup.is_visible() || !self.cells.is_empty() {
            self.clear();
            self.popup.hide();
        }
    }
}

fn in_button((left, top, size): (i32, i32, i32), x: i32, y: i32) -> bool {
    (left..left + size).contains(&x) && (top..top + size).contains(&y)
}
fn close_pixels(size: i32) -> Vec<u8> {
    let mut pixels = Vec::with_capacity((size * size * 4) as usize);
    for y in 0..size {
        for x in 0..size {
            let u = ((x as f32 + 0.5) / size as f32 - 0.5).abs();
            let v = ((y as f32 + 0.5) / size as f32 - 0.5).abs();
            let a = ((0.43 - u.hypot(v)) * size as f32 + 0.5).clamp(0., 1.);
            let line =
                ((0.055 - (u - v).abs()).min(0.20 - u.max(v)) * size as f32 + 0.5).clamp(0., 1.);
            for channel in [78., 64., 227., 255.] {
                pixels.push(((channel + (255. - channel) * line) * a) as u8);
            }
        }
    }
    pixels
}
#[test]
fn close_only_in_button() {
    for size in [26, 39, 52] {
        let b = (200, 140, size);
        assert!(in_button(b, 201, 141));
        assert!(!in_button(b, 201, 100));
        assert!(!in_button(b, 199, 141));
        assert!(!in_button(b, 200 + size, 141));
        assert_eq!(close_pixels(size).len(), (size * size * 4) as usize);
    }
}
