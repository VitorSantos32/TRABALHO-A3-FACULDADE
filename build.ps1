# build.ps1 - Compila o Zyrex e gera uma distribuicao limpa em dist.
# Contem apenas o executavel, assembly principal e DLLs realmente necessarias em tempo de execucao.
#
# Estrutura em .\dist apos o build:
#   dist\Zyrex.exe                        <- Launcher nativo
#   dist\Zyrex.dll                        <- Assembly principal (com dependencias embutidas via Costura)
#   dist\Zyrex.deps.json                  <- Dependencias do runtime .NET
#   dist\Zyrex.runtimeconfig.json         <- Configuracao de runtime .NET
#   dist\DirectML.dll                    <- DLL nativa de aceleracao DirectML GPU
#   dist\onnxruntime.dll                 <- DLL nativa ONNX Runtime
#   dist\onnxruntime_providers_shared.dll<- Provedor nativo ONNX Runtime
#   dist\System.IO.Ports.dll             <- Suporte a portas seriais (Arduino)
#   dist\System.Management.dll           <- Suporte a WMI/hardware
#   dist\bin\models\*.zyrexmodel          <- Modelos cifrados

param(
    [switch]$ForVMProtect
)

$ErrorActionPreference = 'Stop'
$root     = $PSScriptRoot
$proj     = Join-Path $root 'VSAI\VSAI\Zyrex.csproj'
$baseBuild = Join-Path $root 'VSAI\VSAI\bin\x64\Release\net8.0-windows\win-x64'
$buildOut = Join-Path $baseBuild 'publish'
$dist     = Join-Path $root 'dist'

# Lista de dependencias realmente necessarias para a execucao
$essentialFiles = @(
    'Zyrex.exe',
    'Zyrex.dll',
    'Zyrex.deps.json',
    'Zyrex.runtimeconfig.json',
    'DirectML.dll',
    'onnxruntime.dll',
    'onnxruntime_providers_shared.dll',
    'AntWpf.dll',
    'Gma.System.MouseKeyHook.dll',
    'MaterialDesignColors.dll',
    'MaterialDesignThemes.Wpf.dll',
    'Microsoft.ML.OnnxRuntime.dll',
    'Microsoft.Xaml.Behaviors.dll',
    'Newtonsoft.Json.dll',
    'SharpGen.Runtime.COM.dll',
    'SharpGen.Runtime.dll',
    'System.CodeDom.dll',
    'System.IO.Pipelines.dll',
    'System.IO.Ports.dll',
    'System.Management.dll',
    'System.Numerics.Tensors.dll',
    'System.Runtime.dll',
    'System.Text.Encodings.Web.dll',
    'System.Text.Json.dll',
    'Vortice.Direct3D11.dll',
    'Vortice.DirectX.dll',
    'Vortice.DXGI.dll',
    'Vortice.Mathematics.dll',
    'XamlRadialProgressBar.dll'
)

# ---- Compilacao ----
Write-Host "==== Publicando Zyrex ====" -ForegroundColor Cyan
dotnet publish $proj -c Release -r win-x64 --self-contained false -p:Platform=x64 -p:Engine=DirectML
if ($LASTEXITCODE -ne 0) { throw "Falha na publicacao do Zyrex" }

# Limpa a dist antiga e recria
if (Test-Path $dist) { Remove-Item $dist -Recurse -Force -ErrorAction SilentlyContinue }
New-Item -ItemType Directory -Force -Path $dist | Out-Null

# Copia APENAS as dependencias uteis para a execucao
Write-Host "==== Copiando arquivos essenciais para dist ====" -ForegroundColor Cyan
foreach ($file in $essentialFiles) {
    $src = Join-Path $buildOut $file
    if (-not (Test-Path $src)) {
        $src = Join-Path $baseBuild $file
    }
    if (Test-Path $src) {
        Copy-Item $src -Destination $dist -Force
        Write-Host "  + $file" -ForegroundColor Green
    } else {
        Write-Warning "Arquivo essencial nao encontrado: $file"
    }
}

