<template>
  <div class="container">
    <h1 class="page-title">管理控制台</h1>

    <!-- GitHub Settings 式 tab 导航 -->
    <div class="tabnav">
      <button :class="['tabnav-tab', { selected: tab === 'stats' }]" @click="tab = 'stats'">概览</button>
      <button :class="['tabnav-tab', { selected: tab === 'users' }]" @click="tab = 'users'; loadUsers()">用户</button>
      <button :class="['tabnav-tab', { selected: tab === 'create' }]" @click="tab = 'create'">批量建号</button>
      <button :class="['tabnav-tab', { selected: tab === 'whitelist' }]" @click="tab = 'whitelist'; loadWhitelist()">免审白名单</button>
      <button :class="['tabnav-tab', { selected: tab === 'audit' }]" @click="tab = 'audit'; loadAudit()">审计日志</button>
    </div>

    <!-- ===== 概览 ===== -->
    <div v-if="tab === 'stats'" class="stats-wrap">
      <div class="stat-grid">
        <div class="card stat-card">
          <div class="stat-label">技能总数</div>
          <div class="stat-value">{{ stats.total_skills ?? '—' }}</div>
          <div class="muted">上架 {{ stats.approved_skills ?? 0 }} / 待审 {{ stats.pending_skills ?? 0 }}</div>
        </div>
        <div class="card stat-card">
          <div class="stat-label">总下载量</div>
          <div class="stat-value">{{ stats.total_downloads ?? '—' }}</div>
          <div class="muted">全站累计</div>
        </div>
        <div class="card stat-card">
          <div class="stat-label">用户数</div>
          <div class="stat-value">{{ stats.total_users ?? '—' }}</div>
          <div class="muted">启用状态账号</div>
        </div>
        <div class="card stat-card">
          <div class="stat-label">评价数</div>
          <div class="stat-value">{{ stats.total_reviews ?? '—' }}</div>
          <div class="muted">五星制</div>
        </div>
      </div>

      <!-- 治理动作：下架/恢复 -->
      <div class="card">
        <div class="card-title">技能治理</div>
        <p class="muted" style="margin-bottom:10px">对违规技能执行下架，或恢复误下架的技能（操作将记入审计日志）</p>
        <div class="gov-row">
          <input v-model="govId" placeholder="技能 ID" class="gov-input" />
          <button class="btn danger" @click="gov('offline')">下架</button>
          <button class="btn" @click="gov('approved')">恢复上架</button>
          <span v-if="govMsg" class="muted" style="margin-left:8px">{{ govMsg }}</span>
        </div>
      </div>
    </div>

    <!-- ===== 用户 ===== -->
    <div v-if="tab === 'users'" class="card">
      <div class="card-title">用户列表 <span class="counter-badge">{{ usersTotal }}</span></div>
      <table>
        <thead>
          <tr><th>ID</th><th>用户名</th><th>姓名</th><th>角色</th><th>部门</th><th>最近登录</th><th>状态</th><th>操作</th></tr>
        </thead>
        <tbody>
          <tr v-for="u in users" :key="u.id">
            <td class="mono">{{ u.id }}</td>
            <td>{{ u.username }}</td>
            <td>{{ u.displayName }}</td>
            <td>
              <span :class="['label', roleClass(u.role)]">{{ roleText(u.role) }}</span>
            </td>
            <td>{{ u.department_id ?? '—' }}</td>
            <td class="muted">{{ fmtTime(u.last_login_at) }}</td>
            <td><span :class="['label', u.active ? 'open' : 'closed']">{{ u.active ? '启用' : '停用' }}</span></td>
            <td>
              <button class="btn sm" @click="toggle(u)">{{ u.active ? '停用' : '启用' }}</button>
              <button class="btn sm" @click="reset(u)">重置密码</button>
            </td>
          </tr>
        </tbody>
      </table>
      <div v-if="resetResult" class="flash success" style="margin-top:12px">
        重置结果：<code>{{ resetResult }}</code>（仅显示一次，请立即转交用户）
      </div>
    </div>

    <!-- ===== 批量建号 ===== -->
    <div v-if="tab === 'create'" class="card">
      <div class="card-title">批量建号</div>
      <p class="muted" style="margin-bottom:10px">
        每行一个：用户名,姓名,角色(employee/reviewer),部门ID,上级用户ID（后三项可空）。初始密码一次性返回。
      </p>
      <textarea v-model="raw" rows="8" placeholder="zhangsan,张三,employee,1,&#10;lisi,李四,reviewer,1," class="mono-input"></textarea>
      <button class="btn primary" style="margin-top:10px" :disabled="creating" @click="create">
        {{ creating ? '创建中...' : '批量创建' }}
      </button>
      <div v-if="created.length" class="created-result">
        <div class="card-title" style="margin-top:14px">初始密码（仅显示一次）</div>
        <table>
          <thead><tr><th>用户名</th><th>初始密码</th><th>状态</th></tr></thead>
          <tbody>
            <tr v-for="c in created" :key="c.username">
              <td>{{ c.username }}</td>
              <td><code>{{ c.initialPassword || '—' }}</code></td>
              <td>{{ c.error || '✅ 成功' }}</td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>

    <!-- ===== 白名单 ===== -->
    <div v-if="tab === 'whitelist'">
      <div class="card">
        <div class="card-title">
          新增白名单
        </div>
        <p class="muted" style="margin-bottom:10px">白名单内的用户/部门上传的技能免审直接上架</p>
        <div class="wl-form">
          <select v-model="wl.targetType" class="wl-type">
            <option value="user">用户</option>
            <option value="department">部门</option>
          </select>
          <input v-model.number="wl.targetId" placeholder="目标 ID" class="wl-id" />
          <input v-model="wl.reason" placeholder="原因（如：信得过的高级账号）" class="wl-reason" />
          <button class="btn primary" @click="addWl">添加</button>
        </div>
      </div>
      <div class="card">
        <div class="card-title">白名单列表 <span class="counter-badge">{{ whitelist.length }}</span></div>
        <div v-if="!whitelist.length" class="muted" style="padding:8px 0">暂无条目</div>
        <table v-else>
          <thead><tr><th>类型</th><th>目标</th><th>原因</th><th>授权人</th><th>时间</th><th></th></tr></thead>
          <tbody>
            <tr v-for="w in whitelist" :key="w.id">
              <td><span class="label accent">{{ w.target_type === 'user' ? '用户' : '部门' }}</span></td>
              <td>{{ w.target_name || ('#' + w.target_id) }}</td>
              <td>{{ w.reason || '—' }}</td>
              <td>{{ w.granted_by_name || ('#' + w.granted_by) }}</td>
              <td class="muted">{{ fmtTime(w.granted_at) }}</td>
              <td><button class="btn sm danger" @click="removeWl(w)">移除</button></td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>

    <!-- ===== 审计日志 ===== -->
    <div v-if="tab === 'audit'">
      <div class="card">
        <div class="card-title">审计日志</div>
        <div class="audit-filters">
          <select v-model="auditQ.action" @change="loadAudit" class="af-action">
            <option value="">全部动作</option>
            <option v-for="a in actionTypes" :key="a" :value="a">{{ a }}</option>
          </select>
          <input v-model="auditQ.userId" placeholder="用户 ID" class="af-user" @keyup.enter="loadAudit" />
          <button class="btn" @click="loadAudit">查询</button>
        </div>
        <div v-if="!auditLogs.length" class="muted" style="padding:12px 0">没有符合条件的日志</div>
        <table v-else>
          <thead><tr><th>时间</th><th>用户</th><th>动作</th><th>对象</th><th>详情</th><th>IP</th></tr></thead>
          <tbody>
            <tr v-for="l in auditLogs" :key="l.id">
              <td class="muted">{{ fmtTime(l.created_at) }}</td>
              <td>{{ l.user_id ?? '—' }}</td>
              <td><span :class="['label', actionClass(l.action)]">{{ l.action }}</span></td>
              <td>{{ l.target_type ? (l.target_type + ' #' + (l.target_id || '')) : '—' }}</td>
              <td class="detail-cell" :title="l.detail">{{ l.detail || '—' }}</td>
              <td class="mono muted">{{ l.ip || '—' }}</td>
            </tr>
          </tbody>
        </table>
        <div class="pager" v-if="auditPages > 1">
          <button class="btn sm" :disabled="auditQ.page <= 1" @click="auditQ.page--; loadAudit()">上一页</button>
          <span class="muted">{{ auditQ.page }} / {{ auditPages }}</span>
          <button class="btn sm" :disabled="auditQ.page >= auditPages" @click="auditQ.page++; loadAudit()">下一页</button>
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
      tab: 'stats',
      stats: {},
      users: [], usersTotal: 0, resetResult: '',
      raw: '', creating: false, created: [],
      whitelist: [], wl: { targetType: 'user', targetId: null, reason: '' },
      auditLogs: [], auditTotal: 0,
      auditQ: { action: '', userId: null, page: 1, pageSize: 20 },
      govId: '', govMsg: '',
      actionTypes: ['login', 'login_fail', 'logout', 'upload', 'download', 'approve', 'reject',
        'rate', 'scan_warn', 'whitelist_add', 'whitelist_remove', 'password_reset',
        'user_enabled', 'user_disabled', 'skill_offline', 'skill_restore']
    }
  },
  computed: {
    auditPages() { return Math.ceil(this.auditTotal / this.auditQ.pageSize) }
  },
  async mounted() {
    try {
      const { data } = await api.stats()
      this.stats = data
    } catch { }
  },
  methods: {
    async loadUsers() {
      try {
        const { data } = await api.users(1, 200)
        this.users = data.items
        this.usersTotal = data.total
      } catch { }
    },
    async create() {
      const lines = this.raw.split('\n').map(s => s.trim()).filter(Boolean)
      if (!lines.length) return alert('请输入账号数据')
      const accounts = lines.map(l => {
        const [username, displayName, role, departmentId, managerId] = l.split(',').map(s => s.trim())
        return { username, displayName, role: role || 'employee',
                 departmentId: departmentId || null, managerId: managerId || null }
      })
      this.creating = true
      try {
        const { data } = await api.batchCreate(accounts)
        this.created = data
        this.loadUsers()
      } catch (e) {
        alert(e.response?.data?.message || '创建失败')
      } finally { this.creating = false }
    },
    async toggle(u) {
      try {
        await api.setActive(u.id, !u.active)
        this.loadUsers()
      } catch (e) { alert(e.response?.data?.message || '操作失败') }
    },
    async reset(u) {
      try {
        const { data } = await api.resetPassword(u.id)
        this.resetResult = u.username + ' → ' + data.initialPassword
      } catch (e) { alert(e.response?.data?.message || '重置失败') }
    },
    async loadWhitelist() {
      try {
        const { data } = await api.whitelist()
        this.whitelist = data
      } catch { }
    },
    async addWl() {
      if (!this.wl.targetId) return alert('请输入目标 ID')
      try {
        await api.whitelistAdd(this.wl.targetType, this.wl.targetId, this.wl.reason)
        this.wl = { targetType: 'user', targetId: null, reason: '' }
        this.loadWhitelist()
      } catch (e) { alert(e.response?.data?.message || '添加失败') }
    },
    async removeWl(w) {
      if (!confirm(`确认移除 ${w.target_name || w.target_id} 的免审白名单？`)) return
      try {
        await api.whitelistRemove(w.target_type, w.target_id)
        this.loadWhitelist()
      } catch (e) { alert(e.response?.data?.message || '移除失败') }
    },
    async loadAudit() {
      try {
        const params = {
          page: this.auditQ.page, pageSize: this.auditQ.pageSize,
          actType: this.auditQ.action || undefined,
          userId: this.auditQ.userId || undefined
        }
        const { data } = await api.audit(params)
        this.auditLogs = data.items
        this.auditTotal = data.total
      } catch { }
    },
    async gov(targetStatus) {
      if (!this.govId) return alert('请输入技能 ID')
      this.govMsg = ''
      try {
        if (targetStatus === 'offline') await api.offlineSkill(this.govId)
        else await api.restoreSkill(this.govId)
        this.govMsg = '操作成功（已记入审计日志）'
      } catch (e) {
        alert(e.response?.data?.message || '操作失败')
      }
    },
    roleText(r) { return { admin: '管理员', reviewer: '审核员', employee: '成员' }[r] || r },
    roleClass(r) { return { admin: 'done', reviewer: 'accent', employee: 'neutral' }[r] || 'neutral' },
    actionClass(a) {
      if (['approve', 'login'].includes(a)) return 'open'
      if (['reject', 'login_fail', 'skill_offline'].includes(a)) return 'closed'
      if (['upload', 'whitelist_add'].includes(a)) return 'pending'
      return 'neutral'
    },
    fmtTime(t) { return t ? new Date(t).toLocaleString('zh-CN', { hour12: false }) : '—' }
  }
}
</script>

<style scoped>
.stat-grid {
  display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: 16px; margin-bottom: 16px;
}
.stat-card { padding: 16px; }
.stat-label { font-size: 12px; color: var(--fg-muted); font-weight: 600; }
.stat-value { font-size: 28px; font-weight: 700; margin: 4px 0; }
.gov-row { display: flex; gap: 8px; align-items: center; }
.gov-input { width: 120px; }
.mono { font-family: ui-monospace, Consolas, monospace; }
.mono-input { font-family: ui-monospace, Consolas, monospace; }
.wl-form { display: flex; gap: 8px; }
.wl-type { width: 100px; flex-shrink: 0; }
.wl-id { width: 100px; flex-shrink: 0; }
.wl-reason { flex: 1; }
.audit-filters { display: flex; gap: 8px; margin-bottom: 12px; }
.af-action { width: 160px; }
.af-user { width: 120px; }
.detail-cell {
  max-width: 320px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap;
}
.pager { display: flex; gap: 12px; justify-content: center; align-items: center; margin-top: 14px; }
</style>
