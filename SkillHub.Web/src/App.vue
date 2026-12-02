<template>
  <div class="app">
    <header v-if="authed" class="app-header">
      <div class="header-inner">
        <router-link to="/" class="brand" title="SkillHub 首页">
          <svg class="brand-mark" viewBox="0 0 16 16" width="26" height="26" aria-hidden="true">
            <path fill="#fff" d="M8 0C3.58 0 0 3.58 0 8c0 3.54 2.29 6.53 5.47 7.59.4.07.55-.17.55-.38 0-.19-.01-.82-.01-1.49-2.01.37-2.53-.49-2.69-.94-.09-.23-.48-.94-.82-1.13-.28-.15-.68-.52-.01-.53.63-.01 1.08.58 1.23.82.72 1.21 1.87.87 2.33.66.07-.52.28-.87.51-1.07-1.78-.2-3.64-.89-3.64-3.95 0-.87.31-1.59.82-2.15-.08-.2-.36-1.02.08-2.12 0 0 .67-.21 2.2.82.64-.18 1.32-.27 2-.27s1.36.09 2 .27c1.53-1.04 2.2-.82 2.2-.82.44 1.1.16 1.92.08 2.12.51.56.82 1.27.82 2.15 0 3.07-1.87 3.75-3.65 3.95.29.25.54.73.54 1.48 0 1.07-.01 1.93-.01 2.2 0 .21.15.46.55.38A8.01 8.01 0 0 0 16 8c0-4.42-3.58-8-8-8Z"/>
          </svg>
          <span class="brand-name">Skill<b>Hub</b></span>
        </router-link>

        <nav class="main-nav">
          <router-link to="/">探索</router-link>
          <router-link to="/dashboard">仪表盘</router-link>
          <router-link to="/mine">我的技能</router-link>
          <router-link to="/favorites">收藏</router-link>
          <router-link v-if="role === 'reviewer' || role === 'admin'" to="/review">
            审核台
            <span v-if="pendingCount > 0" class="counter">{{ pendingCount > 99 ? '99+' : pendingCount }}</span>
          </router-link>
          <router-link v-if="role === 'admin'" to="/admin">管理</router-link>
        </nav>

        <div class="header-right">
          <!-- v1.2：通知铃铛 -->
          <div class="bell-wrap" @click.stop>
            <button class="bell-btn" @click="toggleBell" title="通知">
              <svg viewBox="0 0 16 16" width="16" height="16" aria-hidden="true">
                <path fill="currentColor" d="M8 1.5c-2.36 0-4 1.73-4 3.82v1.3c0 .81-.34 1.68-.83 2.51-.22.37-.46.73-.7 1.07-.11.16-.21.3-.29.44-.08.13-.14.25-.14.36 0 .11.06.17.13.19.09.03.22.03.35.03h11.03c.13 0 .26 0 .35-.03.07-.02.13-.08.13-.19 0-.11-.06-.23-.14-.36-.08-.14-.18-.28-.29-.44-.24-.34-.48-.7-.7-1.07-.49-.83-.83-1.7-.83-2.51v-1.3c0-2.09-1.64-3.82-4-3.82ZM8 0a.75.75 0 0 1 .75.75v.76c.34.06.66.16.97.32.8.4 1.32 1.16 1.32 2.19v1.3c0 .54.24 1.18.66 1.9.13.22.28.44.43.66.1.15.2.29.29.44.09.15.17.3.17.47 0 .62-.5.93-1.13 1.06-.55.12-1.26.12-1.93.12H6.47c-.67 0-1.38 0-1.93-.12-.63-.13-1.13-.44-1.13-1.06 0-.17.08-.32.17-.47.09-.15.19-.29.29-.44.15-.22.3-.44.43-.66.42-.72.66-1.36.66-1.9v-1.3c0-1.03.52-1.79 1.32-2.19.31-.16.63-.26.97-.32V.75A.75.75 0 0 1 8 0Zm-.75 13.5c0 .41.34.75.75.75s.75-.34.75-.75Z"/>
              </svg>
              <span v-if="unread > 0" class="bell-badge">{{ unread > 99 ? '99+' : unread }}</span>
            </button>
            <transition name="dropdown">
              <div v-if="bellOpen" class="bell-panel">
                <div class="bell-head">
                  <b>通知</b>
                  <a href="javascript:void(0)" class="bell-mark-all" v-if="unread > 0" @click="markAllRead">全部已读</a>
                </div>
                <div class="bell-body">
                  <div v-if="notifItems.length === 0" class="bell-empty">暂无通知</div>
                  <div v-for="n in notifItems" :key="n.id" class="bell-item" :class="{ unread: !n.is_read }" @click="openNotif(n)">
                    <span class="bell-dot" v-if="!n.is_read"></span>
                    <div class="bell-txt">
                      <div class="bell-title">{{ n.title }}</div>
                      <div class="bell-content" v-if="n.content">{{ n.content }}</div>
                      <div class="bell-time">{{ fmtTime(n.created_at) }}</div>
                    </div>
                  </div>
                </div>
                <router-link to="/notifications" class="bell-foot" @click="bellOpen = false">查看全部</router-link>
              </div>
            </transition>
          </div>

          <div class="search-box" v-if="authed">
            <svg viewBox="0 0 16 16" width="14" height="14" class="search-icon" aria-hidden="true">
              <path fill="currentColor" d="M10.68 11.74a6 6 0 0 1-7.922-8.982 6 6 0 0 1 8.982 7.922l3.04 3.04a.75.75 0 0 1-1.06 1.06ZM11.5 7a4.5 4.5 0 1 0-9 0 4.5 4.5 0 0 0 9 0Z"/>
            </svg>
            <input
              v-model="globalKeyword"
              placeholder="搜索技能..."
              @keyup.enter="doSearch"
            />
          </div>

          <div class="user-menu" @click.stop>
            <button class="avatar-btn" @click="menuOpen = !menuOpen">
              <span class="avatar">{{ initial }}</span>
              <span class="user-name">{{ displayName }}</span>
              <svg viewBox="0 0 16 16" width="12" height="12" class="caret" aria-hidden="true">
                <path fill="currentColor" d="m4.427 7.427 3.396 3.396a.25.25 0 0 0 .354 0l3.396-3.396A.25.25 0 0 0 11.396 7H4.604a.25.25 0 0 0-.177.427Z"/>
              </svg>
            </button>
            <transition name="dropdown">
              <div v-if="menuOpen" class="dropdown">
                <div class="dropdown-header">
                  <div class="dd-name">{{ displayName }}</div>
                  <div class="dd-role">{{ roleText }}</div>
                </div>
                <div class="dropdown-divider"></div>
                <router-link to="/mine" @click="menuOpen = false" class="dd-item">我的技能</router-link>
                <router-link to="/favorites" @click="menuOpen = false" class="dd-item">我的收藏</router-link>
                <router-link to="/notifications" @click="menuOpen = false" class="dd-item">通知中心</router-link>
                <router-link to="/dashboard" @click="menuOpen = false" class="dd-item">仪表盘</router-link>
                <div class="dropdown-divider"></div>
                <a href="#" class="dd-item" @click.prevent="logout">退出登录</a>
              </div>
            </transition>
          </div>
        </div>
      </div>
    </header>

    <router-view />

    <footer v-if="authed" class="app-footer">
      <div class="footer-inner">
        <span>© 2026 SkillHub · 企业内部技能共享协同平台</span>
        <span class="footer-sep">·</span>
        <a href="javascript:void(0)" @click="goHealth">系统状态</a>
      </div>
    </footer>
  </div>
