-- ============================================================
-- SkillHub 0001: 初始表结构（幂等：重复执行不报错）
-- 执行环境：SSMS / sqlcmd，目标库自行创建后执行本脚本
-- 说明：管理员账号由应用首次启动自动创建（BCrypt 哈希需程序生成），
--       本脚本只负责建表 + 索引 + 基础种子（部门/分类）。
-- ============================================================

USE [SkillHub];

-- ---------- 用户与组织 ----------
IF OBJECT_ID('users') IS NULL
CREATE TABLE users (
    id                   INT IDENTITY(1,1) PRIMARY KEY,
    username             NVARCHAR(64)  NOT NULL UNIQUE,   -- 登录名（工号或用户名）
    employee_no          NVARCHAR(32)  NULL,              -- 工号
    password_hash        NVARCHAR(255) NOT NULL,          -- BCrypt 哈希
    display_name         NVARCHAR(64)  NOT NULL,
    role                 NVARCHAR(16)  NOT NULL DEFAULT 'employee', -- employee/reviewer/admin
    department_id        INT           NULL,
    manager_id          INT           NULL,              -- 直属上级 user id（上下级审核用）
    must_change_password BIT           NOT NULL DEFAULT 1,-- 首登强制改密标记
    active               BIT           NOT NULL DEFAULT 1,
    created_at          DATETIME      NOT NULL DEFAULT GETDATE(),
    last_login_at       DATETIME      NULL
);

IF OBJECT_ID('departments') IS NULL
CREATE TABLE departments (
    id         INT IDENTITY(1,1) PRIMARY KEY,
    name       NVARCHAR(64) NOT NULL,
    parent_id  INT NULL,
    manager_id INT NULL                                   -- 部门负责人（可作默认审核人）
);

IF OBJECT_ID('categories') IS NULL
CREATE TABLE categories (
    id         INT IDENTITY(1,1) PRIMARY KEY,
    name       NVARCHAR(64) NOT NULL,
    parent_id  INT NULL,
    sort_order INT NOT NULL DEFAULT 0
);

-- ---------- Skill ----------
IF OBJECT_ID('skills') IS NULL
CREATE TABLE skills (
    id                INT IDENTITY(1,1) PRIMARY KEY,
    name              NVARCHAR(128) NOT NULL UNIQUE,
    slug              NVARCHAR(128) NOT NULL UNIQUE,
    description       NVARCHAR(MAX) NULL,
    source_type       NVARCHAR(32)  NOT NULL DEFAULT 'workbuddy',
    visibility        NVARCHAR(16)  NOT NULL DEFAULT 'public',  -- public/department/private
    category_id       INT NULL,
    owner_id          INT NOT NULL,
    status            NVARCHAR(16)  NOT NULL DEFAULT 'pending', -- pending/approved/rejected/offline
    review_mode       NVARCHAR(16)  NOT NULL DEFAULT 'platform',-- platform/manager/whitelist
    latest_version_id INT NULL,
    created_at        DATETIME NOT NULL DEFAULT GETDATE(),
    updated_at        DATETIME NULL
);

IF OBJECT_ID('skill_versions') IS NULL
CREATE TABLE skill_versions (
    id          INT IDENTITY(1,1) PRIMARY KEY,
    skill_id    INT NOT NULL,
    version     NVARCHAR(32) NOT NULL,
    file_path   NVARCHAR(1024) NOT NULL,
    file_hash   NVARCHAR(64) NOT NULL,          -- SHA-256
    file_size   BIGINT NOT NULL,
    changelog   NVARCHAR(MAX) NULL,
    author_id   INT NOT NULL,
    created_at  DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT uq_version UNIQUE (skill_id, version)
);

IF OBJECT_ID('skill_tags') IS NULL
CREATE TABLE skill_tags (
    skill_id INT NOT NULL,
    tag      NVARCHAR(64) NOT NULL,
    PRIMARY KEY (skill_id, tag)
);

IF OBJECT_ID('reviews') IS NULL
CREATE TABLE reviews (
    id         INT IDENTITY(1,1) PRIMARY KEY,
    skill_id   INT NOT NULL,
    user_id    INT NOT NULL,
    rating     INT NOT NULL,                    -- 1-5
    comment    NVARCHAR(MAX) NULL,
    created_at DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT uq_review UNIQUE (skill_id, user_id)
);

