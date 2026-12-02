<template>
  <div class="container" v-if="skill">
    <!-- Repo 式页头 -->
    <div class="repo-head card">
      <div class="repo-title-row">
        <svg viewBox="0 0 16 16" width="16" height="16" class="repo-icon" aria-hidden="true">
          <path fill="currentColor" d="M2 2.5A2.5 2.5 0 0 1 4.5 0h8.75a.75.75 0 0 1 .75.75v12.5a.75.75 0 0 1-.75.75h-2.5a.75.75 0 0 1 0-1.5h1.75v-2h-8a1 1 0 0 0-.714 1.7.75.75 0 1 1-1.072 1.05A2.495 2.495 0 0 1 2 11.5Zm10.5-1h-8V1h8a.25.25 0 0 1 .25.25v8.5a.25.25 0 0 1-.25.25Z"/>
        </svg>
        <h1 class="repo-name">{{ skill.name }}</h1>
        <span :class="['label', statusClass]">{{ statusText }}</span>
        <span v-if="skill.visibility === 'department'" class="label neutral">部门可见</span>
        <span v-else-if="skill.visibility === 'private'" class="label neutral">私有</span>
      </div>
      <p class="repo-desc">{{ skill.description || '暂无描述' }}</p>
    </div>

    <div class="repo-layout">
      <!-- 主列 -->
      <div class="repo-main">
        <!-- Tab 导航 -->
        <div class="tabnav">
          <button :class="['tabnav-tab', { selected: tab === 'readme' }]" @click="tab = 'readme'">
            <svg viewBox="0 0 16 16" width="14" height="14" aria-hidden="true"><path fill="currentColor" d="M0 1.75A.75.75 0 0 1 .75 1h4.253c1.227 0 2.317.59 3 1.501A3.743 3.743 0 0 1 11.006 1h4.245a.75.75 0 0 1 .75.75v10.5a.75.75 0 0 1-.75.75h-4.507a2.25 2.25 0 0 0-1.591.659l-.622.621a.75.75 0 0 1-1.06 0l-.622-.621A2.25 2.25 0 0 0 5.258 13H.75a.75.75 0 0 1-.75-.75Zm7.251 10.324.004-5.073-.002-2.253A2.25 2.25 0 0 0 5.003 2.5H1.5v9h3.757a3.75 3.75 0 0 1 1.994.574ZM8.755 4.75l-.004 7.322a3.752 3.752 0 0 1 1.992-.572H14.5v-9h-3.495a2.25 2.25 0 0 0-2.25 2.25Z"/></svg>
            概览
          </button>
          <button :class="['tabnav-tab', { selected: tab === 'versions' }]" @click="tab = 'versions'">
            <svg viewBox="0 0 16 16" width="14" height="14" aria-hidden="true"><path fill="currentColor" d="M11.93 8.5a4.002 4.002 0 0 1-7.86 0H.75a.75.75 0 0 1 0-1.5h3.32a4.002 4.002 0 0 1 7.86 0h3.32a.75.75 0 0 1 0 1.5Zm-1.43-.75a2.5 2.5 0 1 0-5 0 2.5 2.5 0 0 0 5 0Z"/></svg>
            版本
            <span class="counter-badge">{{ versions.length }}</span>
          </button>
          <button :class="['tabnav-tab', { selected: tab === 'reviews' }]" @click="tab = 'reviews'; loadReviews()">
            <svg viewBox="0 0 16 16" width="14" height="14" aria-hidden="true"><path fill="currentColor" d="M1.75 1h12.5c.966 0 1.75.784 1.75 1.75v8.5A1.75 1.75 0 0 1 14.25 13H8.061l-2.574 2.573A1.458 1.458 0 0 1 3 14.543V13H1.75A1.75 1.75 0 0 1 0 11.25v-8.5C0 1.784.784 1 1.75 1Zm0 1.5a.25.25 0 0 0-.25.25v8.5c0 .138.112.25.25.25h2a.75.75 0 0 1 .75.75v2.19l2.22-2.22a.747.747 0 0 1 .53-.22h6.25a.25.25 0 0 0 .25-.25v-8.5a.25.25 0 0 0-.25-.25Z"/></svg>
            评价
            <span class="counter-badge">{{ reviews.length }}</span>
          </button>
        </div>

        <!-- 概览 Tab -->
        <div v-if="tab === 'readme'" class="card readme-card">
          <div class="card-title">说明</div>
          <p class="readme-text">{{ skill.description || '暂无描述。上传者未提供详细说明。' }}</p>
          <div class="install-box">
            <div class="install-title">安装方式</div>
            <div class="install-cmd">
              <code>下载 zip 后解压到 ~/.workbuddy/skills/ 目录</code>
              <button class="btn sm copy-btn" @click="copyHint">复制</button>
            </div>
            <p class="muted" v-if="sourceTypeText">类型：{{ sourceTypeText }} · SHA-256 校验见版本列表</p>
          </div>
        </div>

        <!-- 版本 Tab：Commits 式列表 -->
        <div v-if="tab === 'versions'" class="card">
          <div class="card-title">
            版本历史
            <span class="muted">共 {{ versions.length }} 个版本</span>
          </div>
          <div v-if="!versions.length" class="empty-state"><div class="title">暂无版本</div></div>
          <div v-for="v in versions" :key="v.id" class="commit-row">
            <div class="commit-main">
              <div class="commit-title">
                <span class="ver">v{{ v.version }}</span>
                <span class="changelog">{{ v.changelog || '（无更新日志）' }}</span>
              </div>
              <div class="commit-meta">
                <span class="mono muted">{{ v.file_hash ? v.file_hash.slice(0, 8) : '--------' }}</span>
                <span class="muted">{{ fmtSize(v.file_size) }}</span>
                <span class="muted">{{ fmtTime(v.created_at) }}</span>
              </div>
            </div>
            <a class="btn sm" :href="downloadUrl(v.id)">下载</a>
          </div>
        </div>

        <!-- 评价 Tab -->
        <div v-if="tab === 'reviews'">
          <!-- 我的评分表单 -->
          <div class="card rate-form">
            <div class="card-title">我的评价</div>
            <div class="stars-row">
              <div class="star-picker">
                <button
                  v-for="i in 5" :key="i"
                  :class="['star-btn', { filled: i <= myRating }]"
                  @click="myRating = i"
                  :title="i + ' 星'"
                >★</button>
              </div>
              <span class="muted">{{ myRating ? myRating + ' 星' : '点击打分' }}</span>
            </div>
            <textarea v-model="myComment" rows="3" placeholder="使用体验如何？写下你的评价（可选）..." style="margin-top:10px"></textarea>
            <div style="margin-top:10px; display:flex; gap:8px">
              <button class="btn primary" :disabled="!myRating || submitting" @click="submitReview">
                {{ submitting ? '提交中...' : (myExisting ? '更新评价' : '提交评价') }}
              </button>
              <button v-if="myExisting" class="btn" @click="resetMyReview">重置</button>
            </div>
          </div>

          <!-- 评价列表 -->
          <div class="card">
            <div class="card-title">全部评价 <span class="counter-badge">{{ reviews.length }}</span></div>
            <div v-if="!reviews.length" class="empty-state">
              <div class="icon">💬</div>
              <div class="title">还没有评价</div>
              <p>成为第一个评价这个技能的人</p>
            </div>
            <div v-for="r in reviews" :key="r.id" class="review-row">
              <span class="avatar" :title="r.user_name">{{ (r.user_name || 'U').charAt(0) }}</span>
              <div class="review-body">
                <div class="review-head">
                  <b>{{ r.user_name }}</b>
                  <span class="stars">{{ '★'.repeat(r.rating) }}<span class="stars-off">{{ '★'.repeat(5 - r.rating) }}</span></span>
                  <span class="muted">{{ fmtTime(r.created_at) }}</span>
                </div>
                <p v-if="r.comment" class="review-comment">{{ r.comment }}</p>
              </div>
            </div>
          </div>
        </div>
      </div>

      <!-- About 侧栏 -->
      <aside class="repo-aside">
        <div class="card about-card">
          <div class="about-title">关于</div>
          <ul class="about-list">
            <li>
              <span class="about-label">作者</span>
              <span>{{ ownerName || '—' }}</span>
            </li>
            <li>
              <span class="about-label">类型</span>
              <span>{{ sourceTypeText || '—' }}</span>
            </li>
            <li>
              <span class="about-label">状态</span>
              <span :class="['label', statusClass]">{{ statusText }}</span>
            </li>
            <li>
              <span class="about-label">下载量</span>
              <span>{{ skill.download_count ?? 0 }}</span>
            </li>
            <li>
              <span class="about-label">评分</span>
              <span class="stars">{{ skill.avg_rating ? skill.avg_rating.toFixed(1) + ' / 5' : '—' }}</span>
            </li>
            <li>
              <span class="about-label">创建于</span>
              <span>{{ fmtTime(skill.created_at) }}</span>
            </li>
            <li>
              <span class="about-label">更新于</span>
              <span>{{ fmtTime(skill.updated_at) }}</span>
            </li>
          </ul>

          <!-- v1.2：标签（owner 可编辑）-->
          <div class="tags-box">
            <div class="about-label" style="margin-bottom: 6px;">标签</div>
            <div class="tags-list">
              <span v-for="t in tags" :key="t" class="tag-chip">{{ t }}</span>
              <span v-if="!tags.length" class="muted">暂无</span>
            </div>
            <div v-if="isOwner" class="tag-edit">
              <input v-model="tagInput" placeholder="逗号分隔，如：python,爬虫,周报" @keyup.enter="saveTags" />
              <button class="btn sm" @click="saveTags" :disabled="savingTags">保存</button>
            </div>
          </div>

          <a class="btn primary block download-latest" :href="latestDownloadUrl" v-if="latestVersion">
            <svg viewBox="0 0 16 16" width="14" height="14" aria-hidden="true"><path fill="currentColor" d="M2.75 14A1.75 1.75 0 0 1 1 12.25v-2.5a.75.75 0 0 1 1.5 0v2.5c0 .138.112.25.25.25h10.5a.25.25 0 0 0 .25-.25v-2.5a.75.75 0 0 1 1.5 0v2.5A1.75 1.75 0 0 1 13.25 14Zm4.47-4.72a.749.749 0 0 0 1.06 0l3.75-3.75a.749.749 0 1 0-1.06-1.06L8.75 7.19V1.75a.75.75 0 0 0-1.5 0v5.44L4.53 4.47a.749.749 0 1 0-1.06 1.06Z"/></svg>
            下载最新版 v{{ latestVersion.version }}
          </a>

          <!-- v1.2：收藏按钮 -->
          <button class="btn block" :class="{ primary: !favorited }" @click="toggleFav" style="margin-top: 8px;">
            {{ favorited ? '★ 已收藏（点击取消）' : '☆ 收藏' }}
          </button>
        </div>

        <!-- v1.2：相关推荐 -->
        <div class="card" v-if="related.length > 0">
          <div class="about-title">相关技能</div>
          <div v-for="r in related" :key="r.id" class="related-item" @click="goRelated(r.id)">
            <div class="related-name">{{ r.name }}</div>
            <div class="related-meta">
              <span>⬇ {{ r.download_count }}</span>
              <span v-if="r.avg_rating != null">★ {{ r.avg_rating.toFixed(1) }}</span>
            </div>
          </div>
        </div>
      </aside>
    </div>
  </div>
