# Compact Windows x64 build

## Build with GitHub Actions

1. Once the workflow is on the repository's default branch, open **Actions** and select **Build compact Windows executable**. [Workflow file](.github/workflows/build-compact.yml)
2. Click **Run workflow**, select the branch to build, and confirm.
3. Open the completed run. Under **Artifacts**, download **Mesen-compact-win-x64** and extract `Mesen-NES-Compact.exe` from the ZIP.

## Build locally

Open **Developer PowerShell for Visual Studio** in the folder containing `Mesen.sln`. The build uses MSVC v143, the Windows SDK, a .NET SDK targeting .NET 10, and PowerShell 7.4 or newer (`pwsh`). [Developer PowerShell setup](https://learn.microsoft.com/en-us/visualstudio/ide/reference/command-prompt-powershell)

Build the native NES core, then publish the compact executable.

```powershell
msbuild .\Mesen.sln -m -t:InteropDLL -p:Configuration=Release -p:Platform=x64
dotnet publish .\UI\UI.csproj -c Release -r win-x64 -p:CompactWindows=true -o .\build\Compact
```

The executable is written to `build/Compact/Mesen-NES-Compact.exe`. Running it requires the .NET 10 x64 runtime.
