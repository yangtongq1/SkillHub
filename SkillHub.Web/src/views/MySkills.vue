<template>
  <div class="container">
    <div class="page-head">
      <div>
        <h1 class="page-title">我的技能</h1>
        <p class="muted">管理我上传的技能包（含待审 / 驳回 / 下架）</p>
      </div>
      <router-link to="/upload" class="btn primary">上传技能</router-link>
    </div>

    <!-- 状态过滤 chips -->
    <div class="status-chips">
      <button :class="['chip', { active: statusFilter === null }]" @click="setFilter(null)">
        全部 <span class="counter-badge">{{ items.length }}</span>
      </button>
      <button :class="['chip', { active: statusFilter === 'approved' }]" @click="setFilter('approved')">已上架</button>
      <button :class="['chip', { active: statusFilter === 'pending' }]" @click="setFilter('pending')">待审核</button>
      <button :class="['chip', { active: statusFilter === 'rejected' }]" @click="setFilter('rejected')">已驳回</button>
      <button :class="['chip', { active: statusFilter === 'offline' }]" @click="setFilter('offline')">已下架</button>
    </div>

    <div v-if="loading" class="card empty-state"><div class="title">加载中...</div></div>

    <div v-else-if="!items.length" class="card empty-state">
      <div class="icon">🚀</div>
      <div class="title">还没有上传过技能</div>
      <p>把团队的智慧沉淀成可复用的技能包</p>
      <router-link to="/upload" class="btn primary" style="margin-top:12px">上传第一个技能</router-link>
    </div>

    <div v-else class="card skill-table-card">
      <table>
        <thead>
          <tr>
            <th>技能</th><th>可见性</th><th>状态</th><th>下载</th><th>评分</th><th>更新时间</th><th></th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="s in filtered" :key="s.id">
            <td>
              <router-link :to="'/skill/' + s.id" class="skill-link">{{ s.name }}</router-link>
              <div class="muted desc-line">{{ s.description || '暂无描述' }}</div>
            </td>
            <td>
              <span class="label neutral" v-if="s.visibility === 'department'">部门</span>
              <span class="label neutral" v-else-if="s.visibility === 'private'">私有</span>
              <span v-else>全员</span>
            </td>
            <td><span :class="['label', statusClass(s.status)]">{{ statusText(s.status) }}</span></td>
            <td>{{ s.download_count }}</td>
            <td>{{ s.avg_rating ? s.avg_rating.toFixed(1) : '—' }}</td>
            <td class="muted">{{ fmtTime(s.updated_at) }}</td>
            <td><router-link :to="'/skill/' + s.id" class="btn sm">查看</router-link></td>
          </tr>
        </tbody>
      </table>
    </div>
  </div>
</template>

<script>
import api from '../api'

export default {
  data() {
    return { items: [], loading: false, statusFilter: null }
  },
  computed: {
    filtered() {
      return this.statusFilter ? this.items.filter(s => s.status === this.statusFilter) : this.items
    }
  },
  mounted() { this.load() },
  methods: {
    async load() {
      this.loading = true
      try {
        const { data } = await api.list({ mine: true, page: 1, pageSize: 100, sortBy: 'updated' })
        this.items = data.items
      } catch { }
      finally { this.loading = false }
    },
    setFilter(f) { this.statusFilter = f },
    statusText(s) {
      return { pending: '待审核', approved: '已上架', rejected: '已驳回', offline: '已下架' }[s] || s
    },
    statusClass(s) {
      return { pending: 'pending', approved: 'open', rejected: 'closed', offline: 'closed' }[s] || 'neutral'
    },
    fmtTime(t) { return t ? new Date(t).toLocaleString('zh-CN', { hour12: false }) : '—' }
  }
}
</script>

<style scoped>
.page-head {
  display: flex; justify-content: space-between; align-items: flex-start; margin-bottom: 8px;
}
.page-head .page-title { margin-bottom: 2px; }
.status-chips {
  display: flex; gap: 8px; margin: 12px 0 16px; flex-wrap: wrap;
}
.chip {
  border: 1px solid var(--border-default); background: var(--canvas);
  padding: 4px 12px; border-radius: 2em; font-size: 13px; cursor: pointer;
  color: var(--fg-muted); display: inline-flex; align-items: center; gap: 6px;
}
.chip:hover { background: var(--canvas-subtle); }
.chip.active {
  background: var(--neutral-subtle); color: var(--accent-emphasis);
  border-color: rgba(9,105,218,0.3); font-weight: 600;
}
.skill-table-card { padding: 8px 16px; }
.skill-link { font-weight: 600; font-size: 14px; }
.desc-line {
  max-width: 360px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; margin-top: 2px;
}
</style>
