import axios from 'axios'

// 同域部署：/api 前缀；跨域时改 baseURL
const api = axios.create({ baseURL: '/api', withCredentials: true })

// 401 统一处理：先尝试静默刷新 access token，失败再跳登录
let refreshing = null
api.interceptors.response.use(
  r => r,
  async err => {
    if (err.response && err.response.status === 401) {
      const isLogin = err.config && err.config.url && err.config.url.includes('/auth/login')
      const isRefresh = err.config && err.config.url && err.config.url.includes('/auth/refresh')
      if (!isLogin && !isRefresh && err.config && !err.config._retried) {
        // 静默刷新（refresh token 轮换），成功后重放原请求；仅重放一次防死循环
        try {
          refreshing = refreshing || api.post('/auth/refresh')
          await refreshing
          refreshing = null
          err.config._retried = true
          return api.request(err.config)
        } catch {
          refreshing = null
        }
      }
      sessionStorage.removeItem('authed')
      if (location.pathname !== '/login') location.href = '/login'
    }
    return Promise.reject(err)
  }
)

export default {
  login: (username, password) => api.post('/auth/login', { username, password }),
  me: () => api.get('/auth/me'),
  logout: () => api.post('/auth/logout'),
  changePassword: (oldPassword, newPassword) =>
    api.post('/auth/change-password', { oldPassword, newPassword }),
  list: (params) => api.get('/skills/list', { params }),
  categories: () => api.get('/skills/categories'),
  stats: () => api.get('/skills/stats'),
  trending: (kind, top) => api.get('/skills/trending', { params: { kind, top } }),
  detail: (id) => api.get(`/skills/detail?id=${id}`),
  reviews: (skillId) => api.get(`/skills/reviews?skillId=${skillId}`),
  rate: (skillId, rating, comment) => api.post(`/skills/rate?skillId=${skillId}&rating=${rating}&comment=${encodeURIComponent(comment || '')}`),
  upload: (form) =>
    api.post('/skills/upload', form, {
      headers: { 'Content-Type': 'multipart/form-data' }
    }),
  downloadUrl: (id, versionId) => `/api/skills/download?id=${id}&versionId=${versionId}`,
  // ===== v1.2：收藏 / 标签 / 相关推荐 / 通知 =====
  favorite: (skillId) => api.post(`/skills/favorite?skillId=${skillId}`),
  tagCloud: (top) => api.get('/skills/tagcloud', { params: { top } }),
  related: (skillId, top) => api.get(`/skills/related?skillId=${skillId}&top=${top || 5}`),
  setTags: (skillId, tags) => api.post(`/skills/settags?skillId=${skillId}`, tags),
  notifications: (limit) => api.get('/notifications/list', { params: { limit } }),
  unread: () => api.get('/notifications/unread'),
  readNotifications: (id) => api.post(`/notifications/read${id ? `?id=${id}` : ''}`),
  reviewTasks: () => api.get('/review/tasks'),
  approve: (id, reason) => api.post(`/review/approve?id=${id}&reason=${encodeURIComponent(reason || '')}`),
  reject: (id, reason) => api.post(`/review/reject?id=${id}&reason=${encodeURIComponent(reason)}`),
  batchCreate: (accounts) => api.post('/admin/batchcreate', accounts),
  users: (page, pageSize) => api.get(`/admin/users?page=${page}&pageSize=${pageSize}`),
  resetPassword: (id) => api.post(`/admin/resetpassword?id=${id}`),
  setActive: (id, active) => api.post(`/admin/setactive?id=${id}&active=${active}`),
  audit: (params) => api.get('/admin/audit', { params }),
  whitelist: () => api.get('/admin/whitelist'),
  whitelistAdd: (targetType, targetId, reason) => api.post(`/admin/whitelistadd?targetType=${targetType}&targetId=${targetId}&reason=${encodeURIComponent(reason || '')}`),
  whitelistRemove: (targetType, targetId) => api.post(`/admin/whitelistremove?targetType=${targetType}&targetId=${targetId}`),
  offlineSkill: (id) => api.post(`/admin/offlineskill?id=${id}`),
  restoreSkill: (id) => api.post(`/admin/restoreskill?id=${id}`),
  health: () => api.get('/health/check')
}
