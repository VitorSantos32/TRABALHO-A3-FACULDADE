# pack.ps1 - Limpa a distribuicao local e empacota em Zyrex.zip pronto para envio.
#
# Uso:  powershell -ExecutionPolicy Bypass -File .\pack.ps1
#       powershell -ExecutionPolicy Bypass -File .\pack.ps1 -NoBuild
#       powershell -ExecutionPolicy Bypass -File .\pack.ps1 -NoZip

param(
    [switch]$NoBuild,
    [switch]$NoZip
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$dist = Join-Path $root 'dist'

if (-not $NoBuild) {
    & powershell -ExecutionPolicy Bypass -File (Join-Path $root 'build.ps1')
    if ($LASTEXITCODE -ne 0) { throw "build.ps1 falhou" }
}

if (-not (Test-Path $dist)) { throw "Diretorio dist nao encontrado. Execute sem -NoBuild primeiro." }

# ---- Substituição do binário protegido pelo VMProtect ----
$vmpDll = Join-Path $dist 'Zyrex.vmp.dll'
$vmpExe = Join-Path $dist 'Zyrex.vmp.exe'

if (Test-Path $vmpDll) {
    Remove-Item (Join-Path $dist 'Zyrex.dll') -Force -ErrorAction SilentlyContinue
    Rename-Item $vmpDll "Zyrex.dll" -Force
    Write-Host "  [OK] Zyrex.vmp.dll detectado e substituido com sucesso para dist\Zyrex.dll!" -ForegroundColor Green
} elseif (Test-Path $vmpExe) {
    Remove-Item (Join-Path $dist 'Zyrex.exe') -Force -ErrorAction SilentlyContinue
    Rename-Item $vmpExe "Zyrex.exe" -Force
    Write-Host "  [OK] Zyrex.vmp.exe detectado e substituido para dist\Zyrex.exe!" -ForegroundColor Green
} else {
    Write-Host "  [AVISO] Nenhum Zyrex.vmp.dll detectado na pasta dist." -ForegroundColor Yellow
    Write-Host "  Certifique-se de compilar o dist\Zyrex.dll no VMProtect antes do envio final aos clientes!" -ForegroundColor Yellow
}

# ---- Limpeza das dependencias temporarias do resolver do VMProtect ----
# Mantemos apenas o assembly principal protegido, launcher nativo, runtime configs e dependencias de execucao:
Write-Host "==== Limpando arquivos temporarios do resolver do VMProtect ====" -ForegroundColor Cyan

$vmpProc = Get-Process VMProtect* -ErrorAction SilentlyContinue
if ($vmpProc) {
    Write-Host "  [AVISO] O processo do VMProtect ainda esta aberto na memoria e pode bloquear a exclusao de DLLs." -ForegroundColor Yellow
    Write-Host "  Recomendado: Feche a janela do VMProtect para liberar todas as travas de arquivo." -ForegroundColor Yellow
}

$keepFiles = @(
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

$removed = 0
Get-ChildItem $dist -File | ForEach-Object {
    if ($_.Name -notin $keepFiles -and $_.Name -ne 'manifest.txt') {
        Remove-Item $_.FullName -Force -ErrorAction SilentlyContinue
        $removed++
    }
}

Write-Host "  Removidos $removed arquivos e DLLs de referencia temporarias." -ForegroundColor Green
Write-Host "  Arquivos mantidos na raiz de dist:"
Get-ChildItem $dist -File | ForEach-Object { Write-Host "    $($_.Name)" -ForegroundColor Gray }

# Arquivos locais e configuracoes pessoais a serem limpos para distribuicao.
$userFiles = @(
    'license.key', 'binding.cfg', 'colors.cfg', 'dropdown.cfg', 'filelocations.cfg',
    'minimize.cfg', 'performance-helper.cfg', 'toggles.cfg', 'controller-map.cfg', 'kmboxnet.cfg'
)

$bin = Join-Path $dist 'bin'
if (Test-Path $bin) {
    foreach ($f in $userFiles) {
        $p = Join-Path $bin $f
        if (Test-Path $p) { Remove-Item $p -Force }
    }

    $cfgDir = Join-Path $bin 'configs'
    if (Test-Path $cfgDir) {
        Get-ChildItem $cfgDir -File -Filter '*.cfg' -ErrorAction SilentlyContinue | Remove-Item -Force
    }

    foreach ($d in @('images', 'labels')) {
        $dd = Join-Path $bin $d
        if (Test-Path $dd) {
            Get-ChildItem $dd -Recurse -Force -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}

Get-ChildItem $dist -File -Filter '*.log' -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
if (Test-Path $bin) {
    Get-ChildItem $bin -File -Filter '*.log' -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
}

# ---- Geracao do manifest.txt ----
Write-Host "==== Gerando manifest.txt ====" -ForegroundColor Cyan
$manifestFile = Join-Path $dist 'manifest.txt'
if (Test-Path $manifestFile) { Remove-Item $manifestFile -Force }

$rels = Get-ChildItem $dist -Recurse -File |
    ForEach-Object { $_.FullName.Substring($dist.Length + 1) } |
    Where-Object { $_ -ne 'manifest.txt' } |
    Sort-Object

Set-Content -Path $manifestFile -Value $rels -Encoding ASCII
Write-Host "manifest.txt gerado: $($rels.Count) arquivos" -ForegroundColor Green

# ---- Verificacao ----
Write-Host ""
Write-Host "==== Verificacao de Seguranca ====" -ForegroundColor Cyan
if (Test-Path $bin) {
    $zyrexModels  = @(Get-ChildItem (Join-Path $bin 'models') -Filter '*.zyrexmodel' -ErrorAction SilentlyContinue)
    $onnxRaw     = @(Get-ChildItem (Join-Path $bin 'models') -Filter '*.onnx'      -ErrorAction SilentlyContinue)
    $leftoverKey = Test-Path (Join-Path $bin 'license.key')
    $leftoverCfg = @(Get-ChildItem $bin -Filter '*.cfg' -ErrorAction SilentlyContinue).Count

    Write-Host ("Modelos cifrados (.zyrexmodel): {0}" -f $zyrexModels.Count)
    foreach ($m in $zyrexModels) { Write-Host "  + $($m.Name)" -ForegroundColor Green }

    if ($onnxRaw.Count -gt 0) {
        Write-Host "AVISO: Modelos .onnx puros detectados na dist!" -ForegroundColor Red
        foreach ($m in $onnxRaw) { Write-Host "  ! $($m.Name)" -ForegroundColor Red }
    }

    Write-Host ("license.key={0}  loose .cfg={1}" -f $leftoverKey, $leftoverCfg)
}

# ---- Compactacao ----
if (-not $NoZip) {
    $out = Join-Path $root 'Zyrex.zip'
    if (Test-Path $out) { Remove-Item $out -Force }
    Write-Host ""
    Write-Host "Compactando -> Zyrex.zip..." -ForegroundColor Cyan
    Compress-Archive -Path (Join-Path $dist '*') -DestinationPath $out -CompressionLevel Optimal
    $sizeMb = [math]::Round((Get-Item $out).Length / 1MB, 1)
    Write-Host "Criado: $out ($sizeMb MB)" -ForegroundColor Green
}

Write-Host ""
Write-Host "Processo concluido. Distribuicao limpa pronta." -ForegroundColor Green
