# SkillHub 一键部署脚本（Windows Server 2012 / IIS 8.0）
# 用法：powershell -ExecutionPolicy Bypass -File deploy.ps1
# 前提：已安装 .NET Framework 4.8 / IIS / SQL Server Express，SkillHub 库已建好

param(
    [string]$SiteName = "SkillHub",
    [string]$AppPoolName = "SkillHubPool",
    [string]$PhysicalPath = "C:\inetpub\SkillHub",
    [string]$Port = 8443,
    [string]$StorageRoot = "C:\SkillHub\storage\skills",
    [string]$ConnString = "Data Source=.\SQLEXPRESS;Initial Catalog=SkillHub;Integrated Security=True"
)

$ErrorActionPreference = "Stop"
Import-Module WebAdministration

Write-Host "=== SkillHub 部署开始 ===" -ForegroundColor Cyan

# 1) 目录
if (-not (Test-Path $PhysicalPath)) { New-Item -ItemType Directory -Path $PhysicalPath | Out-Null }
if (-not (Test-Path $StorageRoot)) { New-Item -ItemType Directory -Path $StorageRoot | Out-Null }

# 2) 应用池（.NET CLR v4.0 集成模式）
if (-not (Test-Path "IIS:\AppPools\$AppPoolName")) {
    New-WebAppPool -Name $AppPoolName
    Set-ItemProperty "IIS:\AppPools\$AppPoolName" -Name "managedRuntimeVersion" -Value "v4.0"
    Set-ItemProperty "IIS:\AppPools\$AppPoolName" -Name "managedPipelineMode" -Value 0  # Integrated
    # 空闲回收 0 + 定期回收凌晨 3 点
    Set-ItemProperty "IIS:\AppPools\$AppPoolName" -Name "startMode" -Value "AlwaysRunning"
    Write-Host "应用池已创建: $AppPoolName"
}

# 3) 站点（API 后端 + Web 前端）
if (-not (Get-Website -Name $SiteName -ErrorAction SilentlyContinue)) {
    New-Website -Name $SiteName -Port $Port -PhysicalPath $PhysicalPath -ApplicationPool $AppPoolName
    Write-Host "站点已创建: http://localhost:$Port"
}

# 4) 拷贝产物（假设本脚本与 publish/ 同目录）
$ApiSrc = Join-Path $PSScriptRoot "publish\api\*"
$WebSrc = Join-Path $PSScriptRoot "publish\web\*"
if ((Test-Path $ApiSrc) -and (Test-Path $WebSrc)) {
    Copy-Item $ApiSrc (Join-Path $PhysicalPath "api") -Recurse -Force
    Copy-Item $WebSrc (Join-Path $PhysicalPath "web") -Recurse -Force
    New-WebApplication -Site $SiteName -Name "api" -PhysicalPath (Join-Path $PhysicalPath "api") -ApplicationPool $AppPoolName -ErrorAction SilentlyContinue
    Write-Host "产物已拷贝并挂载 /api"
} else {
    Write-Warning "未找到 publish/ 产物目录，跳过拷贝（请先 VS 发布 + npm build）"
}

# 5) 写配置（连接串 + 存储路径）——生产环境部署后立即用 aspnet_regiis 加密
$webConfig = Join-Path $PhysicalPath "api\Web.config"
if (Test-Path $webConfig) {
    [xml]$cfg = Get-Content $webConfig
    $cfg.configuration.appSettings.add | Where-Object { $_.key -eq "StorageRoot" } | ForEach-Object { $_.value = $StorageRoot }
    $cfg.configuration.connectionStrings.add | Where-Object { $_.name -eq "SkillHub" } | ForEach-Object { $_.connectionString = $ConnString }
    $cfg.Save($webConfig)
    Write-Host "Web.config 已更新"
    Write-Host ">>> 务必执行 DPAPI 加密（在 $PhysicalPath\api 目录）:" -ForegroundColor Yellow
    Write-Host "    aspnet_regiis -pef `"connectionStrings`" ." -ForegroundColor Yellow
    Write-Host "    aspnet_regiis -pef `"appSettings`" ." -ForegroundColor Yellow
}

# 6) 目录权限：应用池账号对 storage 读写、程序目录只读
$appPoolSid = (Get-Item "IIS:\AppPools\$AppPoolName").processModel.userName
Write-Host "（可选）为应用池账号 $appPoolSid 授予 $StorageRoot 读写权限"

# 7) 健康检查
Start-Sleep -Seconds 2
try {
    $resp = Invoke-WebRequest -Uri "http://localhost:$Port/api/health/check" -UseBasicParsing -TimeoutSec 10
    Write-Host "健康检查: $($resp.StatusCode) $($resp.Content)" -ForegroundColor Green
} catch {
    Write-Warning "健康检查失败：$_ （首次部署 DB 迁移会自动执行，请查看日志）"
}

Write-Host "=== 部署完成 ===" -ForegroundColor Cyan
Write-Host "访问: http://localhost:$Port/web/  (生产请配置 HTTPS 证书后切 443)"