</template>

<script>
import api from './api'

export default {
  data() {
    return {
      authed: false, role: '', displayName: '', userId: 0,
      menuOpen: false, globalKeyword: '', pendingCount: 0,
      // v1.2：通知
      bellOpen: false, unread: 0, notifItems: [], notifTimer: null
    }
  },
  computed: {
    initial() { return (this.displayName || 'U').charAt(0) },
    roleText() { return { admin: '管理员', reviewer: '审核员', employee: '成员' }[this.role] || this.role }
  },
  watch: {
    '$route.path'() { this.checkAuth() }
  },
  async created() {
    this.onClickOutside = (e) => {
      if (!this.$el.contains(e.target.closest('.user-menu'))) this.menuOpen = false
      if (!this.$el.contains(e.target.closest('.bell-wrap'))) this.bellOpen = false
    }
    document.addEventListener('click', this.onClickOutside)
  },
  mounted() { this.checkAuth() },
  beforeUnmount() {
    document.removeEventListener('click', this.onClickOutside)
    if (this.notifTimer) clearInterval(this.notifTimer)
  },
  methods: {
    async checkAuth() {
      if (!sessionStorage.getItem('authed')) {
        this.authed = false; this.role = ''; return
      }
      try {
        const { data } = await api.me()
        this.authed = true
        this.role = data.role
        this.displayName = data.displayName || data.username
        this.userId = data.id || 0
        if (data.mustChangePassword && this.$route.path !== '/change-password')
          this.$router.push('/change-password')
        // 审核待办角标（仅审核员/管理员）
        if (this.role === 'reviewer' || this.role === 'admin') this.loadPending()
        // v1.2：通知轮询（30 秒一次，所有角色）
        this.loadUnread()
        this.notifTimer = setInterval(() => this.loadUnread(), 30000)
      } catch {
        this.authed = false
        sessionStorage.removeItem('authed')
      }
    },
    // ===== v1.2：通知铃铛 =====
    async loadUnread() {
      try {
        const { data } = await api.unread()
        this.unread = data.count || 0
      } catch { this.unread = 0 }
    },
    async toggleBell() {
      this.bellOpen = !this.bellOpen
      if (this.bellOpen) {
        try {
          const { data } = await api.notifications(10)
          this.notifItems = data.items || []
        } catch { this.notifItems = [] }
      }
    },
    async markAllRead() {
      try {
        await api.readNotifications()
        this.notifItems = this.notifItems.map(n => ({ ...n, is_read: true }))
        this.unread = 0
      } catch {}
    },
    async openNotif(n) {
      if (!n.is_read) {
        try {
          await api.readNotifications(n.id)
          n.is_read = true
          this.loadUnread()
        } catch {}
      }
      if (n.skill_id) {
        this.bellOpen = false
        this.$router.push('/skill/' + n.skill_id)
      }
    },
    fmtTime(t) {
      if (!t) return ''
      const d = new Date(t), now = new Date(), diff = (now - d) / 1000
      if (diff < 60) return '刚刚'
      if (diff < 3600) return Math.floor(diff / 60) + ' 分钟前'
      if (diff < 86400) return Math.floor(diff / 3600) + ' 小时前'
      if (diff < 86400 * 30) return Math.floor(diff / 86400) + ' 天前'
      return d.toLocaleDateString()
    },
    async loadPending() {
      try {
        const { data } = await api.reviewTasks()
        this.pendingCount = (data || []).length
      } catch { this.pendingCount = 0 }
    },
    doSearch() {
      this.$router.push({ path: '/', query: { kw: this.globalKeyword || undefined } })
    },
    goHealth() { this.$router.push('/dashboard') },
    async logout() {
      try { await api.logout() } catch {}
      sessionStorage.removeItem('authed')
      location.href = '/login'
    }
  }
}
</script>

