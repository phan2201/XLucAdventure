# Xuất game, đóng gói rồi đưa lên trang phát hành GitHub. Máy bạn bè mở game là thấy nút cập nhật.
# Dùng: & .\CongCu\phat-hanh.ps1 -Ban 1.2.0 -MoTa "Sửa gì thì ghi ở đây"      (thêm -ChiDongGoi để làm thử, không đưa lên)
param([Parameter(Mandatory=$true)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Ban,[string]$MoTa='',[switch]$ChiDongGoi,[string]$Gh='E:\XLUC\gh-cli\bin\gh.exe',[string]$Unity='C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe')
$ErrorActionPreference='Stop'; $u=New-Object Text.UTF8Encoding($false); $p=Split-Path $PSScriptRoot; $ra="$p\phat-hanh"
$kho=[regex]::Match([IO.File]::ReadAllText("$p\Assets\XLuc\Ma\CapNhatGame.cs"),'const string Kho = "([\w.-]+/[\w.-]+)"').Groups[1].Value; if(-not $kho){ throw 'Chưa điền tên kho trong CapNhatGame.cs' }
if(Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -like "*$(Split-Path $p -Leaf)*" }){ throw 'Unity đang mở dự án này, lưu rồi tắt Unity trước đã.' }
if(@(Get-Process XLucAdventure -ErrorAction SilentlyContinue).Count){ throw 'Game đang chạy, tắt game trước đã.' }
$f="$p\ProjectSettings\ProjectSettings.asset"; $c=[IO.File]::ReadAllText($f); $cu=[regex]::Match($c,'(?m)^  bundleVersion: (\S+)').Groups[1].Value
if([version]$Ban -lt [version]$cu){ throw "Bản $Ban cũ hơn bản đang có $cu" }
[IO.File]::WriteAllText($f,[regex]::Replace($c,'(?m)^  bundleVersion: \S+',"  bundleVersion: $Ban"),$u)
New-Item -ItemType Directory -Force $ra | Out-Null
$q=Start-Process $Unity -ArgumentList '-batchmode','-quit','-projectPath',"`"$p`"",'-executeMethod','XLuc.CaiDat.DungCanh.XuatWindows','-logFile',"`"$ra\unity.log`"" -PassThru; [void]$q.Handle; $q.WaitForExit()
if($q.ExitCode -ne 0){ throw "Unity xuất chưa được, xem $ra\unity.log" }
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize /codepage:65001 "/out:$p\Ban-choi\CapNhat.exe" /r:System.Windows.Forms.dll "$PSScriptRoot\CapNhat.cs"; if($LASTEXITCODE){ throw 'Không biên dịch được CapNhat.cs' }
Add-Type -A System.IO.Compression,System.IO.Compression.FileSystem; Add-Type -Path "$PSScriptRoot\DongGoi.cs" -ReferencedAssemblies System.IO.Compression,System.IO.Compression.FileSystem
$n=[DongGoi]::Lam("$p\Ban-choi","$ra\XLuc-Adventure.zip","$ra\phienban.json",$Ban,$MoTa,'XLuc-Adventure/')
"Đóng gói bản $Ban xong: $n tệp, $([math]::Round((Get-Item "$ra\XLuc-Adventure.zip").Length/1MB,1)) MB"
if($ChiDongGoi){ return }
[IO.File]::WriteAllText("$ra\mota.md","$MoTa`n`nTải **XLuc-Adventure.zip**, giải nén rồi mở XLucAdventure.exe. Ai có bản 1.1.0 trở lên thì mở game, bấm nút cập nhật ở màn đầu là được.`n",$u)
# tạo bản nháp, đưa đủ tệp lên rồi mới công bố, để không ai tải trúng lúc còn thiếu
& $Gh release create "v$Ban" "$ra\XLuc-Adventure.zip" "$ra\phienban.json" --repo $kho --title "XLuc Adventure $Ban" --notes-file "$ra\mota.md" --draft; if($LASTEXITCODE){ throw 'Chưa đưa lên được' }
& $Gh release edit "v$Ban" --repo $kho --draft=false --latest; if($LASTEXITCODE){ throw 'Đã đưa lên bản nháp nhưng chưa công bố được' }
"Xong: https://github.com/$kho/releases/tag/v$Ban"