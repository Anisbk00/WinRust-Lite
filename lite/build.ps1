$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot)
$out = Join-Path $PWD 'Lite-out'
if (Test-Path -LiteralPath $out) { throw 'Move the previous Lite-out folder before rebuilding.' }
$stage = New-Item -ItemType Directory -Path ("lite-stage-" + [guid]::NewGuid())
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /target:winexe /platform:x64 /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$stage\WinRust-Lite.exe" lite\Dock.cs
if ($LASTEXITCODE) { throw 'Dock compilation failed' }
$test = Start-Process -FilePath "$stage\WinRust-Lite.exe" -ArgumentList '--self-test' -Wait -PassThru
if ($test.ExitCode) { throw 'Folder scanner tests failed' }
cargo build --locked --release --target x86_64-pc-windows-msvc -p rust-explorer -p photoview --bins --target-dir target-lite
if ($LASTEXITCODE) { throw 'Rust build failed' }
foreach ($name in 'rust-explorer.exe','photoview.exe') {
    Copy-Item "target-lite\x86_64-pc-windows-msvc\release\$name" $stage.FullName
}
Copy-Item README.md $stage.FullName
Copy-Item -Path 'LICENSE-APACHE','LICENSE-MIT' -Destination $stage.FullName
Get-ChildItem $stage.FullName -Filter '*.exe' | Get-FileHash -Algorithm SHA256 |
    ForEach-Object { "$($_.Hash)  $(Split-Path $_.Path -Leaf)" } |
    Set-Content "$stage\SHA256SUMS.txt" -Encoding ASCII
python lite/verify.py $stage.FullName
if ($LASTEXITCODE) { throw "Package verification failed" }
Move-Item -LiteralPath $stage.FullName -Destination $out