Write-Host ""
Write-Host "Build OK! Pasta dist limpa e pronta." -ForegroundColor Green
Write-Host "  Arquivos em dist:" -ForegroundColor Cyan
Get-ChildItem $dist -File | ForEach-Object { Write-Host "    $($_.Name)" -ForegroundColor Gray }


# ---- Pre-criptografia dos modelos ----
$modelsTarget = Join-Path $dist 'bin\models'
New-Item -ItemType Directory -Force -Path $modelsTarget | Out-Null
$modelsSrc = Join-Path $root 'models'

function Protect-OnnxModel {
    param([string]$InputPath, [string]$OutputPath)

    Add-Type -AssemblyName System.Security

    $masterSecret = [System.Text.Encoding]::UTF8.GetBytes("ZYREX-MODEL-PROT-2025-`$ECRET-KEY!")
    $saltStr      = [System.Text.Encoding]::UTF8.GetBytes("ZYREX-SALT-2025-MODELS")
    $sha          = [System.Security.Cryptography.SHA256]::Create()
    $salt         = $sha.ComputeHash($saltStr)

    $kdf = New-Object System.Security.Cryptography.Rfc2898DeriveBytes(
        $masterSecret, $salt, 100000,
        [System.Security.Cryptography.HashAlgorithmName]::SHA256)
    $key = $kdf.GetBytes(32)
    $kdf.Dispose()

    $iv  = [byte[]]::new(16)
    $rng = New-Object System.Security.Cryptography.RNGCryptoServiceProvider
    $rng.GetBytes($iv)
    $rng.Dispose()

    $aes         = [System.Security.Cryptography.Aes]::Create()
    $aes.Key     = $key
    $aes.IV      = $iv
    $aes.Mode    = [System.Security.Cryptography.CipherMode]::CBC
    $aes.Padding = [System.Security.Cryptography.PaddingMode]::PKCS7

    $plaintext = [System.IO.File]::ReadAllBytes($InputPath)
    $ms        = New-Object System.IO.MemoryStream
    $encryptor = $aes.CreateEncryptor()
    $cs        = New-Object System.Security.Cryptography.CryptoStream($ms, $encryptor, [System.Security.Cryptography.CryptoStreamMode]::Write)
    $cs.Write($plaintext, 0, $plaintext.Length)
    $cs.FlushFinalBlock()
    $ciphertext = $ms.ToArray()
    $cs.Dispose(); $ms.Dispose(); $aes.Dispose()

    $hmacInput = [byte[]]($iv + $ciphertext)
    $hmac      = [System.Security.Cryptography.HMACSHA256]::new()
    $hmac.Key  = $key
    $mac       = $hmac.ComputeHash($hmacInput)
    $hmac.Dispose()

    $fs = New-Object System.IO.FileStream($OutputPath, [System.IO.FileMode]::Create, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    $bw = New-Object System.IO.BinaryWriter($fs)
    $bw.Write([System.Text.Encoding]::ASCII.GetBytes("ZYRX"))
    $bw.Write([int]1)
    $bw.Write([int]$iv.Length)
    $bw.Write($iv)
    $bw.Write([int]$mac.Length)
    $bw.Write($mac)
    $bw.Write([int]$ciphertext.Length)
    $bw.Write($ciphertext)
    $bw.Dispose(); $fs.Dispose()
    $sha.Dispose()
}

if (Test-Path $modelsSrc) {
    $onnxFiles = Get-ChildItem $modelsSrc -Filter '*.onnx'
    if ($onnxFiles.Count -gt 0) {
        Write-Host "==== Cifrando modelos ====" -ForegroundColor Cyan
        foreach ($f in $onnxFiles) {
            $outName = [System.IO.Path]::ChangeExtension($f.Name, ".zyrexmodel")
            $outPath = Join-Path $modelsTarget $outName
            Write-Host "  $($f.Name) -> $outName" -ForegroundColor Yellow
            Protect-OnnxModel -InputPath $f.FullName -OutputPath $outPath
        }
        Write-Host "  $($onnxFiles.Count) modelo(s) cifrado(s)." -ForegroundColor Green
    } else {
        Write-Host "Aviso: Nenhum modelo .onnx em: $modelsSrc" -ForegroundColor Yellow
    }
}
