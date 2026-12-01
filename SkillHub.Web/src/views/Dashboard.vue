<template>
  <div class="container">
    <h1 class="page-title">
      <svg viewBox="0 0 16 16" width="20" height="20" aria-hidden="true" style="color: var(--fg-muted)">
        <path fill="currentColor" d="M0 1.75A.75.75 0 0 1 .75 1h3.5c.966 0 1.75.784 1.75 1.75v3.5A1.75 1.75 0 0 1 4.25 8.5h-3.5A.75.75 0 0 1 0 7.75Zm9.25 0A.75.75 0 0 1 10 .0h5.25a.75.75 0 0 1 .75.75v5.5a.75.75 0 0 1-.75.75H10a.75.75 0 0 1-.75-.75ZM.75 9.5A.75.75 0 0 1 1.5 10.25v4.5c0 .138.112.25.25.25h3.5a.25.25 0 0 0 .25-.25v-4.5a.75.75 0 0 1 .75-.75h3.75a.75.75 0 0 1 .75.75v4.5c0 .138.112.25.25.25h3.5a.25.25 0 0 0 .25-.25v-8.5a.75.75 0 0 1 1.5 0v8.5A1.75 1.75 0 0 1 14.25 15h-3.5A1.75 1.75 0 0 1 9 13.25v-3.75H7.5v3.75A1.75 1.75 0 0 1 5.75 15h-3.5A1.75 1.75 0 0 1 .5 13.25v-4.5a.75.75 0 0 1 .25-.25Z"/>
      </svg>
      仪表盘
    </h1>

    <!-- 统计卡 -->
    <div class="stat-grid">
      <div class="card stat-card">
        <div class="stat-label">技能总数</div>
        <div class="stat-value">{{ stats.total_skills ?? '—' }}</div>
        <div class="stat-sub muted">已上架 {{ stats.approved_skills ?? 0 }} · 待审 {{ stats.pending_skills ?? 0 }}</div>
      </div>
      <div class="card stat-card">
        <div class="stat-label">总下载量</div>
        <div class="stat-value">{{ stats.total_downloads ?? '—' }}</div>
        <div class="stat-sub muted">全站累计</div>
      </div>
      <div class="card stat-card">
        <div class="stat-label">活跃用户</div>
        <div class="stat-value">{{ stats.total_users ?? '—' }}</div>
        <div class="stat-sub muted">启用状态账号</div>
      </div>
      <div class="card stat-card">
        <div class="stat-label">评价数</div>
        <div class="stat-value">{{ stats.total_reviews ?? '—' }}</div>
        <div class="stat-sub muted">五星制评分</div>
      </div>
    </div>

    <div class="dash-cols">
      <!-- 热门下载 -->
      <div class="card">
        <div class="card-title">
          <svg viewBox="0 0 16 16" width="14" height="14" aria-hidden="true"><path fill="currentColor" d="M8 2a.75.75 0 0 1 .75.75v6.69l1.97-1.97a.749.749 0 0 1 1.06 1.06l-3.25 3.25a.75.75 0 0 1-1.06 0L4.22 8.53a.749.749 0 0 1 1.06-1.06l1.97 1.97V2.75A.75.75 0 0 1 8 2Zm-5 10.25a.75.75 0 0 1 .75-.75h8.5a.75.75 0 0 1 0 1.5h-8.5a.75.75 0 0 1-.75-.75Z"/></svg>
          热门下载
        </div>
        <div v-if="!trendingDownloads.length" class="muted" style="padding:12px 0">暂无数据</div>
        <div v-for="(t, i) in trendingDownloads" :key="t.id" class="trend-row" @click="go(t.id)">
          <span class="rank">{{ i + 1 }}</span>
          <div class="trend-main">
            <div class="trend-name">{{ t.name }}</div>
            <div class="muted">{{ t.owner_name }}</div>
          </div>
          <div class="trend-side">
            <div class="trend-count">{{ t.download_count }}</div>
            <div class="muted">下载</div>
          </div>
        </div>
      </div>

      <!-- 最近更新 -->
      <div class="card">
        <div class="card-title">
          <svg viewBox="0 0 16 16" width="14" height="14" aria-hidden="true"><path fill="currentColor" d="M8 0a8 8 0 1 1 0 16A8 8 0 0 1 8 0ZM5.78 8.75a.75.75 0 0 0-1.06-1.06l-1.25 1.25a.75.75 0 0 0 0 1.06l1.25 1.25a.75.75 0 0 0 1.06-1.06l-.47-.47h4.44a.75.75 0 0 0 .53-.22l1.25-1.25a.75.75 0 1 0-1.06-1.06Z"/></svg>
          最近更新
        </div>
        <div v-if="!trendingRecent.length" class="muted" style="padding:12px 0">暂无数据</div>
        <div v-for="(t, i) in trendingRecent" :key="t.id" class="trend-row" @click="go(t.id)">
          <span class="rank recent">{{ '#' + (i + 1) }}</span>
          <div class="trend-main">
            <div class="trend-name">{{ t.name }}</div>
            <div class="muted">{{ t.owner_name }} · {{ fmtTime(t.updated_at) }}</div>
          </div>
          <div class="trend-side">
            <div class="stars-sm">{{ t.avg_rating ? t.avg_rating.toFixed(1) : '—' }}</div>
            <div class="muted">评分</div>
          </div>
        </div>
      </div>
    </div>

    <!-- 系统状态（健康检查）-->
    <div class="card">
      <div class="card-title">系统状态</div>
      <div v-if="health === null" class="muted">检查中...</div>
      <div v-else class="health-row">
        <span :class="['label', health.status === 'ok' ? 'open' : 'closed']">
          {{ health.status === 'ok' ? '运行正常' : '异常' }}
        </span>
        <span v-if="health.diskFreeGb !== undefined" class="muted">存储磁盘剩余 {{ health.diskFreeGb }} GB</span>
      </div>
    </div>
  </div>
