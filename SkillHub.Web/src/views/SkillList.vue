<template>
  <div class="container">
    <!-- 页头 -->
    <div class="page-head">
      <div>
        <h1 class="explore-title">探索技能</h1>
        <p class="muted">发现、下载并复用团队沉淀的技能包</p>
      </div>
      <router-link to="/upload" class="btn primary">
        <svg viewBox="0 0 16 16" width="14" height="14" aria-hidden="true">
          <path fill="currentColor" d="M2.75 14A1.75 1.75 0 0 1 1 12.25v-2.5a.75.75 0 0 1 1.5 0v2.5c0 .138.112.25.25.25h10.5a.25.25 0 0 0 .25-.25v-2.5a.75.75 0 0 1 1.5 0v2.5A1.75 1.75 0 0 1 13.25 14Zm4.47-4.72a.749.749 0 0 0 1.06 0l3.75-3.75a.749.749 0 1 0-1.06-1.06L8.75 7.19V1.75a.75.75 0 0 0-1.5 0v5.44L4.53 4.47a.749.749 0 1 0-1.06 1.06Z"/>
        </svg>
        上传技能
      </router-link>
    </div>

    <div class="explore-layout">
      <!-- 左侧：分类 + 标签云 -->
      <aside class="filter-panel card">
        <div class="filter-head">分类</div>
        <ul class="filter-list">
          <li>
            <button :class="['filter-item', { active: !q.categoryId }]" @click="setCategory(null)">
              全部
              <span class="counter-badge">{{ totalCount }}</span>
            </button>
          </li>
          <li v-for="c in categories" :key="c.id">
            <button :class="['filter-item', { active: q.categoryId === c.id }]" @click="setCategory(c.id)">
              {{ c.name }}
              <span class="counter-badge">{{ c.skill_count }}</span>
            </button>
          </li>
        </ul>
        <div class="filter-head" style="margin-top: 12px; border-top: 1px solid var(--border-muted); padding-top: 10px;">热门标签</div>
        <div class="tag-cloud">
          <button v-for="t in tagCloud" :key="t.tag"
                  :class="['tag-chip', { active: q.tag === t.tag }]"
                  @click="toggleTag(t.tag)">
            {{ t.tag }} <span class="tag-n">{{ t.count }}</span>
          </button>
          <div v-if="tagCloud.length === 0" class="muted" style="padding: 4px 10px;">暂无标签</div>
        </div>
      </aside>

      <!-- 右侧：工具栏 + 列表 -->
      <div class="main-col">
        <div class="toolbar card">
          <div class="search-wrap">
            <svg viewBox="0 0 16 16" width="14" height="14" class="s-icon" aria-hidden="true">
              <path fill="currentColor" d="M10.68 11.74a6 6 0 0 1-7.922-8.982 6 6 0 0 1 8.982 7.922l3.04 3.04a.75.75 0 0 1-1.06 1.06ZM11.5 7a4.5 4.5 0 1 0-9 0 4.5 4.5 0 0 0 9 0Z"/>
            </svg>
            <input v-model="q.keyword" placeholder="搜索名称 / 描述 / 标签..." @keyup.enter="search" />
          </div>
          <select v-model="q.sortBy" @change="load" class="sort-select">
            <option value="updated">最近更新</option>
            <option value="downloads">最多下载</option>
            <option value="rating">最高评分</option>
          </select>
          <button class="btn" @click="search">搜索</button>
        </div>

        <div v-if="loading" class="card empty-state"><div class="title">加载中...</div></div>

        <div v-else-if="items.length === 0" class="card empty-state">
          <div class="icon">📦</div>
          <div class="title">没有找到技能</div>
          <p>换个关键词试试，或者成为第一个上传者</p>
        </div>

        <div v-else class="skill-list card">
          <div v-for="s in items" :key="s.id" class="skill-row" @click="go(s.id)">
            <div class="row-main">
              <div class="row-title">
                <span class="s-name">{{ s.name }}</span>
                <span v-if="s.visibility === 'department'" class="label neutral">部门</span>
                <span v-else-if="s.visibility === 'private'" class="label neutral">私有</span>
                <span v-if="s.status === 'pending'" class="label pending">待审核</span>
                <span v-else-if="s.status === 'rejected'" class="label closed">已驳回</span>
                <span v-else-if="s.status === 'offline'" class="label closed">已下架</span>
                <span v-for="t in tagList(s).slice(0, 3)" :key="t" class="tag-chip sm" @click.stop="filterTag(t)">{{ t }}</span>
              </div>
              <p class="s-desc">{{ s.description || '暂无描述' }}</p>
              <div class="row-meta">
                <span v-if="ownerName(s)">{{ ownerName(s) }}</span>
                <span class="meta-item">
                  <svg viewBox="0 0 16 16" width="14" height="14" aria-hidden="true"><path fill="currentColor" d="M2 2.5A2.5 2.5 0 0 1 4.5 0h8.75a.75.75 0 0 1 .75.75v12.5a.75.75 0 0 1-.75.75h-2.5a.75.75 0 0 1 0-1.5h1.75v-2h-8a1 1 0 0 0-.714 1.7.75.75 0 1 1-1.072 1.05A2.495 2.495 0 0 1 2 11.5Zm10.5-1h-8V1h8a.25.25 0 0 1 .25.25v8.5a.25.25 0 0 1-.25.25Z"/></svg>
                  {{ s.download_count }}
                </span>
                <span class="meta-item">
                  <svg viewBox="0 0 16 16" width="14" height="14" aria-hidden="true"><path fill="currentColor" d="M8 .25a.75.75 0 0 1 .673.418l1.882 3.815 4.21.612a.75.75 0 0 1 .416 1.279l-3.046 2.97.719 4.192a.751.751 0 0 1-1.088.791L8 12.347l-3.766 1.98a.75.75 0 0 1-1.088-.79l.72-4.194L.818 6.374a.75.75 0 0 1 .416-1.28l4.21-.611L7.327.668A.75.75 0 0 1 8 .25Z"/></svg>
                  {{ s.avg_rating ? s.avg_rating.toFixed(1) : '—' }}
                </span>
                <span class="meta-item" v-if="s.updated_at">更新于 {{ fmtTime(s.updated_at) }}</span>
              </div>
            </div>
            <button class="star-btn" :class="{ active: s.is_favorited }" @click.stop="toggleFav(s)" :title="s.is_favorited ? '取消收藏' : '收藏'">
              <svg viewBox="0 0 16 16" width="18" height="18" aria-hidden="true">
                <path fill="currentColor" d="M8 .25a.75.75 0 0 1 .673.418l1.882 3.815 4.21.612a.75.75 0 0 1 .416 1.279l-3.046 2.97.719 4.192a.751.751 0 0 1-1.088.791L8 12.347l-3.766 1.98a.75.75 0 0 1-1.088-.79l.72-4.194L.818 6.374a.75.75 0 0 1 .416-1.28l4.21-.611L7.327.668A.75.75 0 0 1 8 .25Z"/>
              </svg>
            </button>
          </div>
        </div>

        <div class="pager" v-if="pages > 1">
          <button class="btn sm" :disabled="q.page <= 1" @click="q.page--; load()">上一页</button>
          <span class="page-info">{{ q.page }} / {{ pages }}</span>
          <button class="btn sm" :disabled="q.page >= pages" @click="q.page++; load()">下一页</button>
        </div>
      </div>
    </div>
  </div>