-- ---------- 日志与治理 ----------
IF OBJECT_ID('download_logs') IS NULL
CREATE TABLE download_logs (
    id            BIGINT IDENTITY(1,1) PRIMARY KEY,
    skill_id      INT NOT NULL,
    version_id    INT NOT NULL,
    user_id       INT NOT NULL,
    ip            NVARCHAR(45) NULL,
    downloaded_at DATETIME NOT NULL DEFAULT GETDATE()
);

IF OBJECT_ID('audit_logs') IS NULL
CREATE TABLE audit_logs (                        -- 只追加，不提供 UPDATE/DELETE
    id          BIGINT IDENTITY(1,1) PRIMARY KEY,
    user_id     INT NULL,
    action      NVARCHAR(64) NOT NULL,           -- login/upload/download/approve/reject/...
    target_type NVARCHAR(32) NULL,
    target_id   NVARCHAR(64) NULL,
    detail      NVARCHAR(MAX) NULL,
    ip          NVARCHAR(45) NULL,
    created_at  DATETIME NOT NULL DEFAULT GETDATE()
);

IF OBJECT_ID('whitelist') IS NULL
CREATE TABLE whitelist (                          -- 免审白名单（个人/部门）
    id          INT IDENTITY(1,1) PRIMARY KEY,
    target_type NVARCHAR(16) NOT NULL,            -- user / department
    target_id   INT NOT NULL,
    reason      NVARCHAR(255) NULL,
    granted_by  INT NOT NULL,
    granted_at  DATETIME NOT NULL DEFAULT GETDATE()
);

IF OBJECT_ID('refresh_tokens') IS NULL
CREATE TABLE refresh_tokens (                     -- refresh token（存哈希，可撤销/轮换）
    id          BIGINT IDENTITY(1,1) PRIMARY KEY,
    user_id     INT NOT NULL,
    token_hash  NVARCHAR(255) NOT NULL UNIQUE,    -- SHA-256 哈希，不存明文
    jti         NVARCHAR(64)  NOT NULL,
    expires_at  DATETIME NOT NULL,
    revoked_at  DATETIME NULL,
    created_at  DATETIME NOT NULL DEFAULT GETDATE()
);

-- ---------- 索引 ----------
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'idx_skills_status')
    CREATE INDEX idx_skills_status    ON skills(status);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'idx_skills_owner')
    CREATE INDEX idx_skills_owner     ON skills(owner_id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'idx_versions_skill')
    CREATE INDEX idx_versions_skill   ON skill_versions(skill_id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'idx_download_skill')
    CREATE INDEX idx_download_skill   ON download_logs(skill_id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'idx_audit_user')
    CREATE INDEX idx_audit_user       ON audit_logs(user_id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'idx_audit_time')
    CREATE INDEX idx_audit_time       ON audit_logs(created_at);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'idx_download_user')
    CREATE INDEX idx_download_user    ON download_logs(user_id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'idx_download_time')
    CREATE INDEX idx_download_time    ON download_logs(downloaded_at);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'idx_refresh_user')
    CREATE INDEX idx_refresh_user     ON refresh_tokens(user_id);

-- 工号唯一（允许多个 NULL）
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'uq_employee_no')
    CREATE UNIQUE INDEX uq_employee_no ON users(employee_no) WHERE employee_no IS NOT NULL;

-- ---------- 种子：分类 ----------
IF NOT EXISTS (SELECT 1 FROM categories WHERE name = N'PM')
INSERT INTO categories (name, sort_order) VALUES
    (N'PM', 1),
    (N'研发', 2),
    (N'测试', 3),
    (N'运维', 4),
    (N'数据', 5),
    (N'通用', 6);

-- ---------- 种子：根部门（组织架构届时直接插表） ----------
IF NOT EXISTS (SELECT 1 FROM departments WHERE name = N'总部')
INSERT INTO departments (name) VALUES (N'总部');

-- ---------- 提示：管理员账号 ----------
-- 应用首次启动时自动创建 admin 账号并生成随机密码（打印到日志）。
