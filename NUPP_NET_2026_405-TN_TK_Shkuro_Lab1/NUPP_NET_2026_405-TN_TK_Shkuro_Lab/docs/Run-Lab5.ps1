# Run from the solution folder. The database and test identities stay outside Git.
param(
    [string]$Dotnet = 'D:\dotnet\dotnet.exe',
    [int]$Port = 5245
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not (Test-Path $Dotnet)) { $Dotnet = 'dotnet' }
$data = Join-Path ([System.IO.Path]::GetTempPath()) ("UniversityLab5-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $data | Out-Null
$env:UNIVERSITY_DB_PATH = Join-Path $data "university.db"
Copy-Item (Join-Path $root "university-lab3.db") $env:UNIVERSITY_DB_PATH
$env:UNIVERSITY_KEYS_PATH = Join-Path $data "keys"
$env:UNIVERSITY_ADMIN_EMAIL = "admin@example.test"
$env:UNIVERSITY_ADMIN_PASSWORD = "Aa1!" + [Guid]::NewGuid().ToString("N")
$env:UNIVERSITY_TEACHER_EMAIL = "teacher@example.test"
$env:UNIVERSITY_TEACHER_PASSWORD = "Aa1!" + [Guid]::NewGuid().ToString("N")
Write-Host "Swagger: http://127.0.0.1:$Port/swagger"
Write-Host "Administrator: $env:UNIVERSITY_ADMIN_EMAIL"
Write-Host "Password: $env:UNIVERSITY_ADMIN_PASSWORD"
Write-Host "Teacher: $env:UNIVERSITY_TEACHER_EMAIL"
Write-Host "Password: $env:UNIVERSITY_TEACHER_PASSWORD"
Write-Host "Temporary data: $data"
Write-Host "These randomly generated passwords are for local tests only."
try {
    & $Dotnet run --project (Join-Path $root 'UniversityManagement.REST') --no-launch-profile --urls "http://127.0.0.1:$Port"
} finally {
    Remove-Item Env:UNIVERSITY_ADMIN_PASSWORD, Env:UNIVERSITY_TEACHER_PASSWORD -ErrorAction SilentlyContinue
}
