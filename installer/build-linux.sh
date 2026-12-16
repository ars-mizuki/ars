#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
export ARS_COMPANIONS="$PWD/target/companions"
mkdir -p "$ARS_COMPANIONS" dist
(
cd "$ARS_COMPANIONS"
for pair in microsoft.windows.sdk.contracts/10.0.22621.2428 microsoft.netframework.referenceassemblies.net48/1.0.3 microsoft.net.compilers.toolset/4.11.0; do
  name=${pair%/*}
  ver=${pair#*/}
  curl -fsSL "https://api.nuget.org/v3-flatcontainer/$pair/$name.$ver.nupkg" -o "$name.zip"
  unzip -qo "$name.zip" -d "$name"
done
ref=microsoft.netframework.referenceassemblies.net48/build/.NETFramework/v4.8
md=microsoft.windows.sdk.contracts/ref/netstandard2.0
src=../../vendor/DynamicCyae
csc=(dotnet microsoft.net.compilers.toolset/tasks/netcore/bincore/csc.dll -noconfig -nostdlib -nologo -target:winexe -platform:x64 -deterministic+ -optimize+ -codepage:65001 -r:$ref/{mscorlib,System,System.Core,System.Windows.Forms,System.Drawing,System.Xml,System.Data}.dll)
"${csc[@]}" '-out:ARS Launcher.exe' "../../crates/app/ArsLauncher.cs"
"${csc[@]}" -out:DynamicCyae.exe -r:$ref/{System.Management,System.Web.Extensions,Facades/System.Runtime,Facades/System.Runtime.InteropServices.WindowsRuntime}.dll -r:$md/Windows.Foundation.{FoundationContract,UniversalApiContract}.winmd "$src"/{DynamicCyae,Pages,Fx,Notif,Config,Atur,Maskot,Deco,Pesan,Hello,Notch,Style}.cs
)
cargo build --release --workspace --locked --target x86_64-pc-windows-gnu
cp target/x86_64-pc-windows-gnu/release/ARS.exe dist/
makensis installer/portable.nsi
