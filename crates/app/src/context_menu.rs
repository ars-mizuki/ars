// Only touch the empty unnamed REG_SZ used by Explorer's per-user override.
use windows::{
    core::{HSTRING, PCWSTR},
    Win32::{
        Foundation::{ERROR_FILE_NOT_FOUND, ERROR_MORE_DATA, ERROR_PATH_NOT_FOUND, ERROR_SUCCESS},
        System::Registry::*,
    },
};
const ROOT: &str = r"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
fn key(root: &str) -> HSTRING {
    HSTRING::from(format!(r"{root}\InprocServer32"))
}

fn read(root: &str) -> Result<bool, String> {
    let mut data = [0_u16; 2];
    let mut size = 4;
    let code = unsafe {
        RegGetValueW(
            HKEY_CURRENT_USER,
            &key(root),
            PCWSTR::null(),
            RRF_RT_REG_SZ,
            None,
            Some(data.as_mut_ptr().cast()),
            Some(&mut size),
        )
    };
    match code {
        ERROR_FILE_NOT_FOUND | ERROR_PATH_NOT_FOUND => Ok(false),
        ERROR_SUCCESS if size <= 2 && data[0] == 0 => Ok(true),
        ERROR_SUCCESS | ERROR_MORE_DATA => {
            Err("InprocServer32 sudah berisi data lain. Nilai dipertahankan.".into())
        }
        _ => Err(format!("Registry: {}", code.0)),
    }
}
fn remove_empty(path: &HSTRING) {
    unsafe {
        let mut h = HKEY::default();
        if RegOpenKeyExW(HKEY_CURRENT_USER, path, None, KEY_READ, &mut h).is_err() {
            return;
        }
        let (mut keys, mut values) = (0, 0);
        let code = RegQueryInfoKeyW(
            h,
            None,
            None,
            None,
            Some(&mut keys),
            None,
            None,
            Some(&mut values),
            None,
            None,
            None,
            None,
        );
        let _ = RegCloseKey(h);
        if code.is_ok() && keys == 0 && values == 0 {
            let _ = RegDeleteKeyW(HKEY_CURRENT_USER, path);
        }
    }
}
fn apply(root: &str, classic: bool) -> Result<(), String> {
    if read(root)? == classic {
        return Ok(());
    }
    let k = key(root);
    let code = unsafe {
        if classic {
            RegSetKeyValueW(
                HKEY_CURRENT_USER,
                &k,
                PCWSTR::null(),
                REG_SZ.0,
                Some([0u16].as_ptr().cast()),
                2,
            )
        } else {
            RegDeleteKeyValueW(HKEY_CURRENT_USER, &k, PCWSTR::null())
        }
    };
    if code.is_err() {
        return Err(format!("Registry: {}", code.0));
    }
    if !classic {
        remove_empty(&k);
        remove_empty(&HSTRING::from(root))
    }
    if read(root)? != classic {
        return Err("Perubahan menu gagal diverifikasi.".into());
    }
    Ok(())
}
pub fn classic() -> bool {
    read(ROOT).unwrap_or(false)
}
pub fn set(classic: bool) -> Result<(), String> {
    apply(ROOT, classic)
}

#[test]
fn isolated_menu_roundtrip_preserves_foreign_values() {
    let root = format!(r"Software\ARS-Test-{}", std::process::id());
    apply(&root, true).unwrap();
    assert!(read(&root).unwrap());
    apply(&root, false).unwrap();
    assert!(!read(&root).unwrap());
    unsafe {
        let k = key(&root);
        let other = [65u16, 0];
        assert!(RegSetKeyValueW(
            HKEY_CURRENT_USER,
            &k,
            PCWSTR::null(),
            REG_SZ.0,
            Some(other.as_ptr().cast()),
            4
        )
        .is_ok());
        assert!(apply(&root, true).is_err());
        assert!(apply(&root, false).is_err());
        let _ = RegDeleteKeyValueW(HKEY_CURRENT_USER, &k, PCWSTR::null());
        remove_empty(&k);
        remove_empty(&HSTRING::from(root));
    }
}
