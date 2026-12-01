# SkillHub 每日备份脚本（计划任务 02:00 执行）
# 备份内容：SQL Server 完整备份 + storage 文件目录；保留 7 天

param(
    [string]$BackupRoot = "D:\SkillHubBackup",
    [string]$StorageRoot = "C:\SkillHub\storage",
    [string]$SqlServerInstance = ".\SQLEXPRESS",
    [string]$DbName = "SkillHub",
    [int]$KeepDays = 7
)

$ErrorActionPreference = "Stop"
$stamp = Get-Date -Format "yyyyMMdd_HHmmss"
$dayDir = Join-Path $BackupRoot $stamp
New-Item -ItemType Directory -Path $dayDir -Force | Out-Null

Write-Host "=== SkillHub 备份开始 $stamp ==="

# 1) 数据库完整备份
$sqlBackup = Join-Path $dayDir "$DbName.bak"
Invoke-Sqlcmd -ServerInstance $SqlServerInstance -Query `
    "BACKUP DATABASE [$DbName] TO DISK = N'$sqlBackup' WITH INIT, COMPRESSION, STATS = 10"
Write-Host "数据库备份完成: $sqlBackup"

# 2) 文件目录备份
$filesBackup = Join-Path $dayDir "storage"
robocopy $StorageRoot $filesBackup /MIR /R:2 /W:5 | Out-Null
Write-Host "文件目录备份完成: $filesBackup"

# 3) 清理过期备份（保留 $KeepDays 天）
Get-ChildItem $BackupRoot -Directory |
    Where-Object { $_.CreationTime -lt (Get-Date).AddDays(-$KeepDays) } |
    Remove-Item -Recurse -Force
Write-Host "过期备份清理完成（保留 $KeepDays 天）"

# 4) 磁盘空间检查（< 10GB 告警）
$drive = Get-PSDrive (Split-Path $BackupRoot -Qualifier).TrimEnd(':')
$freeGb = [math]::Round($drive.Free / 1GB, 1)
if ($freeGb -lt 10) {
    Write-Warning "备份盘剩余空间不足 10GB（当前 ${freeGb}GB），请清理或扩容！"
    # TODO: 接邮件/企业微信告警
}

Write-Host "=== 备份完成 ==="
