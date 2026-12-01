<template>
  <div class="container">
    <div class="page-head">
      <div>
        <h1 class="page-title">审核工作台</h1>
        <p class="muted">平台审核池 + 待下属上级审核的任务</p>
      </div>
      <button class="btn" @click="load">刷新</button>
    </div>

    <div v-if="!tasks.length" class="card empty-state">
      <div class="icon">🎉</div>
      <div class="title">没有待审核任务</div>
      <p>所有技能均已处理完毕</p>
    </div>

    <div v-else class="card review-list">
      <div v-for="t in tasks" :key="t.skill_id" class="review-item">
        <div class="ri-main">
          <div class="ri-title">
            <router-link :to="'/skill/' + t.skill_id" class="ri-name">{{ t.name }}</router-link>
            <span class="label pending">待审核</span>
          </div>
          <div class="ri-meta">
            <span>上传人：{{ t.owner_name }}</span>
            <span class="dot">·</span>
            <span>{{ t.review_mode === 'manager' ? '上级审核' : '平台审核' }}</span>
          </div>
        </div>
        <div class="ri-actions">
          <button class="btn sm primary" @click="act(t, true)">
            <svg viewBox="0 0 16 16" width="12" height="12" aria-hidden="true"><path fill="currentColor" d="M13.78 4.22a.75.75 0 0 1 0 1.06l-7.25 7.25a.75.75 0 0 1-1.06 0L2.22 9.28a.751.751 0 0 1 .018-1.042.751.751 0 0 1 1.042-.018L6 10.94l6.72-6.72a.75.75 0 0 1 1.06 0Z"/></svg>
            通过
          </button>
          <button class="btn sm danger" @click="act(t, false)">驳回</button>
        </div>
      </div>
    </div>
  </div>
</template>

<script>
import api from '../api'

export default {
  data() { return { tasks: [] } },
  mounted() { this.load() },
  methods: {
    async load() {
      try {
        const { data } = await api.reviewTasks()
        this.tasks = data
      } catch { /* 401/403 由拦截器处理 */ }
    },
    async act(t, approve) {
      let reason = ''
      if (!approve) {
        reason = prompt('驳回原因（必填）：')
        if (!reason) return
      }
      try {
        approve ? await api.approve(t.skill_id, reason) : await api.reject(t.skill_id, reason)
        this.tasks = this.tasks.filter(x => x.skill_id !== t.skill_id)
      } catch (e) {
        alert(e.response?.data?.message || '操作失败')
      }
    }
  }
}
</script>

<style scoped>
.page-head {
  display: flex; justify-content: space-between; align-items: flex-start; margin-bottom: 12px;
}
.page-head .page-title { margin-bottom: 2px; }
.review-list { padding: 0; }
.review-item {
  display: flex; align-items: center; justify-content: space-between;
  padding: 14px 16px; border-bottom: 1px solid var(--border-muted); gap: 12px;
}
.review-item:last-child { border-bottom: none; }
.ri-title { display: flex; align-items: center; gap: 10px; }
.ri-name { font-weight: 600; font-size: 15px; }
.ri-meta {
  display: flex; gap: 6px; color: var(--fg-muted); font-size: 12px; margin-top: 3px; align-items: center;
}
.dot { color: var(--border-default); }
.ri-actions { display: flex; gap: 8px; flex-shrink: 0; }
</style>
