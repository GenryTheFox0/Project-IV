## Build from source

Use the Rust version in [rust-toolchain.toml](https://github.com/GenryTheFox0/Project-IV/blob/v0.6.3.12/runtime/rust-toolchain.toml), MSVC x64 Build Tools with the Windows SDK, DXC on PATH or in the DXC environment variable, the .NET 9 SDK and PowerShell 7. Build outside a running installation. The tested developer build uses x86-64-v3. Match the CPU target to your hardware.

~~~powershell
$env:VODKA_BUILD_ID = 'dbaf59c4-IV06312'
$env:RUSTFLAGS = '-C target-cpu=x86-64-v3'
$env:CARGO_PROFILE_RELEASE_LTO = 'fat'
$env:CARGO_PROFILE_RELEASE_CODEGEN_UNITS = '1'
Push-Location runtime
cargo build --locked --release --target x86_64-pc-windows-msvc -p larp --bin vodka
Pop-Location
if ($LASTEXITCODE) { throw 'Runtime build failed' }
.\Build-Release.ps1 -RuntimeExe .\runtime\target\x86_64-pc-windows-msvc\release\vodka.exe
~~~

The build script verifies the runtime version, packages the DXC outputs and launcher, then embeds the payload filename, download URL, byte count and SHA-256 into Setup. The installer uses the .NET Framework compiler available on Windows. Do not commit generated files, caches, personally configured bindings or game data.


## Prime resource check

The packaging script compares 182 reference files with SHA-256 values in the manifest. Use an unmodified clone for a reference build. The packaged trainer is the existing IV Line 2.0 bundle in the Prime workshop. The separate src/IVLine project is the development source for the native plug-in. It is not compiled by the launcher packaging script.
