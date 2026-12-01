# SkillHub · 企业技能共享协同平台

> 团队内部技能包（Skill）的上传、审核、共享、下载与治理平台。
> 单机部署 · 零外部中间件 · Windows Server 友好。

## 功能特性

- **技能全生命周期**：zip 上传（安全扫描：路径穿越/zip 炸弹/敏感信息）→ 审核（平台/直属上级/免审白名单）→ 上架 → 版本管理 → 下载审计
- **可见性治理**：全员 / 部门 / 私有三档，服务端统一过滤（防绕过）
- **评分评价**：1-5 星 + 评论（一人一评可修改），平均分联动列表排序
- **组织架构**：部门 / 直属上级（上下级审核模式）/ 角色三档（employee/reviewer/admin）
- **管理控制台**：批量建号（随机密码一次性返回）、用户启停、免审白名单、审计日志、技能下架/恢复
- **仪表盘**：统计卡（技能/下载/用户/评价）、热门下载、最近更新、系统健康
- **安全**：BCrypt 密码、JWT Cookie（HttpOnly + SameSite）、refresh token 轮换、登录锁定、SHA-256 版本校验、审计日志只追加

## 技术栈

| 层 | 技术 |
|---|---|
| 后端 | .NET Framework 4.8 · ASP.NET Web API 2（OWIN 自宿主）· Dapper |
| 数据库 | SQL Server Express 2019（DbUp 迁移，表结构自动建） |
| 前端 | Vue 3 · Vite · 原生 CSS（GitHub Primer 风格） |
| 认证 | JWT（access 15min + refresh 7d 轮换）+ BCrypt(cost 12) |

**架构**：依赖倒置——`SkillHub.Core`（领域层）定义仓储契约，`SkillHub.Data`（Dapper 实现）与 `SkillHub.Api`（OWIN 自宿主控制器）依赖抽象。单进程单端口：API 与前端静态文件由同一自宿主进程提供，**无需 IIS / 无需 Node 运行时**。

## 快速开始（开发）

```cmd
:: 1) 还原 + 编译 + 启动后端（8090）+ 启动前端 dev server（5173）
run-dev.cmd

:: 2) 浏览器打开
http://127.0.0.1:5173
```

前提：VS 2022（MSBuild）、SQL Server Express 本机实例（`localhost\SQLEXPRESS`）、Node.js 18+（或 WorkBuddy 内置 node）。

首次启动自动建库迁移 + 种子管理员（看日志 `SkillHub.Api\bin\skillhub.log`）。

## 生产部署（Windows Server）

详见部署包内 `README-DEPLOY.md`。概要：

```cmd
:: 管理员运行一键安装（SQL 静默安装 → 建库 → 随机密钥 → 服务注册 → 健康验证）
install-all.cmd
```

- 单 Windows 服务 `SkillHubSvc`（崩溃自动重启），监听 `+:8090`
- 表结构由 DbUp 启动自动迁移
- 升级 = 停服务 → 覆盖 app → 启服务

## 目录结构

```
SkillHub/
├─ SkillHub.Core/      # 领域层：模型/服务/仓储契约（无外部依赖）
├─ SkillHub.Data/      # 数据层：Dapper 仓储实现 + DbUp 迁移脚本
├─ SkillHub.Api/       # API 层：OWIN 自宿主（控制台/Windows 服务双模式）
├─ SkillHub.Web/       # 前端：Vue 3 + Vite（GitHub Primer 风格）
├─ scripts/            # 数据库初始化脚本（独立执行用）
├─ run-dev.cmd         # 开发一键启动
├─ rebuild.cmd         # 强制全量重编
└─ release-build.cmd   # Release 构建 + 前端打包
```

## API 概览

```
POST /api/auth/login|logout|refresh|change-password     认证
GET  /api/auth/me                                        当前用户
GET  /api/skills/list?keyword=&categoryId=&sortBy=      列表（可见性过滤）
GET  /api/skills/detail?id=                              详情（含版本）
POST /api/skills/upload                                   上传（multipart zip）
GET  /api/skills/download?id=&versionId=                  下载（审计留痕）
POST /api/skills/rate?skillId=&rating=&comment=          评分评价（UPSERT）
GET  /api/skills/categories|stats|trending               分类/统计/热门
GET  /api/review/tasks  POST /api/review/approve|reject  审核
POST /api/admin/batchcreate|setactive|resetpassword      用户管理
GET  /api/admin/users|audit|whitelist                    查询
POST /api/admin/whitelistadd|whitelistremove             白名单
POST /api/admin/offlineskill|restoreskill                治理
GET  /api/health/check                                    健康检查（匿名）
```

## 安全基线

- 密码 BCrypt cost 12；首登强制改密
- Access token 15 分钟，refresh 7 天（哈希存储、轮换撤销、改密全失效）
- 上传安全链：路径穿越 → zip 炸弹 → 敏感信息扫描（高置信拦截/中置信告警）
- 审计日志只追加（login/upload/download/approve/reject/...全动作留痕）
- 技能包存储服务端随机路径 + SHA-256 完整性校验

## License

内部使用（企业内部技能共享协同平台）。
