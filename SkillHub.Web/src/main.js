import { createApp } from 'vue'
import { createRouter, createWebHistory } from 'vue-router'
import App from './App.vue'

const routes = [
  { path: '/login', component: () => import('./views/Login.vue') },
  { path: '/change-password', component: () => import('./views/ChangePassword.vue') },
  { path: '/', component: () => import('./views/SkillList.vue') },
  { path: '/skill/:id', component: () => import('./views/SkillDetail.vue') },
  { path: '/upload', component: () => import('./views/Upload.vue') },
  { path: '/review', component: () => import('./views/ReviewTasks.vue') },
  { path: '/mine', component: () => import('./views/MySkills.vue') },
  { path: '/favorites', component: () => import('./views/Favorites.vue') },
  { path: '/notifications', component: () => import('./views/Notifications.vue') },
  { path: '/dashboard', component: () => import('./views/Dashboard.vue') },
  { path: '/admin', component: () => import('./views/Admin.vue') }
]

const router = createRouter({
  history: createWebHistory(),
  routes
})

// 路由守卫：未登录跳登录页
router.beforeEach((to) => {
  if (to.path !== '/login' && !document.cookie.includes('skh_at')) {
    // Cookie 无法读 HttpOnly skh_at，改用内存标记 + /api/auth/me 校验（简化：localStorage 只存"已登录"标记）
    if (!sessionStorage.getItem('authed')) return '/login'
  }
})

createApp(App).use(router).mount('#app')
