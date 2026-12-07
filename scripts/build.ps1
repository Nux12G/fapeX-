param(
    [switch]$TestMode,
    [switch]$NoPublish,
    [switch]$KeepOld,
    [switch]$Smoke
)

$ErrorActionPreference = 'Stop'
$root = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$work = Join-Path (Split-Path $root -Parent) 'FapeXBuild'
$src = Join-Path $root 'src\FapeXPlus'
$backups = Join-Path $root 'backups\bin'
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$net = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$wpf = Join-Path $net 'WPF'

if (-not (Test-Path $csc)) {
    throw "找不到系统自带的 C# 编译器: $csc"
}

# csc.exe 的 Win32 资源临时文件在带空格的目录下会失败，所以先在无空格目录构建。
if (Test-Path $work) {
    Remove-Item -Path $work -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $work | Out-Null
New-Item -ItemType Directory -Force -Path $backups | Out-Null

Copy-Item -Path $src -Destination (Join-Path $work 'src') -Recurse -Force
Copy-Item -Path (Join-Path $root 'assets') -Destination (Join-Path $work 'assets') -Recurse -Force
$workSrc = Join-Path $work 'src'

$sources = Get-ChildItem -Path $workSrc -Recurse -Filter '*.cs' | ForEach-Object { $_.FullName }
if ($sources.Count -eq 0) { throw '没有找到源代码。' }

$references = @(
    (Join-Path $wpf 'PresentationFramework.dll'),
    (Join-Path $wpf 'PresentationCore.dll'),
    (Join-Path $wpf 'WindowsBase.dll'),
    (Join-Path $net 'System.Xaml.dll'),
    (Join-Path $net 'System.dll'),
    (Join-Path $net 'System.Core.dll'),
    (Join-Path $net 'System.Xml.dll'),
    (Join-Path $net 'System.Drawing.dll')
)
foreach ($reference in $references) {
    if (-not (Test-Path $reference)) { throw "缺少编译引用: $reference" }
}

$resourceArgs = New-Object System.Collections.Generic.List[string]
$xamlFiles = Get-ChildItem -Path $workSrc -Recurse -Include '*.xaml'
foreach ($file in $xamlFiles) {
    $relative = $file.FullName.Substring($workSrc.Length + 1).Replace('\', '.')
    $name = 'FapeXPlus.' + $relative
    $resourceArgs.Add("/resource:$($file.FullName),$name")
}
$resourceArgs.Add("/resource:$(Join-Path $work 'assets\logo.png'),FapeXPlus.Assets.logo.png")
$resourceArgs.Add("/resource:$(Join-Path $work 'assets\logo.ico'),FapeXPlus.Assets.logo.ico")
$resourceArgs.Add("/resource:$(Join-Path $work 'assets\reward_qr.jpg'),FapeXPlus.Assets.reward_qr.jpg")

$manifest = Join-Path $workSrc 'app.manifest'
if ($TestMode) {
    $manifest = Join-Path $workSrc 'app.test.manifest'
}

$out = Join-Path $work 'FapeXPlus.exe'
if ($Smoke) {
    New-Item -ItemType Directory -Force -Path (Join-Path $work 'smoke') | Out-Null
    $out = Join-Path $work 'smoke\FapeXPlus.exe'
}
$arguments = New-Object System.Collections.Generic.List[string]
$arguments.Add('/nologo')
$arguments.Add('/target:winexe')
if ($Smoke) {
    $arguments.Add('/target:exe')
    $arguments.Add('/define:SMOKE_TEST')
}
$arguments.Add('/platform:x64')
$arguments.Add('/langversion:5')
$arguments.Add('/optimize+')
$arguments.Add('/debug-')
$arguments.Add('/warn:4')
$arguments.Add("/out:$out")
$arguments.Add("/win32manifest:$manifest")
$arguments.Add("/win32icon:$(Join-Path $work 'assets\logo.ico')")
foreach ($reference in $references) {
    $arguments.Add("/r:$reference")
}
foreach ($resource in $resourceArgs) {
    $arguments.Add($resource)
}
foreach ($source in $sources) {
    $arguments.Add($source)
}

Write-Host "FapeX PLUS build: $($sources.Count) source files, $($xamlFiles.Count) XAML views" -ForegroundColor Cyan
& $csc @arguments
if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码 $LASTEXITCODE"
}

$size = [Math]::Round((Get-Item $out).Length / 1KB, 1)
Write-Host "编译成功: $out ($size KB)" -ForegroundColor Green

if (-not $NoPublish -and -not $Smoke) {
    $published = Join-Path $root 'FapeX PLUS.exe'
    if (Test-Path $published) {
        $stamp = Get-Date -Format 'yyyyMMdd_HHmmss'
        Copy-Item $published (Join-Path $backups "FapeX PLUS_$stamp.exe") -Force
        if (-not $KeepOld) {
            Get-ChildItem $backups -Filter '*.exe' | Sort-Object LastWriteTime -Descending |
                Select-Object -Skip 10 | Remove-Item -Force -ErrorAction SilentlyContinue
        }
    }
    Copy-Item $out $published -Force
    Write-Host "已发布到根目录: $published" -ForegroundColor Green
}
