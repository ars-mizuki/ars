#![windows_subsystem = "windows"]
fn main() {
    nacre_platform::shell::recovery::run(std::env::args_os().skip(1));
}