</template>

<script>
import api from '../api'

export default {
  data() {
    return {
      skill: null, versions: [], reviews: [], ownerName: '',
      tab: 'readme', myRating: 0, myComment: '', myExisting: null, submitting: false,
      // v1.2
      favorited: false, tags: [], tagInput: '', savingTags: false, related: []
    }
  },
  computed: {
    isOwner() {
      const me = JSON.parse(sessionStorage.getItem('me') || 'null')
      return !!(me && this.skill && (me.id === this.skill.owner_id || me.role === 'admin'))
    },
    statusText() {
      return { pending: '待审核', approved: '已上架', rejected: '已驳回', offline: '已下架' }
        [this.skill?.status] || this.skill?.status
    },
    statusClass() {
      return { pending: 'pending', approved: 'open', rejected: 'closed', offline: 'closed' }
        [this.skill?.status] || 'neutral'
    },
    sourceTypeText() {
      return this.skill?.source_type === 'workbuddy' ? 'WorkBuddy Skill' : (this.skill?.source_type || 'generic')
    },
    latestVersion() { return this.versions[0] },
    latestDownloadUrl() {
      return this.latestVersion ? api.downloadUrl(this.skill.id, this.latestVersion.id) : '#'
    }
  },
  async mounted() {
    this.loadAll()
  },
  watch: {
    // 相关推荐点击 → 同组件跳转，需手动重载
    '$route.params.id'() { this.loadAll() }
  },
  methods: {
    async loadAll() {
      const id = this.$route.params.id
      try {
        const { data } = await api.detail(id)
        this.skill = data.skill
        this.ownerName = data.owner_name
        this.versions = data.versions || []
        // v1.2：标签 / 收藏态 / 相关推荐
        this.tags = data.tags || []
        this.tagInput = this.tags.join(',')
        this.favorited = !!data.favorited
        this.loadRelated()
      } catch (e) {
        alert(e.response?.data?.message || '加载失败')
      }
    },
    async loadRelated() {
      try {
        const { data } = await api.related(this.skill.id, 5)
        this.related = data || []
      } catch { this.related = [] }
    },
    async toggleFav() {
      try {
        const { data } = await api.favorite(this.skill.id)
        this.favorited = data.favorited
      } catch (e) {
        alert(e.response?.data?.message || '操作失败')
      }
    },
    async saveTags() {
      this.savingTags = true
      try {
        const list = this.tagInput.split(/[,，]/).map(s => s.trim()).filter(Boolean)
        const { data } = await api.setTags(this.skill.id, list)
        this.tags = data.tags || []
        this.tagInput = this.tags.join(',')
      } catch (e) {
        alert(e.response?.data?.message || '保存失败')
      } finally { this.savingTags = false }
    },
    goRelated(id) {
      this.$router.push('/skill/' + id)
    },
    async loadReviews() {
      try {
        const { data } = await api.reviews(this.skill.id)
        this.reviews = data
        // 回填我的既有评价
        const me = JSON.parse(sessionStorage.getItem('me') || 'null')
        this.myExisting = data.find(r => me && r.user_id === me.id) || null
        if (this.myExisting) {
          this.myRating = this.myExisting.rating
          this.myComment = this.myExisting.comment || ''
        }
      } catch { }
    },
    async submitReview() {
      if (!this.myRating) return
      this.submitting = true
      try {
        await api.rate(this.skill.id, this.myRating, this.myComment)
        await this.loadReviews()
        // 刷新详情的 avg_rating
        const { data } = await api.detail(this.skill.id)
        this.skill = data.skill
      } catch (e) {
        alert(e.response?.data?.message || '评价失败')
      } finally { this.submitting = false }
    },
    resetMyReview() { this.myRating = 0; this.myComment = ''; this.myExisting = null },
    copyHint() { /* 简化：无需真实剪贴板 */ },
    downloadUrl(versionId) { return api.downloadUrl(this.skill.id, versionId) },
    fmtSize(n) { return n > 1048576 ? (n / 1048576).toFixed(1) + ' MB' : (n / 1024).toFixed(0) + ' KB' },
    fmtTime(t) { return t ? new Date(t).toLocaleString('zh-CN', { hour12: false }) : '—' }
  }
}
</script>

