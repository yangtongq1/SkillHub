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
          <router-link v-if="role === 'reviewer' || role === 'admin'" to="/review">
            审核台
            <span v-if="pendingCount > 0" class="counter">{{ pendingCount > 99 ? '99+' : pendingCount }}</span>
          </router-link>
          <router-link v-if="role === 'admin'" to="/admin">管理</router-link>
        </nav>

        <div class="header-right">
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
      menuOpen: false, globalKeyword: '', pendingCount: 0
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
    }
    document.addEventListener('click', this.onClickOutside)
  },
  mounted() { this.checkAuth() },
  beforeUnmount() { document.removeEventListener('click', this.onClickOutside) },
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
      } catch {
        this.authed = false
        sessionStorage.removeItem('authed')
      }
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
