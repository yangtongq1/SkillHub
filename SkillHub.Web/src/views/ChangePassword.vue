<template>
  <div class="login-wrap">
    <div class="login-card">
      <h1 class="page-title" style="justify-content:center">修改密码</h1>
      <p class="login-sub">
        {{ firstLogin ? '首次登录请设置新密码后方可使用系统' : '为保障账号安全，请定期修改密码' }}
      </p>
      <div class="form-group">
        <label>原密码 <span class="muted">（首次登录可留空）</span></label>
        <input type="password" v-model="oldPassword" />
      </div>
      <div class="form-group">
        <label>新密码</label>
        <input type="password" v-model="newPassword" placeholder="8 位以上，含大小写/数字/特殊字符" />
      </div>
      <div class="form-group">
        <label>确认新密码</label>
        <input type="password" v-model="confirm" />
      </div>
      <div class="pwd-strength" v-if="newPassword">
        <div class="strength-bars">
          <span v-for="i in 4" :key="i" :class="{ on: i <= strength }"></span>
        </div>
        <span class="muted">{{ strengthText }}</span>
      </div>
      <p v-if="error" class="flash error">{{ error }}</p>
      <button class="btn primary block" :disabled="loading" @click="submit">
        {{ loading ? '提交中...' : '确认修改' }}
      </button>
    </div>
  </div>
</template>

<script>
import api from '../api'

export default {
  data() {
    return { oldPassword: '', newPassword: '', confirm: '', error: '', loading: false, firstLogin: true }
  },
  computed: {
    strength() {
      const p = this.newPassword
      if (!p) return 0
      let s = 0
      if (p.length >= 8) s++
      if (/[a-z]/.test(p) && /[A-Z]/.test(p)) s++
      if (/\d/.test(p)) s++
      if (/[^a-zA-Z0-9]/.test(p)) s++
      return s
    },
    strengthText() {
      return ['太弱', '弱', '一般', '较强', '很强'][this.strength] || ''
    }
  },
  async mounted() {
    try {
      const { data } = await api.me()
      this.firstLogin = data.mustChangePassword
    } catch { /* 忽略 */ }
  },
  methods: {
    async submit() {
      if (this.newPassword !== this.confirm) {
        this.error = '两次输入的新密码不一致'
        return
      }
      this.loading = true
      this.error = ''
      try {
        await api.changePassword(this.firstLogin ? null : this.oldPassword, this.newPassword)
        // 改密后 token 全部失效，重新登录
        sessionStorage.removeItem('authed')
        alert('密码修改成功，请使用新密码重新登录')
        location.href = '/login'
      } catch (e) {
        this.error = e.response?.data?.message || '修改失败'
      } finally {
        this.loading = false
      }
    }
  }
}
</script>

<style scoped>
.login-wrap {
  min-height: 100vh; display: flex; align-items: center; justify-content: center;
  background: var(--canvas-subtle); padding: 20px;
}
.login-card {
  width: 400px; background: var(--canvas);
  border: 1px solid var(--border-default); border-radius: var(--radius-lg);
  padding: 32px; box-shadow: var(--shadow-card);
}
.login-sub {
  color: var(--fg-muted); font-size: 13px; text-align: center;
  margin: 8px 0 20px; padding-bottom: 16px; border-bottom: 1px solid var(--border-muted);
}
.pwd-strength {
  display: flex; align-items: center; gap: 10px; margin: 10px 0;
}
.strength-bars { display: flex; gap: 4px; flex: 1; }
.strength-bars span {
  height: 4px; flex: 1; border-radius: 2px; background: var(--border-muted);
}
.strength-bars span.on { background: var(--success-emphasis); }
</style>
