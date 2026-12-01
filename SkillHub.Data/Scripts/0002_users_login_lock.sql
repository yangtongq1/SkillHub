-- 0002: users 表补登录失败计数字段（防爆破锁定用）
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('users') AND name = 'failed_login_count')
    ALTER TABLE users ADD failed_login_count INT NOT NULL DEFAULT 0;
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('users') AND name = 'locked_until')
    ALTER TABLE users ADD locked_until DATETIME NULL;
