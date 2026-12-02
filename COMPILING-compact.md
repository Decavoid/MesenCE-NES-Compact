To build the **19.28 MiB Windows x64 version**, open **Developer PowerShell for Visual Studio** in the folder containing `Mesen.sln`. The build uses MSVC v143, the Windows SDK, a .NET SDK targeting .NET 10, and PowerShell 7.4 or newer (`pwsh`). [Developer PowerShell setup](https://learn.microsoft.com/en-us/visualstudio/ide/reference/command-prompt-powershell)

**1. Apply the compact-build patch once.** It adds the Windows-only Avalonia configuration and the Brotli packer. [Compact build patch](<F:/Games/!Distr/Emulators/Dendy/Program/Mesen/MesenCE/build/compact-win-x64.patch>)

```powershell
git apply .\build\compact-win-x64.patch
```

**2. Build the native NES core.**

```powershell
msbuild .\Mesen.sln -m -t:InteropDLL -p:Configuration=Release -p:Platform=x64
```

**3. Publish the executable.**

```powershell
dotnet publish .\UI\UI.csproj -c Release -r win-x64 -p:CompactWindows=true -o .\build\Compact
```

For subsequent builds, repeat steps 2 and 3. I verified this sequence on a clean copy of commit `9404db24`. It produced a **20,218,241-byte** executable that passed a headless NES/Lua test. [Built Mesen.exe](<F:/Games/!Distr/Emulators/Dendy/Program/Mesen/MesenCE/build/Compact/Mesen.exe>)