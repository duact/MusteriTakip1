[CmdletBinding()]
param([string]$SourcePath=".",[string]$OutputDir="./dist",[string]$Name=$null)
$ErrorActionPreference="Stop"
$ExcludeDirNames=@('bin','obj','.vs','.git','AppPackages','artifacts','node_modules','Packages')
$ExcludeFilePatterns=@('*.pdb','*.user','*.suo','*.tmp','*.cache','*.log','*.zip','*.db-wal','*.db-shm')
$SourcePath=(Resolve-Path $SourcePath).Path
if(-not(Test-Path $OutputDir)){New-Item -ItemType Directory -Force -Path $OutputDir|Out-Null}
if(-not $Name -or [string]::IsNullOrWhiteSpace($Name)){
  $folderName=Split-Path -Leaf $SourcePath;$timestamp=Get-Date -Format "yyyyMMdd-HHmm";$Name="$folderName-$timestamp.zip"}
$ZipPath=Join-Path $OutputDir $Name
$root=$SourcePath.TrimEnd('\','/')
$files=Get-ChildItem -Path $SourcePath -Recurse -File -Force|Where-Object{
  $full=$_.FullName;$rel=$full.Substring($root.Length).TrimStart('\','/')
  $parts=$rel -split '[\\/]+'
  $isExcluded=$false
  if($parts.Length -gt 1){foreach($p in $parts[0..($parts.Length-2)]){if($ExcludeDirNames -contains $p){$isExcluded=$true;break}}}
  if($isExcluded){return $false}
  foreach($pat in $ExcludeFilePatterns){if($_.Name -like $pat){return $false}}
  return $true
}
if(Test-Path $ZipPath){Remove-Item $ZipPath -Force}
Add-Type -AssemblyName System.IO.Compression | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem | Out-Null
$fs=[System.IO.File]::Open($ZipPath,[System.IO.FileMode]::Create)
try{
  $zip=New-Object System.IO.Compression.ZipArchive($fs,[System.IO.Compression.ZipArchiveMode]::Create,$false)
  foreach($f in $files){
    $rel=$f.FullName.Substring($root.Length).TrimStart('\','/')
    [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$f.FullName,$rel,[System.IO.Compression.CompressionLevel]::Optimal)|Out-Null
  }
}finally{if($zip){$zip.Dispose()
};$fs.Dispose()}
Write-Host ("Zip olusturuldu: {0}" -f (Resolve-Path $ZipPath).P
ath)

