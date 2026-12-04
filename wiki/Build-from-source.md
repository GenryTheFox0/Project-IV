# Build from source

Source for Setup is under `src/InstallPackage.cs` and `src/Installer.cs`. Launcher code and the classic interface live under `src/Launcher`. `runtime/` contains the compatibility layer and its upstream credits. Each release links to a corresponding source tag. [Project IV repository](https://github.com/GenryTheFox0/Project-IV)

On Windows, install the .NET 9 SDK, Rust version from `runtime/rust-toolchain.toml`, and Visual Studio C++ Build Tools. The final installer is compiled with the Windows .NET Framework C# compiler.

```powershell
Push-Location runtime
cargo build --release --locked -p victory
Pop-Location
.\Build-Release.ps1 -RuntimeExe .\runtime\target\release\victory.exe
```

The output contains the portable ZIP, standalone Setup EXE, and `SHA256SUMS.txt`. To test the same installer engine without creating a shortcut, use `--extract` with a disposable directory.

```powershell
.\dist\Project-IV-Setup-0.1.0-preview.4.exe --extract 'E:\Test\Project IV'
```

An Xbox build is used for local play testing. Keep it outside the source checkout and the package. Run the installed launcher through its normal entry point with your own files. [First launch guide](Install-and-first-launch)
