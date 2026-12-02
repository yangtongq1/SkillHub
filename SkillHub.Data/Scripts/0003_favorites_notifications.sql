-- ============================================================
-- SkillHub 0003: v1.2 增量——收藏 favorites + 消息通知 notifications
-- 幂等：重复执行不报错。在 0001/0002 之后执行。
-- ============================================================

USE [SkillHub];

-- ---------- 收藏 ----------
IF OBJECT_ID('favorites') IS NULL
CREATE TABLE favorites (
    id          BIGINT IDENTITY(1,1) PRIMARY KEY,
    user_id     INT NOT NULL,
    skill_id    INT NOT NULL,
    created_at  DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT uq_favorite UNIQUE (user_id, skill_id)
);

IF OBJECT_ID('notifications') IS NULL
CREATE TABLE notifications (                    -- 站内消息（审核结果/被评价/版本更新）
    id          BIGINT IDENTITY(1,1) PRIMARY KEY,
    user_id     INT NOT NULL,                   -- 接收人
    type        NVARCHAR(32) NOT NULL,           -- review_approved/review_rejected/rated/offline
    title       NVARCHAR(128) NOT NULL,
    content     NVARCHAR(512) NULL,
    skill_id    INT NULL,                        -- 关联技能（点击跳转）
    is_read     BIT NOT NULL DEFAULT 0,
    created_at  DATETIME NOT NULL DEFAULT GETDATE()
);

-- ---------- 索引 ----------
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'idx_fav_user')
    CREATE INDEX idx_fav_user ON favorites(user_id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'idx_notif_user_read')
    CREATE INDEX idx_notif_user_read ON notifications(user_id, is_read);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'idx_notif_created')
    CREATE INDEX idx_notif_created ON notifications(created_at);
