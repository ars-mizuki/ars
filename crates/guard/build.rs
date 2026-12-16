include!("../app/icon_res.rs");

fn main() {
    println!("cargo:rerun-if-changed=../app/icon_res.rs");
    embed_icon();
    if std::env::var("CARGO_CFG_TARGET_ENV").as_deref() == Ok("msvc") {
        println!("cargo:rustc-link-arg-bins=/MANIFEST:NO");
    }
}
