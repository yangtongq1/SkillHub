<template>
  <div class="container">
    <h1 class="page-title">
      <svg viewBox="0 0 16 16" width="20" height="20" aria-hidden="true">
        <path fill="#eac54f" d="M8 .25a.75.75 0 0 1 .673.418l1.882 3.815 4.21.612a.75.75 0 0 1 .416 1.279l-3.046 2.97.719 4.192a.751.751 0 0 1-1.088.791L8 12.347l-3.766 1.98a.75.75 0 0 1-1.088-.79l.72-4.194L.818 6.374a.75.75 0 0 1 .416-1.28l4.21-.611L7.327.668A.75.75 0 0 1 8 .25Z"/>
      </svg>
      我的收藏
    </h1>

    <div class="toolbar">
      <input v-model="keyword" placeholder="在收藏中搜索..." @keyup.enter="load" style="max-width: 320px;" />
      <button class="btn" @click="load">搜索</button>
    </div>

    <div class="card" style="padding: 0; overflow: hidden;">
      <div v-if="loading" class="empty-state">加载中...</div>
      <div v-else-if="items.length === 0" class="empty-state">
        <div class="icon">⭐</div>
        <div class="title">还没有收藏任何技能</div>
        <div>在技能列表点击星标即可收藏</div>
      </div>
      <div v-else>
        <div v-for="s in items" :key="s.id" class="fav-row" @click="go(s)">
          <div class="fav-main">
            <div class="fav-name">
              <b>{{ s.name }}</b>
              <span v-for="t in tagList(s)" :key="t" class="tag-chip sm" @click.stop="filterTag(t)">{{ t }}</span>
            </div>
            <div class="fav-desc">{{ s.description || '—' }}</div>
            <div class="fav-meta">
              <span>⬇ {{ s.download_count }}</span>
              <span v-if="s.avg_rating != null">★ {{ s.avg_rating.toFixed(1) }}</span>
              <span>{{ s.owner_name }}</span>
            </div>
          </div>
          <button class="star-btn active" @click.stop="unfav(s)" title="取消收藏">
            <svg viewBox="0 0 16 16" width="18" height="18" aria-hidden="true">
              <path fill="currentColor" d="M8 .25a.75.75 0 0 1 .673.418l1.882 3.815 4.21.612a.75.75 0 0 1 .416 1.279l-3.046 2.97.719 4.192a.751.751 0 0 1-1.088.791L8 12.347l-3.766 1.98a.75.75 0 0 1-1.088-.79l.72-4.194L.818 6.374a.75.75 0 0 1 .416-1.28l4.21-.611L7.327.668A.75.75 0 0 1 8 .25Z"/>
            </svg>
          </button>
        </div>
      </div>
    </div>

    <div class="pager" v-if="total > pageSize">
      <button class="btn sm" :disabled="page <= 1" @click="page--; load()">上一页</button>
      <span class="muted">{{ page }} / {{ Math.ceil(total / pageSize) }}</span>
      <button class="btn sm" :disabled="page >= Math.ceil(total / pageSize)" @click="page++; load()">下一页</button>
    </div>
  </div>
</template>

<script>
import api from '../api'

export default {
  data() {
    return { items: [], keyword: '', page: 1, pageSize: 20, total: 0, loading: true }
  },
  async mounted() { this.load() },
  methods: {
    async load() {
      this.loading = true
      try {
        const { data } = await api.list({
          favorite: true, kw: this.keyword || undefined,
          page: this.page, pageSize: this.pageSize
        })
        this.items = data.items || []
        this.total = data.total || 0
      } catch { this.items = [] }
      this.loading = false
    },
    go(s) { this.$router.push('/skill/' + s.id) },
    tagList(s) { return (s.tags || '').split(',').filter(Boolean) },
    filterTag(t) { this.$router.push({ path: '/', query: { tag: t } }) },
    async unfav(s) {
      try {
        await api.favorite(s.id)
        this.items = this.items.filter(x => x.id !== s.id)
        this.total = Math.max(0, this.total - 1)
      } catch {}
    }
  }
}
</script>

<style scoped>
.toolbar { display: flex; gap: 10px; margin-bottom: 16px; }
.fav-row {
  display: flex; align-items: center; gap: 12px;
  padding: 14px 16px; border-bottom: 1px solid var(--border-muted); cursor: pointer;
}
.fav-row:last-child { border-bottom: none; }
.fav-row:hover { background: var(--canvas-subtle); }
.fav-main { flex: 1; min-width: 0; }
.fav-name { font-size: 14px; display: flex; align-items: center; gap: 6px; flex-wrap: wrap; }
.fav-desc {
  color: var(--fg-muted); font-size: 13px; margin-top: 2px;
  overflow: hidden; text-overflow: ellipsis; white-space: nowrap;
}
.fav-meta { display: flex; gap: 14px; color: var(--fg-subtle); font-size: 12px; margin-top: 6px; }
.star-btn {
  flex-shrink: 0; background: none; border: none; cursor: pointer; padding: 6px;
  color: #eac54f; border-radius: var(--radius);
}
.star-btn.active:hover { color: var(--danger-emphasis); background: var(--danger-subtle); }
.tag-chip.sm {
  font-size: 11px; padding: 0 7px; line-height: 18px;
}
.pager { display: flex; align-items: center; justify-content: center; gap: 14px; margin-top: 16px; }
</style>
