<template>
  <div class="login-wrap">
    <div class="login-card">
      <div class="login-mark">
        <svg viewBox="0 0 16 16" width="40" height="40" aria-hidden="true">
          <path fill="#24292f" d="M8 0C3.58 0 0 3.58 0 8c0 3.54 2.29 6.53 5.47 7.59.4.07.55-.17.55-.38 0-.19-.01-.82-.01-1.49-2.01.37-2.53-.49-2.69-.94-.09-.23-.48-.94-.82-1.13-.28-.15-.68-.52-.01-.53.63-.01 1.08.58 1.23.82.72 1.21 1.87.87 2.33.66.07-.52.28-.87.51-1.07-1.78-.2-3.64-.89-3.64-3.95 0-.87.31-1.59.82-2.15-.08-.2-.36-1.02.08-2.12 0 0 .67-.21 2.2.82.64-.18 1.32-.27 2-.27s1.36.09 2 .27c1.53-1.04 2.2-.82 2.2-.82.44 1.1.16 1.92.08 2.12.51.56.82 1.27.82 2.15 0 3.07-1.87 3.75-3.65 3.95.29.25.54.73.54 1.48 0 1.07-.01 1.93-.01 2.2 0 .21.15.46.55.38A8.01 8.01 0 0 0 16 8c0-4.42-3.58-8-8-8Z"/>
        </svg>
      </div>
      <h1 class="login-title">登录 SkillHub</h1>
      <p class="login-sub">企业内部技能共享与协同平台</p>

      <div class="form-group">
        <label>用户名</label>
        <input v-model="username" @keyup.enter="doLogin" placeholder="工号或用户名" autofocus />
      </div>
      <div class="form-group">
        <label>密码</label>
        <input type="password" v-model="password" @keyup.enter="doLogin" placeholder="初始密码或常用密码" />
      </div>

      <p v-if="error" class="flash error">{{ error }}</p>

      <button class="btn primary block" :disabled="loading" @click="doLogin" style="margin-top:6px">
        {{ loading ? '登录中...' : '登 录' }}
      </button>

      <p class="login-foot">忘记密码？请联系管理员重置</p>
    </div>
  </div>
</template>

<script>
import api from '../api'

export default {
  data() {
    return { username: '', password: '', error: '', loading: false }
  },
  methods: {
    async doLogin() {
      if (!this.username || !this.password) {
        this.error = '请输入用户名和密码'
        return
      }
      this.loading = true
      this.error = ''
      try {
        const { data } = await api.login(this.username, this.password)
        sessionStorage.setItem('authed', '1')
        // 保存当前用户信息（评价区识别"我的评价"用）
        try {
          const me = await api.me()
          sessionStorage.setItem('me', JSON.stringify(me.data))
        } catch { }
        this.$router.push(data.mustChangePassword ? '/change-password' : '/')
      } catch (e) {
        this.error = e.response?.data?.message || '登录失败，请稍后重试'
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
.login-mark { text-align: center; margin-bottom: 16px; }
.login-title {
  font-size: 24px; font-weight: 300; text-align: center; letter-spacing: -0.5px;
}
.login-sub {
  color: var(--fg-muted); font-size: 14px; text-align: center;
  margin: 8px 0 20px; padding-bottom: 16px; border-bottom: 1px solid var(--border-muted);
}
.login-foot {
  color: var(--fg-muted); font-size: 12px; text-align: center; margin-top: 20px;
  padding-top: 16px; border-top: 1px solid var(--border-muted);
}
</style>