<style scoped>
.repo-head { padding: 20px; }
.repo-title-row { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; }
.repo-icon { color: var(--fg-muted); flex-shrink: 0; }
.repo-name { font-size: 20px; font-weight: 400; }
.repo-name::before { content: none; }
.repo-desc { color: var(--fg-muted); font-size: 14px; margin-top: 6px; }
.repo-layout {
  display: grid; grid-template-columns: 1fr 296px; gap: 16px; align-items: start;
}
.tabnav { margin-bottom: 16px; }

/* readme */
.readme-card { padding-bottom: 8px; }
.readme-text { color: var(--fg-default); line-height: 1.7; padding: 8px 0 16px; }
.install-box {
  background: var(--canvas-subtle); border: 1px solid var(--border-muted);
  border-radius: var(--radius); padding: 12px;
}
.install-title { font-size: 12px; font-weight: 600; color: var(--fg-muted); margin-bottom: 8px; }
.install-cmd {
  display: flex; align-items: center; justify-content: space-between; gap: 8px;
  background: var(--canvas); border: 1px solid var(--border-default);
  border-radius: var(--radius); padding: 8px 12px;
}
.install-cmd code { font-size: 13px; font-family: ui-monospace, Consolas, monospace; }
.copy-btn { flex-shrink: 0; }

