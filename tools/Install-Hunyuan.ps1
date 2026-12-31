# Windows x64. See https://huggingface.co/tencent/Hunyuan-MT-7B/blob/main/License.txt
[CmdletBinding()]
param([string]$Directory = (Join-Path $env:LOCALAPPDATA 'RoboLab\Translation'))

$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Path $Directory -Force | Out-Null

function Get-VerifiedArtifact([string]$Url, [string]$File, [string]$Hash) {
    $exists = Test-Path -LiteralPath $File
    $target = if ($exists) { $File } else { "$File.part" }
    if (!$exists) {
        Write-Output "Downloading $(Split-Path -Leaf $File)"
        curl.exe -fL --retry 3 --connect-timeout 20 -C - -o $target $Url
        if ($LASTEXITCODE -ne 0) { throw "Download failed for $target. Run the script again to resume." }
    }
    if ((Get-FileHash -Algorithm SHA256 -LiteralPath $target).Hash -ne $Hash) {
        throw "SHA-256 mismatch for $target. Check the file before retrying."
    }
    if (!$exists) { Move-Item -LiteralPath $target -Destination $File }
    Write-Output "Verified $(Split-Path -Leaf $File)"
}

$zip = Join-Path $Directory 'llama-b13837-bin-win-vulkan-x64.zip'
$llama = Join-Path $Directory 'llama-b13837'
$model = Join-Path $Directory 'Hunyuan-MT-7B.Q4_K_M.gguf'
Get-VerifiedArtifact 'https://github.com/ggml-org/llama.cpp/releases/download/b13837/llama-b13837-bin-win-vulkan-x64.zip' `
    $zip 'ec871399ee85e862c5c4062e423d11ecbaeefb13707724241fae65d44aad5ccd'
if (!(Test-Path -LiteralPath (Join-Path $llama 'llama-server.exe'))) {
    Expand-Archive -LiteralPath $zip -DestinationPath $llama -Force
}
Get-VerifiedArtifact 'https://huggingface.co/mradermacher/Hunyuan-MT-7B-GGUF/resolve/e931b061dc6836d2c921eabf822b1d6324778564/Hunyuan-MT-7B.Q4_K_M.gguf' `
    $model '08b4dd8f25002592526194defd2481febcc9008fe37e67accde9bbe29d28cecf'