<style>
/* ============ GitHub Primer Design Tokens ============ */
:root {
  --canvas: #ffffff;
  --canvas-subtle: #f6f8fa;
  --canvas-inset: #f6f8fa;
  --border-default: #d0d7de;
  --border-muted: #d8dee4;
  --fg-default: #1f2328;
  --fg-muted: #59636e;
  --fg-subtle: #818b98;
  --accent-fg: #ffffff;
  --accent-emphasis: #0969da;
  --success-emphasis: #1a7f37;
  --success-subtle: #dafbe1;
  --attention-emphasis: #9a6700;
  --attention-subtle: #fff8c5;
  --danger-emphasis: #cf222e;
  --danger-subtle: #ffebe9;
  --done-emphasis: #8250df;
  --done-subtle: #fbefff;
  --neutral-emphasis: #6e7781;
  --neutral-subtle: #f0f6fc;
  --shadow-card: 0 1px 0 rgba(31,35,40,0.04);
  --shadow-inset: inset 0 1px 0 rgba(31,35,40,0.04);
  --shadow-menu: 0 8px 24px rgba(140,149,159,0.2);
  --radius: 6px;
  --radius-lg: 12px;
}
* { margin: 0; padding: 0; box-sizing: border-box; }
html { -webkit-text-size-adjust: 100%; }
body {
  font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", "Noto Sans", "PingFang SC",
               "Hiragino Sans GB", "Microsoft YaHei", "Helvetica Neue", Helvetica, Arial, sans-serif;
  font-size: 14px; line-height: 1.5;
  background: var(--canvas-subtle); color: var(--fg-default);
  min-height: 100vh;
}
a { color: var(--accent-emphasis); text-decoration: none; }
a:hover { text-decoration: underline; }