</template>

<script>
import api from '../api'

export default {
  data() {
    return {
      stats: {}, trendingDownloads: [], trendingRecent: [], health: null
    }
  },
  async mounted() {
    try {
      const [s, d, r, h] = await Promise.all([
        api.stats(), api.trending('downloads', 5), api.trending('recent', 5), api.health()
      ])
      this.stats = s.data
      this.trendingDownloads = d.data
      this.trendingRecent = r.data
      this.health = h.data
    } catch { /* 401 拦截器处理 */ }
  },
  methods: {
    go(id) { this.$router.push('/skill/' + id) },
    fmtTime(t) {
      if (!t) return ''
      const d = new Date(t), diff = (Date.now() - d) / 1000
      if (diff < 3600) return Math.max(1, Math.floor(diff / 60)) + ' 分钟前'
      if (diff < 86400) return Math.floor(diff / 3600) + ' 小时前'
      if (diff < 86400 * 30) return Math.floor(diff / 86400) + ' 天前'
      return d.toLocaleDateString('zh-CN')
    }
  }
}
</script>

<style scoped>
.stat-grid {
  display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  gap: 16px; margin-bottom: 16px;
}
.stat-card { padding: 16px; }
.stat-label { font-size: 12px; color: var(--fg-muted); font-weight: 600; }
.stat-value { font-size: 28px; font-weight: 700; margin: 4px 0; letter-spacing: -0.5px; }
.stat-sub { font-size: 12px; }
.dash-cols {
  display: grid; grid-template-columns: 1fr 1fr; gap: 16px; margin-bottom: 16px;
}
.trend-row {
  display: flex; align-items: center; gap: 12px;
  padding: 10px 4px; border-bottom: 1px solid var(--border-muted); cursor: pointer;
}
.trend-row:hover { background: var(--canvas-subtle); }
.trend-row:last-child { border-bottom: none; }
.rank {
  width: 22px; text-align: center; font-weight: 700; font-size: 15px;
  color: var(--fg-subtle); font-style: italic;
}
.trend-main { flex: 1; min-width: 0; }
.trend-name { font-weight: 600; color: var(--accent-emphasis); }
.trend-side { text-align: right; flex-shrink: 0; }
.trend-count { font-weight: 700; font-size: 16px; }
.stars-sm { font-weight: 700; color: #eac54f; }
.health-row { display: flex; align-items: center; gap: 12px; }
</style>
