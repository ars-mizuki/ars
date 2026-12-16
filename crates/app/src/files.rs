use std::path::{Path, PathBuf};
use windows::{
    core::{w, HSTRING},
    Win32::UI::WindowsAndMessaging::{MessageBoxW, MB_ICONERROR},
};

fn companion(shell: &Path) -> PathBuf {
    shell.with_file_name("Files").join("ARS Files.exe")
}
fn start(folder: Option<PathBuf>) {
    let result = std::env::current_exe().and_then(|shell| {
        let mut cmd = std::process::Command::new(companion(&shell));
        if let Some(path) = folder {
            cmd.arg(path);
        }
        cmd.spawn()
    });
    if let Err(e) = result {
        unsafe {
            MessageBoxW(
                None,
                &HSTRING::from(format!(
                    "Files\\ARS Files.exe\n{e}\nInstall the complete ARS package."
                )),
                w!("ARS Files"),
                MB_ICONERROR,
            );
        }
    }
}
pub fn open_folder(path: String) {
    start(Some(path.into()))
}
pub fn open() {
    start(None)
}
pub fn run() {
    start(std::env::args_os().nth(2).map(PathBuf::from))
}
#[test]
fn adjacent_files_package() {
    assert_eq!(
        companion(Path::new(r"C:\My Apps\ARS.exe")),
        Path::new(r"C:\My Apps\Files\ARS Files.exe")
    );
}