/* ============ Header ============ */
.app-header {
  background: #24292f; color: #fff;
  position: sticky; top: 0; z-index: 100;
}
.header-inner {
  max-width: 1280px; margin: 0 auto; padding: 0 24px;
  height: 56px; display: flex; align-items: center; gap: 20px;
}
.brand { display: flex; align-items: center; gap: 8px; color: #fff; }
.brand:hover { text-decoration: none; }
.brand-mark { flex-shrink: 0; }
.brand-name { font-size: 16px; color: #fff; letter-spacing: -0.3px; }
.brand-name b { font-weight: 800; }
.main-nav { display: flex; align-items: center; gap: 4px; flex: 1; }
.main-nav a {
  color: #e6edf3; font-size: 14px; font-weight: 500;
  padding: 6px 10px; border-radius: var(--radius);
  display: inline-flex; align-items: center; gap: 6px;
}
.main-nav a:hover { color: #fff; background: rgba(255,255,255,0.08); text-decoration: none; }
.main-nav a.router-link-active { color: #fff; }
.counter {
  background: var(--accent-emphasis); color: #fff;
  font-size: 11px; font-weight: 600; line-height: 1;
  padding: 2px 6px; border-radius: 20px;
}
.header-right { display: flex; align-items: center; gap: 14px; }
.search-box { position: relative; }
.search-box input {
  width: 220px; padding: 5px 8px 5px 30px;
  background: #24292f; border: 1px solid #57606a; border-radius: var(--radius);
  color: #fff; font-size: 13px; outline: none; transition: width .2s, background .2s;
}
.search-box input:focus { width: 280px; background: #fff; color: var(--fg-default); border-color: var(--accent-emphasis); }
.search-box input::placeholder { color: #8b949e; }
.search-icon {
  position: absolute; left: 9px; top: 50%; transform: translateY(-50%);
  color: #8b949e; pointer-events: none;
}

/* 用户菜单 */
.user-menu { position: relative; }

/* ============ 通知铃铛（v1.2）============ */
.bell-wrap { position: relative; }
.bell-btn {
  position: relative; display: inline-flex; align-items: center; justify-content: center;
  width: 32px; height: 32px; border-radius: var(--radius);
  background: none; border: none; cursor: pointer; color: #e6edf3;
}
.bell-btn:hover { background: rgba(255,255,255,0.08); color: #fff; }
.bell-badge {
  position: absolute; top: -2px; right: -4px;
  background: var(--danger-emphasis); color: #fff;
  font-size: 10px; font-weight: 700; line-height: 1;
  padding: 2px 5px; border-radius: 2em; border: 2px solid #24292f;
}
.bell-panel {
  position: absolute; right: 0; top: calc(100% + 8px);
  width: 360px; background: var(--canvas); color: var(--fg-default);
  border: 1px solid var(--border-default); border-radius: var(--radius);
  box-shadow: var(--shadow-menu); z-index: 200; overflow: hidden;
}
.bell-head {
  display: flex; justify-content: space-between; align-items: center;
  padding: 10px 14px; border-bottom: 1px solid var(--border-muted); font-size: 14px;
}
.bell-mark-all { font-size: 12px; }
.bell-body { max-height: 380px; overflow-y: auto; }
.bell-empty { padding: 32px 0; text-align: center; color: var(--fg-muted); font-size: 13px; }
.bell-item {
  display: flex; gap: 8px; padding: 10px 14px;
  border-bottom: 1px solid var(--border-muted); cursor: pointer;
}
.bell-item:hover { background: var(--canvas-subtle); }
.bell-item.unread { background: var(--neutral-subtle); }
.bell-item:last-child { border-bottom: none; }
.bell-dot {
  flex-shrink: 0; width: 8px; height: 8px; border-radius: 50%;
  background: var(--accent-emphasis); margin-top: 6px;
}
.bell-title { font-size: 13px; font-weight: 600; }
.bell-content { font-size: 12px; color: var(--fg-muted); margin-top: 2px; word-break: break-all; }
.bell-time { font-size: 11px; color: var(--fg-subtle); margin-top: 4px; }
.bell-foot {
  display: block; text-align: center; padding: 10px;
  font-size: 13px; border-top: 1px solid var(--border-muted);
}
.bell-foot:hover { background: var(--canvas-subtle); text-decoration: none; }
.avatar-btn {
  display: flex; align-items: center; gap: 6px;
  background: none; border: none; cursor: pointer; padding: 4px 6px;
  border-radius: var(--radius); color: #e6edf3; font-size: 13px;
}
.avatar-btn:hover { background: rgba(255,255,255,0.08); }
.avatar {
  width: 26px; height: 26px; border-radius: 50%;
  background: linear-gradient(135deg, #9a6700, #bf8700);
  color: #fff; font-weight: 700; font-size: 13px;
  display: inline-flex; align-items: center; justify-content: center;
}
.user-name { max-width: 90px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
.caret { color: #8b949e; }
.dropdown {
  position: absolute; right: 0; top: calc(100% + 8px);
  width: 200px; background: var(--canvas); color: var(--fg-default);
  border: 1px solid var(--border-default); border-radius: var(--radius);
  box-shadow: var(--shadow-menu); padding: 4px; z-index: 200;
}
.dropdown-header { padding: 8px 10px 6px; }
.dd-name { font-weight: 600; font-size: 14px; }
.dd-role { color: var(--fg-muted); font-size: 12px; }
.dropdown-divider { height: 1px; background: var(--border-muted); margin: 4px 0; }
.dd-item {
  display: block; padding: 6px 10px; border-radius: var(--radius);
  color: var(--fg-default); font-size: 13px;
}
.dd-item:hover { background: var(--canvas-subtle); text-decoration: none; }
.dropdown-enter-active, .dropdown-leave-active { transition: opacity .12s, transform .12s; }
.dropdown-enter-from, .dropdown-leave-to { opacity: 0; transform: translateY(-4px); }

/* ============ Layout ============ */
.container { max-width: 1280px; margin: 0 auto; padding: 24px; min-height: calc(100vh - 56px - 53px); }
.page-title {
  font-size: 20px; font-weight: 600; margin-bottom: 16px;
  display: flex; align-items: center; gap: 10px;
}

/* ============ Card / Box ============ */
.card {
  background: var(--canvas); border: 1px solid var(--border-default);
  border-radius: var(--radius); padding: 16px;
  box-shadow: var(--shadow-card); margin-bottom: 16px;
}
.card-title {
  font-size: 14px; font-weight: 600; margin-bottom: 12px;
  display: flex; align-items: center; gap: 8px; padding-bottom: 8px;
  border-bottom: 1px solid var(--border-muted);
}

/* ============ Button ============ */
.btn {
  display: inline-flex; align-items: center; justify-content: center; gap: 6px;
  background: #f6f8fa; color: var(--fg-default);
  border: 1px solid var(--border-default); border-radius: var(--radius);
  padding: 5px 14px; cursor: pointer; font-size: 14px; font-weight: 500;
  transition: background .12s, border-color .12s;
  text-decoration: none; line-height: 20px;
}
.btn:hover { background: #f0f3f6; border-color: var(--border-default); text-decoration: none; }
.btn:disabled { color: var(--fg-subtle); cursor: not-allowed; }
.btn.primary {
  background: #1f883d; color: #fff; border-color: rgba(31,35,40,0.15);
}
.btn.primary:hover { background: #1a7f37; }
.btn.danger { color: var(--danger-emphasis); }
.btn.danger:hover { background: var(--danger-subtle); border-color: rgba(207,34,46,0.3); }
.btn.sm { padding: 3px 10px; font-size: 12px; }
.btn.block { width: 100%; }

/* ============ Form ============ */
input, select, textarea {
  padding: 5px 12px; border: 1px solid var(--border-default);
  border-radius: var(--radius); font-size: 14px; width: 100%;
  background: var(--canvas); color: var(--fg-default); outline: none;
  font-family: inherit;
}
input:focus, select:focus, textarea:focus {
  border-color: var(--accent-emphasis);
  box-shadow: inset 0 1px 0 rgba(31,35,40,0.03), 0 0 0 3px rgba(9,105,218,0.15);
}
.form-group { margin: 14px 0; }
.form-group label { display: block; font-size: 14px; font-weight: 600; margin-bottom: 6px; }
.form-hint { color: var(--fg-muted); font-size: 12px; margin-top: 4px; }

/* ============ Labels / Badges（GitHub 风格）============ */
.label {
  display: inline-flex; align-items: center;
  padding: 0 8px; font-size: 12px; font-weight: 500;
  border: 1px solid transparent; border-radius: 2em; line-height: 20px;
}
.label.open     { background: var(--success-subtle); color: var(--success-emphasis); }
.label.pending  { background: var(--attention-subtle); color: var(--attention-emphasis); }
.label.closed   { background: var(--danger-subtle); color: var(--danger-emphasis); }
.label.done     { background: var(--done-subtle); color: var(--done-emphasis); }
.label.neutral  { background: rgba(175,184,193,0.2); color: var(--fg-muted); }
.label.accent   { background: var(--neutral-subtle); color: var(--accent-emphasis); }

/* 计数徽章 */
.counter-badge {
  background: rgba(175,184,193,0.2); color: var(--fg-muted);
  padding: 0 7px; font-size: 12px; border-radius: 2em; line-height: 18px;
}

/* ============ Table ============ */
table { width: 100%; border-collapse: collapse; font-size: 14px; }
th, td { text-align: left; padding: 8px 12px; border-bottom: 1px solid var(--border-muted); }
th { color: var(--fg-muted); font-weight: 600; font-size: 12px; }
tr:last-child td { border-bottom: none; }
tr:hover td { background: var(--canvas-subtle); }

/* ============ Misc ============ */
.muted { color: var(--fg-muted); font-size: 12px; }
.empty-state {
  text-align: center; padding: 56px 20px; color: var(--fg-muted);
}
.empty-state .icon { font-size: 40px; margin-bottom: 12px; }
.empty-state .title { font-size: 16px; font-weight: 600; color: var(--fg-default); margin-bottom: 6px; }
.octicon { display: inline-block; vertical-align: text-bottom; }

/* 闪现提示 */
.flash {
  padding: 10px 16px; border-radius: var(--radius); margin-bottom: 16px;
  border: 1px solid var(--border-default); font-size: 13px;
}
.flash.success { background: var(--success-subtle); color: var(--success-emphasis); border-color: rgba(26,127,55,0.3); }
.flash.error { background: var(--danger-subtle); color: var(--danger-emphasis); border-color: rgba(207,34,46,0.3); }

/* ============ Footer ============ */
.app-footer {
  border-top: 1px solid var(--border-default); background: var(--canvas);
}
.footer-inner {
  max-width: 1280px; margin: 0 auto; padding: 14px 24px;
  display: flex; align-items: center; gap: 8px;
  color: var(--fg-muted); font-size: 12px;
}
.footer-sep { color: var(--border-default); }
.footer-inner a { color: var(--fg-muted); }
.footer-inner a:hover { color: var(--accent-emphasis); }

/* ============ Tab（GitHub Settings 式）============ */
.tabnav {
  display: flex; gap: 8px; margin-bottom: 16px;
  border-bottom: 1px solid var(--border-default);
}
.tabnav-tab {
  padding: 8px 14px; font-size: 14px; color: var(--fg-muted);
  border-bottom: 2px solid transparent; margin-bottom: -1px;
  display: inline-flex; align-items: center; gap: 6px; cursor: pointer;
}
.tabnav-tab:hover { color: var(--fg-default); text-decoration: none; }
.tabnav-tab.selected { color: var(--fg-default); font-weight: 600; border-bottom-color: #fd8c73; }
</style>
