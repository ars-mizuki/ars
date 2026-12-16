mod compile_island;
include!("icon_res.rs");

fn main() {
    println!("cargo:rerun-if-changed=icon_res.rs");
    embed_icon();
    println!("cargo:rerun-if-changed=ArsLauncher.cs");
    println!("cargo:rerun-if-changed=../../vendor/DynamicCyae");
    println!("cargo:rerun-if-changed=compile_island.rs");
    println!("cargo:rerun-if-changed=ars.manifest");
    println!("cargo:rustc-check-cfg=cfg(bundled_island)");
    let dir = std::path::PathBuf::from(std::env::var_os("OUT_DIR").unwrap());
    println!("cargo:rerun-if-env-changed=ARS_COMPANIONS");
    if let Some(root) = std::env::var_os("ARS_COMPANIONS") {
        let root = std::path::PathBuf::from(root);
        for name in ["DynamicCyae.exe", "ARS Launcher.exe"] {
            let path = root.join(name);
            println!("cargo:rerun-if-changed={}", path.display());
            std::fs::copy(path, dir.join(name)).expect("Missing compiled DynamicCyae companion");
        }
        println!("cargo:rustc-cfg=bundled_island");
    } else if cfg!(windows) {
        for f in std::fs::read_dir("../../vendor/DynamicCyae")
            .unwrap()
            .flatten()
        {
            if f.path().extension().is_some_and(|e| e == "cs") {
                std::fs::copy(f.path(), dir.join(f.file_name())).unwrap();
            }
        }
        std::fs::copy("ArsLauncher.cs", dir.join("ArsLauncher.cs")).unwrap();
        for launcher in [false, true] {
            compile_island::compile(&dir, launcher).unwrap();
        }
        println!("cargo:rustc-cfg=bundled_island");
    }
    if std::env::var("CARGO_CFG_TARGET_ENV").as_deref() == Ok("msvc") {
        println!("cargo:rustc-link-arg-bins=/MANIFEST:NO");
    }
}