</template>

<script>
import api from '../api'

export default {
  data() {
    return {
      q: { keyword: '', categoryId: null, tag: null, sortBy: 'updated', page: 1, pageSize: 20 },
      items: [], total: 0, totalCount: 0, categories: [], tagCloud: [], loading: false
    }
  },
  computed: {
    pages() { return Math.ceil(this.total / this.q.pageSize) }
  },
  mounted() {
    // 从全局搜索框带过来的关键词
    if (this.$route.query.kw) this.q.keyword = this.$route.query.kw
    if (this.$route.query.tag) this.q.tag = this.$route.query.tag
    this.load()
    this.loadCategories()
    this.loadTagCloud()
  },
  methods: {
    async load() {
      this.loading = true
      try {
        const { data } = await api.list(this.q)
        this.items = data.items
        this.total = data.total
      } catch { /* 401 已被拦截器处理 */ }
      finally { this.loading = false }
    },
    async loadCategories() {
      try {
        const { data } = await api.categories()
        this.categories = data
        this.totalCount = data.reduce((s, c) => s + c.skill_count, 0)
      } catch { }
    },
    async loadTagCloud() {
      try {
        const { data } = await api.tagCloud(15)
        this.tagCloud = data || []
      } catch { }
    },
    setCategory(id) {
      this.q.categoryId = id
      this.q.page = 1
      this.load()
    },
    toggleTag(tag) {
      this.q.tag = this.q.tag === tag ? null : tag
      this.q.page = 1
      this.load()
    },
    filterTag(tag) {
      this.q.tag = tag
      this.q.page = 1
      this.load()
    },
    async toggleFav(s) {
      try {
        const { data } = await api.favorite(s.id)
        s.is_favorited = data.favorited
      } catch { }
    },
    search() { this.q.page = 1; this.load() },
    tagList(s) { return (s.tags || '').split(',').filter(Boolean) },
    go(id) { this.$router.push('/skill/' + id) },
    ownerName(s) { return s.owner_name || '' },
    fmtTime(t) {
      if (!t) return ''
      const d = new Date(t), now = new Date()
      const diff = (now - d) / 1000
      if (diff < 60) return '刚刚'
      if (diff < 3600) return Math.floor(diff / 60) + ' 分钟前'
      if (diff < 86400) return Math.floor(diff / 3600) + ' 小时前'
      if (diff < 86400 * 30) return Math.floor(diff / 86400) + ' 天前'
      return d.toLocaleDateString('zh-CN')
    }
  }
}
</script>

