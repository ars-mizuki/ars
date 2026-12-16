use std::sync::Mutex;
use windows::Win32::System::Com::{CoInitializeEx, CoTaskMemFree, COINIT_APARTMENTTHREADED};
use windows::Win32::UI::Shell::{
    BHID_EnumItems, FOLDERID_AppsFolder, IEnumShellItems, IShellItem, SHGetKnownFolderItem,
    KF_FLAG_DEFAULT, SIGDN_NORMALDISPLAY, SIGDN_PARENTRELATIVEPARSING,
};

#[derive(Clone, Debug, PartialEq, Eq)]
pub struct App {
    pub name: String,
    pub path: String,
}

static CACHE: Mutex<Option<Vec<App>>> = Mutex::new(None);
static LOADING: std::sync::atomic::AtomicBool = std::sync::atomic::AtomicBool::new(false);

fn load() -> Vec<App> {
    let mut out = Vec::new();
    unsafe {
        let Ok(folder) =
            SHGetKnownFolderItem::<IShellItem>(&FOLDERID_AppsFolder, KF_FLAG_DEFAULT, None)
        else {
            return out;
        };
        let Ok(en) = folder.BindToHandler::<_, IEnumShellItems>(None, &BHID_EnumItems) else {
            return out;
        };
        loop {
            let mut batch: [Option<IShellItem>; 16] = Default::default();
            let mut got = 0u32;
            if en.Next(&mut batch, Some(&mut got)).is_err() || got == 0 {
                break;
            }
            for item in batch.iter().take(got as usize).flatten() {
                let name = item.GetDisplayName(SIGDN_NORMALDISPLAY).ok().and_then(|p| {
                    let s = p.to_string().ok();
                    CoTaskMemFree(Some(p.0 as *const _));
                    s
                });
                let rel = item
                    .GetDisplayName(SIGDN_PARENTRELATIVEPARSING)
                    .ok()
                    .and_then(|p| {
                        let s = p.to_string().ok();
                        CoTaskMemFree(Some(p.0 as *const _));
                        s
                    });
                if let (Some(name), Some(rel)) = (name, rel) {
                    if !name.trim().is_empty() {
                        out.push(App {
                            name,
                            path: format!("shell:AppsFolder\\{rel}"),
                        });
                    }
                }
            }
        }
    }
    out.sort_by_key(|a| a.name.to_lowercase());
    out.dedup_by(|a, b| a.path == b.path);
    out
}

pub fn refresh(notify: impl Fn() + Send + 'static) {
    if LOADING.swap(true, std::sync::atomic::Ordering::AcqRel) {
        return;
    }
    std::thread::spawn(move || {
        let mut links = Vec::new();
        for key in ["APPDATA", "ProgramData"] {
            if let Some(base) = std::env::var_os(key) {
                shortcuts(
                    &std::path::PathBuf::from(base).join(r"Microsoft\Windows\Start Menu\Programs"),
                    8,
                    &mut links,
                );
            }
        }
        let shell = unsafe {
            if CoInitializeEx(None, COINIT_APARTMENTTHREADED).is_ok() {
                let shell = load();
                windows::Win32::System::Com::CoUninitialize();
                shell
            } else {
                vec![]
            }
        };
        let list = merge(shell, links);
        crate::log::line("apps", &format!("indeks: {} aplikasi", list.len()));
        *CACHE.lock().unwrap_or_else(|e| e.into_inner()) = Some(list);
        LOADING.store(false, std::sync::atomic::Ordering::Release);
        notify();
    });
}

pub fn snapshot() -> Vec<App> {
    CACHE
        .lock()
        .unwrap_or_else(|e| e.into_inner())
        .clone()
        .unwrap_or_default()
}

pub fn is_loaded() -> bool {
    CACHE.lock().unwrap_or_else(|e| e.into_inner()).is_some()
}
fn shortcuts(dir: &std::path::Path, depth: u8, out: &mut Vec<App>) {
    use std::os::windows::fs::MetadataExt;
    let Ok(entries) = dir.read_dir() else { return };
    for e in entries.flatten() {
        let Ok(meta) = e.metadata() else { continue };
        if meta.file_attributes() & 0x406 != 0 {
            continue;
        }
        let path = e.path();
        if meta.is_dir() {
            if depth > 0 {
                shortcuts(&path, depth - 1, out);
            }
        } else if path
            .extension()
            .is_some_and(|s| s.eq_ignore_ascii_case("lnk"))
        {
            if let Some(name) = path.file_stem().and_then(|n| n.to_str()) {
                out.push(App {
                    name: name.into(),
                    path: path.to_string_lossy().into_owned(),
                });
            }
        }
    }
}
fn merge(shell: Vec<App>, mut links: Vec<App>) -> Vec<App> {
    // Prefer a real Start Menu shortcut (including its arguments) over an equivalent shell entry.
    let mut names = std::collections::HashSet::new();
    links.retain(|a| names.insert(a.name.to_lowercase()));
    links.extend(
        shell
            .into_iter()
            .filter(|a| !names.contains(&a.name.to_lowercase())),
    );
    links.sort_by_cached_key(|a| a.name.to_lowercase());
    links
}
#[test]
fn nested_shortcuts() {
    let root = std::env::temp_dir().join(format!("ars-apps-{}", std::process::id()));
    std::fs::create_dir_all(root.join("Tools")).unwrap();
    let link = root.join("Tools/Editor.LNK");
    std::fs::write(&link, []).unwrap();
    let mut list = vec![];
    shortcuts(&root, 3, &mut list);
    let result = merge(
        vec![App {
            name: "editor".into(),
            path: "shell:AppsFolder\\editor".into(),
        }],
        list,
    );
    assert_eq!(result.len(), 1);
    assert_eq!(std::path::Path::new(&result[0].path), link);
    std::fs::remove_file(link).unwrap();
    std::fs::remove_dir(root.join("Tools")).unwrap();
    std::fs::remove_dir(root).unwrap();
}