/* versions (commits 式) */
.commit-row {
  display: flex; align-items: center; justify-content: space-between;
  padding: 12px 0; border-bottom: 1px solid var(--border-muted); gap: 12px;
}
.commit-row:last-child { border-bottom: none; }
.commit-title { display: flex; align-items: center; gap: 10px; }
.ver {
  font-family: ui-monospace, Consolas, monospace; font-size: 13px;
  background: var(--neutral-subtle); color: var(--accent-emphasis);
  padding: 2px 8px; border-radius: var(--radius); font-weight: 600;
}
.changelog { font-size: 14px; }
.commit-meta { display: flex; gap: 12px; margin-top: 4px; align-items: center; }
.mono { font-family: ui-monospace, Consolas, monospace; }

/* reviews */
.rate-form { margin-bottom: 16px; }
.stars-row { display: flex; align-items: center; gap: 12px; }
.star-picker { display: inline-flex; gap: 2px; }
.star-btn {
  background: none; border: none; font-size: 26px; line-height: 1;
  color: var(--border-default); cursor: pointer; padding: 0 2px;
  transition: color .1s, transform .1s;
}
.star-btn:hover { transform: scale(1.15); }
.star-btn.filled { color: #eac54f; }
.review-row {
  display: flex; gap: 12px; padding: 14px 0;
  border-bottom: 1px solid var(--border-muted);
}
.review-row:last-child { border-bottom: none; }
.avatar {
  width: 32px; height: 32px; border-radius: 50%; flex-shrink: 0;
  background: linear-gradient(135deg, #0969da, #ae3ec9);
  color: #fff; font-weight: 700; font-size: 14px;
  display: inline-flex; align-items: center; justify-content: center;
}
.review-head { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; }
.stars { color: #eac54f; font-size: 13px; }
.stars-off { color: var(--border-default); }
.review-comment { color: var(--fg-default); font-size: 14px; margin-top: 6px; line-height: 1.6; }

/* about sidebar */
.about-card { padding: 16px; }
.about-title {
  font-size: 16px; font-weight: 600; padding-bottom: 8px;
  border-bottom: 1px solid var(--border-muted); margin-bottom: 12px;
}
.about-list { list-style: none; }
.about-list li {
  display: flex; justify-content: space-between; align-items: center;
  padding: 6px 0; font-size: 14px; gap: 12px;
}
.about-label { color: var(--fg-muted); flex-shrink: 0; }
.download-latest { margin-top: 16px; }

/* v1.2：标签 / 相关推荐 */
.tags-box { margin-top: 14px; padding-top: 12px; border-top: 1px solid var(--border-muted); }
.tags-list { display: flex; flex-wrap: wrap; gap: 6px; }
.tag-chip {
  font-size: 12px; padding: 0 8px; line-height: 20px; border-radius: 2em;
  background: var(--neutral-subtle); color: var(--accent-emphasis);
}
.tag-edit { display: flex; gap: 6px; margin-top: 8px; }
.tag-edit input { font-size: 12px; padding: 4px 8px; }
.related-item {
  padding: 10px 4px; border-bottom: 1px solid var(--border-muted); cursor: pointer;
}
.related-item:last-child { border-bottom: none; }
.related-item:hover .related-name { color: var(--accent-emphasis); }
.related-name { font-size: 13px; font-weight: 600; }
.related-meta { display: flex; gap: 12px; color: var(--fg-muted); font-size: 12px; margin-top: 4px; }
</style>
