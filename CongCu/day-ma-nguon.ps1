# Đưa mã nguồn lên GitHub qua API, không cần cài Git. Chỉ gửi những tệp đã đổi.
# Dùng: & .\CongCu\day-ma-nguon.ps1 -LoiNhan "Sửa gì thì ghi ở đây"      (thêm -ChiXem để xem danh sách, không gửi)
param([string]$LoiNhan='Cập nhật',[switch]$ChiXem,[string]$Gh='E:\XLUC\gh-cli\bin\gh.exe')
$ErrorActionPreference='Stop'; $u=New-Object Text.UTF8Encoding($false); [Console]::OutputEncoding=$u; $p=Split-Path $PSScriptRoot
$kho=[regex]::Match([IO.File]::ReadAllText("$p\Assets\XLuc\Ma\CapNhatGame.cs"),'const string Kho = "([\w.-]+/[\w.-]+)"').Groups[1].Value
# danh sách gửi: khớp với .gitignore
$bo='^Assets/XLuc/SinhRa(/|\.meta$)|^Assets/XLuc/XLucAdventure\.unity(\.meta)?$|^Assets/StreamingAssets/khuc(/|\.meta$)'
$ds=@('.gitignore','README.md','DOC-TRUOC.txt','GHI-CONG-MODEL.md' | ForEach-Object { Get-Item -Force "$p\$_" })+@('Assets','Packages','ProjectSettings','CongCu' | ForEach-Object { Get-ChildItem "$p\$_" -Recurse -File })
$tep=foreach($f in $ds){ $r=$f.FullName.Substring($p.Length+1).Replace('\','/'); if($r -notmatch $bo){ [pscustomobject]@{r=$r;f=$f.FullName;n=$f.Length} } }
"$(@($tep).Count) tệp, $([math]::Round(($tep | Measure-Object n -Sum).Sum/1MB,1)) MB"
if($ChiXem){ $tep | Sort-Object n -Descending | Select-Object -First 6 | ForEach-Object { "  $([math]::Round($_.n/1MB,1)) MB $($_.r)" }; return }
function Goi-Api($cach,$duong,$than){ $t=[IO.Path]::GetTempFileName(); try{ [IO.File]::WriteAllText($t,$than,$u); for($i=0;;$i++){ $k=& $Gh api -X $cach "repos/$kho/$duong" --input $t; if($LASTEXITCODE -eq 0){ return ($k -join "`n" | ConvertFrom-Json) }; if($i -ge 3){ throw "GitHub từ chối $duong" }; Start-Sleep (5*($i+1)) } } finally { Remove-Item $t } }
function Chu-Json($s){ $s | ConvertTo-Json -Compress }
# ký tên bằng địa chỉ noreply của GitHub để không lộ email
$toi=& $Gh api user | ConvertFrom-Json; $nguoi=@{name=$toi.login;email="$($toi.id)+$($toi.login)@users.noreply.github.com"} | ConvertTo-Json -Compress
$ErrorActionPreference='Continue'; $cu=@{}; $cha=(& $Gh api "repos/$kho/git/ref/heads/main" --jq .object.sha 2>$null)
$trong=$LASTEXITCODE -ne 0; $ErrorActionPreference='Stop'
if($trong){ $r=Goi-Api PUT 'contents/README.md' ('{"message":"Bat dau","branch":"main","content":"'+[Convert]::ToBase64String([IO.File]::ReadAllBytes("$p\README.md"))+'","author":'+$nguoi+',"committer":'+$nguoi+'}'); $cha=$r.commit.sha }
(& $Gh api "repos/$kho/git/trees/$($cha)?recursive=1" | ConvertFrom-Json).tree | Where-Object type -eq 'blob' | ForEach-Object { $cu[$_.path]=$_.sha }
$sha1=[Security.Cryptography.SHA1]::Create(); $muc=New-Object Collections.Generic.List[string]; $co=@{}; $gui=0
foreach($x in $tep){
  $co[$x.r]=1; $d=[IO.File]::ReadAllBytes($x.f); $dau=[Text.Encoding]::ASCII.GetBytes("blob $($d.Length)`0"); [void]$sha1.Initialize(); [void]$sha1.TransformBlock($dau,0,$dau.Length,$null,0); [void]$sha1.TransformFinalBlock($d,0,$d.Length); $h=[BitConverter]::ToString($sha1.Hash).Replace('-','').ToLower()
  if($cu[$x.r] -eq $h){ continue }
  if($d.Length -lt 300KB -and $x.r -match '\.(cs|meta|json|txt|md|ps1|uxml|uss|shader|hlsl|asset|gitignore)$'){ $chu=$u.GetString($d); if([Linq.Enumerable]::SequenceEqual($u.GetBytes($chu),$d)){ $muc.Add('{"path":'+(Chu-Json $x.r)+',"mode":"100644","type":"blob","content":'+(Chu-Json $chu)+'}'); $gui++; continue } }
  $k=Goi-Api POST 'git/blobs' ('{"encoding":"base64","content":"'+[Convert]::ToBase64String($d)+'"}'); if($k.sha -ne $h){ throw "Sai mã $($x.r)" }
  $muc.Add('{"path":'+(Chu-Json $x.r)+',"mode":"100644","type":"blob","sha":"'+$h+'"}'); $gui++; Start-Sleep -Milliseconds 300
}
foreach($k in $cu.Keys){ if(-not $co[$k]){ $muc.Add('{"path":'+(Chu-Json $k)+',"mode":"100644","type":"blob","sha":null}') } }
if($muc.Count -eq 0){ 'Không có gì mới.'; return }
$goc=(& $Gh api "repos/$kho/git/commits/$cha" --jq .tree.sha)
# chia nhỏ để mỗi lần gửi không quá nặng
$i=0; while($i -lt $muc.Count){ $nhom=New-Object Collections.Generic.List[string]; $nang=0; while($i -lt $muc.Count -and $nhom.Count -lt 150 -and $nang -lt 3MB){ $nhom.Add($muc[$i]); $nang+=$muc[$i].Length; $i++ }; $goc=(Goi-Api POST 'git/trees' ('{"base_tree":"'+$goc+'","tree":['+($nhom -join ',')+']}')).sha }
$moi=(Goi-Api POST 'git/commits' ('{"message":'+(Chu-Json $LoiNhan)+',"tree":"'+$goc+'","parents":["'+$cha+'"],"author":'+$nguoi+',"committer":'+$nguoi+'}')).sha
[void](Goi-Api PATCH 'git/refs/heads/main' ('{"sha":"'+$moi+'"}'))
"Xong: $gui tệp mới hoặc đã đổi, https://github.com/$kho"