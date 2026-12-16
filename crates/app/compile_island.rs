use std::{
    fs, io,
    path::{Path, PathBuf},
    process::Command,
};
pub fn compile(dir: &Path, launcher: bool) -> io::Result<PathBuf> {
    let win = PathBuf::from(std::env::var_os("SystemRoot").ok_or(io::ErrorKind::NotFound)?);
    let framework = win.join(r"Microsoft.NET\Framework64\v4.0.30319");
    let md = win.join(r"System32\WinMetadata");
    let name = if launcher {
        "ARS Launcher.exe"
    } else {
        "DynamicCyae.exe"
    };
    let mut cmd = Command::new(framework.join("csc.exe"));
    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        cmd.creation_flags(0x08000000);
    }
    cmd.current_dir(dir)
        .args([
            "/nologo",
            "/codepage:65001",
            "/target:winexe",
            "/optimize+",
            "/r:System.Windows.Forms.dll",
            "/r:System.Drawing.dll",
        ])
        .arg(format!("/out:{name}"));
    if launcher {
        cmd.arg("ArsLauncher.cs");
    } else {
        cmd.args(["/r:System.Web.Extensions.dll", "/r:System.Management.dll"]);
        for lib in [
            "System.Runtime",
            "System.Runtime.InteropServices.WindowsRuntime",
        ] {
            cmd.arg(format!("/r:{}\\{lib}.dll", framework.display()));
        }
        for lib in [
            "Graphics",
            "Globalization",
            "Foundation",
            "Media",
            "Storage",
            "UI",
            "ApplicationModel",
        ] {
            cmd.arg(format!("/r:{}\\Windows.{lib}.winmd", md.display()));
        }
        cmd.args([
            "DynamicCyae.cs",
            "Pages.cs",
            "Fx.cs",
            "Notif.cs",
            "Config.cs",
            "Atur.cs",
            "Maskot.cs",
            "Deco.cs",
            "Pesan.cs",
            "Hello.cs",
            "Notch.cs",
            "Style.cs",
        ]);
    }
    let output = cmd.output()?;
    if !output.status.success() {
        fs::write(
            dir.join("compiler.log"),
            [output.stdout, output.stderr].concat(),
        )?;
        return Err(io::Error::other(format!(
            "See {}",
            dir.join("compiler.log").display()
        )));
    }
    Ok(dir.join(name))
}
