<template>
  <div class="container">
    <div class="page-head">
      <h1 class="page-title">通知中心</h1>
      <button class="btn sm" v-if="unread > 0" @click="markAllRead">全部标为已读</button>
    </div>

    <div class="card" style="padding: 0; overflow: hidden;">
      <div v-if="loading" class="empty-state">加载中...</div>
      <div v-else-if="items.length === 0" class="empty-state">
        <div class="title">暂无通知</div>
        <div>审核结果、收到的评价等消息会出现在这里</div>
      </div>
      <div v-else>
        <div v-for="n in items" :key="n.id" class="notif-row" :class="{ unread: !n.is_read }" @click="open(n)">
          <span class="notif-dot" v-if="!n.is_read"></span>
          <div class="notif-icon" :class="iconClass(n.type)">
            <span v-if="n.type === 'review_approved'">✓</span>
            <span v-else-if="n.type === 'review_rejected'">✕</span>
            <span v-else-if="n.type === 'rated'">★</span>
            <span v-else-if="n.type === 'offline'">⌄</span>
            <span v-else>●</span>
          </div>
          <div class="notif-main">
            <div class="notif-title">{{ n.title }}</div>
            <div class="notif-content" v-if="n.content">{{ n.content }}</div>
            <div class="notif-time">{{ fmtTime(n.created_at) }}</div>
          </div>
          <svg v-if="n.skill_id" class="notif-arrow" viewBox="0 0 16 16" width="14" height="14" aria-hidden="true">
            <path fill="currentColor" d="M8.22 2.97a.75.75 0 0 1 1.06 0l4.25 4.25a.75.75 0 0 1 0 1.06l-4.25 4.25a.749.749 0 0 1-1.275-.326.749.749 0 0 1 .215-.734L11.94 8 8.22 4.28a.75.75 0 0 1 0-1.06ZM4.72 2.97a.75.75 0 0 1 1.06 0l4.25 4.25a.75.75 0 0 1 0 1.06l-4.25 4.25a.749.749 0 0 1-1.275-.326.749.749 0 0 1 .215-.734L7.69 8 3.97 4.28a.75.75 0 0 1 0-1.06Z"/>
          </svg>
        </div>
      </div>
    </div>
  </div>
</template>

<script>
import api from '../api'

export default {
  data() {
    return { items: [], unread: 0, loading: true }
  },
  async mounted() {
    try {
      const { data } = await api.notifications(50)
      this.items = data.items || []
      this.unread = data.unread || 0
    } catch {}
    this.loading = false
  },
  methods: {
    iconClass(type) {
      return {
        review_approved: 'ok',
        review_rejected: 'bad',
        rated: 'star',
        offline: 'warn',
        restore: 'ok'
      }[type] || 'info'
    },
    async markAllRead() {
      try {
        await api.readNotifications()
        this.items = this.items.map(n => ({ ...n, is_read: true }))
        this.unread = 0
      } catch {}
    },
    async open(n) {
      if (!n.is_read) {
        try {
          await api.readNotifications(n.id)
          n.is_read = true
          this.unread = Math.max(0, this.unread - 1)
        } catch {}
      }
      if (n.skill_id) this.$router.push('/skill/' + n.skill_id)
    },
    fmtTime(t) {
      if (!t) return ''
      const d = new Date(t)
      return d.toLocaleString('zh-CN', { hour12: false })
    }
  }
}
</script>

<style scoped>
.page-head { display: flex; justify-content: space-between; align-items: center; margin-bottom: 16px; }
.page-head .page-title { margin-bottom: 0; }
.notif-row {
  display: flex; align-items: flex-start; gap: 12px;
  padding: 14px 16px; border-bottom: 1px solid var(--border-muted); cursor: pointer;
}
.notif-row:last-child { border-bottom: none; }
.notif-row:hover { background: var(--canvas-subtle); }
.notif-row.unread { background: var(--neutral-subtle); }
.notif-dot {
  flex-shrink: 0; width: 8px; height: 8px; border-radius: 50%;
  background: var(--accent-emphasis); margin-top: 8px;
}
.notif-icon {
  flex-shrink: 0; width: 28px; height: 28px; border-radius: 50%;
  display: inline-flex; align-items: center; justify-content: center;
  font-size: 14px; font-weight: 700;
}
.notif-icon.ok { background: var(--success-subtle); color: var(--success-emphasis); }
.notif-icon.bad { background: var(--danger-subtle); color: var(--danger-emphasis); }
.notif-icon.star { background: var(--attention-subtle); color: var(--attention-emphasis); }
.notif-icon.warn { background: var(--danger-subtle); color: var(--danger-emphasis); }
.notif-icon.info { background: var(--neutral-subtle); color: var(--fg-muted); }
.notif-main { flex: 1; min-width: 0; }
.notif-title { font-weight: 600; font-size: 14px; }
.notif-content { color: var(--fg-muted); font-size: 13px; margin-top: 2px; word-break: break-all; }
.notif-time { color: var(--fg-subtle); font-size: 12px; margin-top: 4px; }
.notif-arrow { color: var(--fg-subtle); flex-shrink: 0; margin-top: 8px; }
</style>