<style scoped>
.page-head {
  display: flex; justify-content: space-between; align-items: flex-start;
  margin-bottom: 16px;
}
.explore-title { font-size: 22px; font-weight: 600; }
.explore-layout {
  display: grid; grid-template-columns: 240px 1fr; gap: 16px; align-items: start;
}
.filter-panel { position: sticky; top: 72px; padding: 8px; }
.filter-head {
  font-size: 14px; font-weight: 600; padding: 8px 10px 4px;
}
.filter-list { list-style: none; margin-top: 4px; }
.filter-item {
  display: flex; justify-content: space-between; align-items: center;
  width: 100%; padding: 6px 10px; border: none; background: none;
  border-radius: var(--radius); font-size: 14px; cursor: pointer;
  color: var(--fg-default); text-align: left;
}
.filter-item:hover { background: var(--canvas-subtle); }
.filter-item.active { background: var(--neutral-subtle); font-weight: 600; }
.toolbar {
  display: flex; gap: 8px; padding: 10px; align-items: center;
}
.search-wrap { position: relative; flex: 1; }
.s-icon {
  position: absolute; left: 10px; top: 50%; transform: translateY(-50%);
  color: var(--fg-subtle);
}
.search-wrap input { padding-left: 32px; }
.sort-select { width: 130px; flex-shrink: 0; }

.skill-list { padding: 0; overflow: hidden; }
.skill-row {
  display: flex; padding: 16px; cursor: pointer;
  border-bottom: 1px solid var(--border-muted);
  transition: background .1s;
}
.skill-row:last-child { border-bottom: none; }
.skill-row:hover { background: var(--canvas-subtle); }
.row-main { flex: 1; min-width: 0; }
.row-title { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; }
.s-name { font-size: 16px; font-weight: 600; color: var(--accent-emphasis); }
.s-desc {
  color: var(--fg-muted); font-size: 13px; margin: 4px 0 8px;
  overflow: hidden; text-overflow: ellipsis; white-space: nowrap;
}
.row-meta {
  display: flex; gap: 14px; color: var(--fg-muted); font-size: 12px; align-items: center;
}
.meta-item { display: inline-flex; align-items: center; gap: 4px; }

/* 标签 chip + 星标（v1.2） */
.tag-chip {
  display: inline-flex; align-items: center; gap: 3px;
  font-size: 12px; padding: 0 8px; line-height: 20px;
  border-radius: 2em; cursor: pointer; border: 1px solid transparent;
  background: var(--neutral-subtle); color: var(--accent-emphasis);
}
.tag-chip:hover { border-color: var(--accent-emphasis); }
.tag-chip.active { background: var(--accent-emphasis); color: #fff; }
.tag-chip.sm { font-size: 11px; padding: 0 7px; line-height: 18px; }
.tag-n { font-size: 10px; opacity: .75; }
.tag-cloud { display: flex; flex-wrap: wrap; gap: 6px; padding: 4px 10px 10px; }
.star-btn {
  flex-shrink: 0; align-self: center; background: none; border: none; cursor: pointer;
  padding: 6px; border-radius: var(--radius); color: var(--border-default);
  transition: color .12s, background .12s;
}
.star-btn:hover { color: #eac54f; background: var(--canvas-subtle); }
.star-btn.active { color: #eac54f; }
.star-btn.active:hover { color: var(--danger-emphasis); background: var(--danger-subtle); }
.pager {
  display: flex; gap: 12px; justify-content: center; align-items: center; margin: 18px 0;
}
.page-info { color: var(--fg-muted); font-size: 13px; }
</style>
