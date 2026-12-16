const RT_ICON: u16 = 3;
const RT_GROUP_ICON: u16 = 14;

fn res_entry(out: &mut Vec<u8>, typ: u16, name: u16, flags: u16, data: &[u8]) {
    out.extend_from_slice(&(data.len() as u32).to_le_bytes());
    out.extend_from_slice(&32u32.to_le_bytes());
    out.extend_from_slice(&0xFFFFu16.to_le_bytes());
    out.extend_from_slice(&typ.to_le_bytes());
    out.extend_from_slice(&0xFFFFu16.to_le_bytes());
    out.extend_from_slice(&name.to_le_bytes());
    out.extend_from_slice(&0u32.to_le_bytes());
    out.extend_from_slice(&flags.to_le_bytes());
    out.extend_from_slice(&0x0409u16.to_le_bytes());
    out.extend_from_slice(&0u32.to_le_bytes());
    out.extend_from_slice(&0u32.to_le_bytes());
    out.extend_from_slice(data);
    while out.len() % 4 != 0 {
        out.push(0);
    }
}

fn ico_to_res(ico: &[u8], group: u16) -> Vec<u8> {
    let u16_at = |o: usize| u16::from_le_bytes([ico[o], ico[o + 1]]);
    let u32_at = |o: usize| u32::from_le_bytes([ico[o], ico[o + 1], ico[o + 2], ico[o + 3]]);
    assert!(
        ico.len() > 6 && u16_at(2) == 1,
        "assets/ARS.ico bukan berkas ikon"
    );
    let count = u16_at(4) as usize;
    let mut res = Vec::new();
    res_entry(&mut res, 0, 0, 0, &[]);
    let mut dir = Vec::new();
    dir.extend_from_slice(&0u16.to_le_bytes());
    dir.extend_from_slice(&1u16.to_le_bytes());
    dir.extend_from_slice(&(count as u16).to_le_bytes());
    for i in 0..count {
        let e = 6 + 16 * i;
        let (size, offset) = (u32_at(e + 8) as usize, u32_at(e + 12) as usize);
        let id = (i + 1) as u16;
        res_entry(&mut res, RT_ICON, id, 0x1010, &ico[offset..offset + size]);
        let planes = u16_at(e + 4).max(1);
        let bits = if u16_at(e + 6) == 0 {
            32
        } else {
            u16_at(e + 6)
        };
        dir.extend_from_slice(&ico[e..e + 4]);
        dir.extend_from_slice(&planes.to_le_bytes());
        dir.extend_from_slice(&bits.to_le_bytes());
        dir.extend_from_slice(&(size as u32).to_le_bytes());
        dir.extend_from_slice(&id.to_le_bytes());
    }
    res_entry(&mut res, RT_GROUP_ICON, group, 0x1030, &dir);
    res_entry(&mut res, 16, 1, 0x30, &version_resource());
    res_entry(&mut res, 10, 101, 0x30, include_bytes!("../../LICENSE.md"));
    res_entry(&mut res, 10, 102, 0x30, include_bytes!("../../NOTICE.md"));
    res_entry(
        &mut res,
        10,
        103,
        0x30,
        include_bytes!("../../assets/fonts/Inter-LICENSE.txt"),
    );
    res_entry(&mut res, 24, 1, 0x30, include_bytes!("ars.manifest"));
    res
}

fn embed_icon() {
    let ico = std::path::Path::new(env!("CARGO_MANIFEST_DIR")).join("../../assets/ARS.ico");
    println!("cargo:rerun-if-changed={}", ico.display());
    if std::env::var("CARGO_CFG_TARGET_OS").as_deref() != Ok("windows") {
        return;
    }
    let data = std::fs::read(&ico).expect("assets/ARS.ico tidak terbaca");
    let out = std::path::PathBuf::from(std::env::var("OUT_DIR").unwrap()).join("abra_icon.res");
    std::fs::write(&out, ico_to_res(&data, 1)).expect("gagal menulis abra_icon.res");
    let out = if std::env::var("CARGO_CFG_TARGET_ENV").as_deref() == Ok("gnu") {
        let obj = out.with_extension("o");
        let tool = if cfg!(windows) {
            "windres"
        } else {
            "x86_64-w64-mingw32-windres"
        };
        assert!(std::process::Command::new(tool)
            .args(["-J", "res", "-O", "coff", "-i"])
            .arg(&out)
            .arg("-o")
            .arg(&obj)
            .status()
            .unwrap()
            .success());
        obj
    } else {
        out
    };
    println!("cargo:rustc-link-arg-bins={}", out.display());
}

fn version_resource() -> Vec<u8> {
    fn wide(s: &str) -> Vec<u8> {
        s.encode_utf16()
            .chain([0])
            .flat_map(u16::to_le_bytes)
            .collect()
    }
    fn block(key: &str, value: &[u8], text: bool, children: &[Vec<u8>]) -> Vec<u8> {
        let mut v = vec![0, 0];
        let len = if text { value.len() / 2 } else { value.len() };
        v.extend_from_slice(&(len as u16).to_le_bytes());
        v.extend_from_slice(&(text as u16).to_le_bytes());
        v.extend(wide(key));
        for part in std::iter::once(value).chain(children.iter().map(Vec::as_slice)) {
            while v.len() % 4 != 0 {
                v.push(0)
            }
            v.extend(part);
        }
        let len = v.len() as u16;
        v[..2].copy_from_slice(&len.to_le_bytes());
        v
    }
    let version = env!("CARGO_PKG_VERSION");
    let exe = if env!("CARGO_PKG_NAME") == "nacre-app" {
        "ARS.exe"
    } else {
        "ARS-guard.exe"
    };
    let strings = [
        ("ProductName", "ARS"),
        ("FileDescription", "ARS - Adaptive Responsive Shell"),
        ("OriginalFilename", exe),
        ("ProductVersion", version),
        ("FileVersion", version),

    ]
    .map(|(k, v)| block(k, &wide(v), true, &[]));
    let info = block(
        "StringFileInfo",
        &[],
        true,
        &[block("040904B0", &[], true, &strings)],
    );
    let var = block(
        "VarFileInfo",
        &[],
        true,
        &[block("Translation", &[9, 4, 176, 4], false, &[])],
    );
    let mut nums = version.split('.').map(|s| s.parse::<u32>().unwrap_or(0));
    let hi = nums.next().unwrap() << 16 | nums.next().unwrap();
    let lo = nums.next().unwrap() << 16;
    let fixed: Vec<_> = [
        0xfeef04bd, 0x10000, hi, lo, hi, lo, 63, 0, 0x40004, 1, 0, 0, 0,
    ]
    .into_iter()
    .flat_map(u32::to_le_bytes)
    .collect();
    block("VS_VERSION_INFO", &fixed, false, &[info, var])
}
