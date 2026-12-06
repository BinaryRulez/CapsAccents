# CapsAccents - install or update in one command (no administrator rights needed):
#
#   irm https://raw.githubusercontent.com/BinaryRulez/CapsAccents/main/install.ps1 | iex
#
# Downloads CapsAccents.exe from the latest GitHub release, checks its SHA-256, then runs it with
# --install (which installs or updates for the current user and starts CapsAccents).

& {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue'   # much faster downloads in Windows PowerShell 5.1
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

    $repo    = 'BinaryRulez/CapsAccents'
    $headers = @{ 'User-Agent' = 'CapsAccents-install-script'; 'Accept' = 'application/vnd.github+json' }

    Write-Host 'CapsAccents: looking for the latest release...'
    $release = Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/releases/latest" -Headers $headers -UseBasicParsing
    $exeAsset  = $release.assets | Where-Object { $_.name -eq 'CapsAccents.exe' } | Select-Object -First 1
    $sumsAsset = $release.assets | Where-Object { $_.name -eq 'SHA256SUMS.txt' } | Select-Object -First 1
    if (-not $exeAsset) { throw "Release $($release.tag_name) has no CapsAccents.exe." }

    $folder = Join-Path ([IO.Path]::GetTempPath()) ('CapsAccents-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $folder | Out-Null
    $exe = Join-Path $folder 'CapsAccents.exe'

    Write-Host "CapsAccents: downloading $($release.tag_name)..."
    Invoke-WebRequest -Uri $exeAsset.browser_download_url -OutFile $exe -Headers $headers -UseBasicParsing

    if ($sumsAsset) {
        $sums = (Invoke-WebRequest -Uri $sumsAsset.browser_download_url -Headers $headers -UseBasicParsing).Content
        if ($sums -is [byte[]]) { $sums = [Text.Encoding]::UTF8.GetString($sums) }
        $expected = ($sums -split "`n" | Where-Object { $_ -match '\sCapsAccents\.exe\s*$' } | Select-Object -First 1) -replace '\s.*$', ''
        $actual = (Get-FileHash -Path $exe -Algorithm SHA256).Hash
        if (-not $expected -or $expected -ne $actual) {
            Remove-Item -Recurse -Force $folder
            throw "SHA-256 mismatch for CapsAccents.exe (expected '$expected', got '$actual')."
        }
        Write-Host 'CapsAccents: SHA-256 verified.'
    }

    Write-Host 'CapsAccents: installing...'
    # Not "Start-Process -Wait": it would also wait for CapsAccents itself, which keeps running.
    $process = Start-Process -FilePath $exe -ArgumentList '--install' -PassThru
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) { throw "Installation failed (exit code $($process.ExitCode)). See $env:TEMP\CapsAccents.log" }
    Remove-Item -Recurse -Force $folder -ErrorAction SilentlyContinue

    Write-Host "CapsAccents $($release.tag_name) is installed and running: look for the $([char]0xC9) icon near the clock." -ForegroundColor Green
}
