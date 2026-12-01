<template>
  <div class="container narrow">
    <div class="card upload-card">
      <h1 class="page-title">
        <svg viewBox="0 0 16 16" width="20" height="20" aria-hidden="true" style="color: var(--fg-muted)"><path fill="currentColor" d="M2.75 14A1.75 1.75 0 0 1 1 12.25v-2.5a.75.75 0 0 1 1.5 0v2.5c0 .138.112.25.25.25h10.5a.25.25 0 0 0 .25-.25v-2.5a.75.75 0 0 1 1.5 0v2.5A1.75 1.75 0 0 1 13.25 14Zm4.47-4.72a.749.749 0 0 0 1.06 0l3.75-3.75a.749.749 0 1 0-1.06-1.06L8.75 7.19V1.75a.75.75 0 0 0-1.5 0v5.44L4.53 4.47a.749.749 0 1 0-1.06 1.06Z"/></svg>
        上传技能
      </h1>
      <p class="muted" style="margin-bottom:16px">
        打包为 zip（含 SKILL.md），单包 ≤ 50MB；同名 Skill 自动作为新版本追加
      </p>

      <!-- 拖拽上传区 -->
      <div
        :class="['dropzone', { dragging, hasfile: !!file }]"
        @click="pick"
        @dragover.prevent="dragging = true"
        @dragleave.prevent="dragging = false"
        @drop.prevent="onDrop"
      >
        <input type="file" accept=".zip" ref="fileInput" @change="onFile" style="display:none" />
        <template v-if="!file">
          <svg viewBox="0 0 16 16" width="36" height="36" style="color: var(--fg-subtle)" aria-hidden="true">
            <path fill="currentColor" d="M3.5 6.5a3.5 3.5 0 0 1 6.95-.64A3 3 0 0 1 13.5 9a3 3 0 0 1-3 3H4a3.5 3.5 0 0 1-.5-6.96V6.5Zm5.5-2a2 2 0 0 0-2 2c0 .11.03.22.05.33l.13.67H6.5l1.06 1.06L8.63 7.5H7.7a2 2 0 1 1 1.3-3Z"/>
          </svg>
          <p class="dz-text">拖拽 zip 到此处，或<b>点击选择文件</b></p>
        </template>
        <template v-else>
          <div class="file-chip">
            <svg viewBox="0 0 16 16" width="16" height="16" aria-hidden="true"><path fill="currentColor" d="M2 2.5A2.5 2.5 0 0 1 4.5 0h8.75a.75.75 0 0 1 .75.75v12.5a.75.75 0 0 1-.75.75h-2.5a.75.75 0 0 1 0-1.5h1.75v-2h-8a1 1 0 0 0-.714 1.7.75.75 0 1 1-1.072 1.05A2.495 2.495 0 0 1 2 11.5Z"/></svg>
            {{ file.name }}
            <span class="muted">{{ fmtSize(file.size) }}</span>
            <button class="dz-remove" @click.stop="clearFile" title="移除">×</button>
          </div>
        </template>
      </div>

      <div class="form-group">
        <label>可见范围</label>
        <select v-model="visibility">
          <option value="public">🌐 全员可见</option>
          <option value="department">🏢 本部门可见</option>
          <option value="private">🔒 仅自己可见</option>
        </select>
        <p class="form-hint">部门可见范围外的用户将无法搜索和下载该技能</p>
      </div>

      <div class="form-group">
        <label>更新日志 <span class="muted">（可选）</span></label>
        <textarea v-model="changelog" rows="3" placeholder="本次更新内容..."></textarea>
      </div>

      <div v-if="scanTip" class="scan-tip">{{ scanTip }}</div>

      <button class="btn primary" :disabled="!file || uploading" @click="doUpload">
        {{ uploading ? '上传中...' : '上传' }}
      </button>
    </div>
  </div>
</template>

<script>
import api from '../api'

export default {
  data() {
    return { file: null, visibility: 'public', changelog: '', uploading: false, scanTip: '', dragging: false }
  },
  methods: {
    pick() { this.$refs.fileInput.click() },
    onFile(e) { this.file = e.target.files[0] || null },
    onDrop(e) {
      this.dragging = false
      const f = e.dataTransfer.files[0]
      if (f && f.name.endsWith('.zip')) this.file = f
      else if (f) alert('仅支持 .zip 文件')
    },
    clearFile() { this.file = null; this.$refs.fileInput.value = '' },
    fmtSize(n) { return n > 1048576 ? (n / 1048576).toFixed(1) + ' MB' : (n / 1024).toFixed(0) + ' KB' },
    async doUpload() {
      this.uploading = true
      this.scanTip = '上传中（服务端执行安全扫描：路径穿越 / zip 炸弹 / 敏感信息）...'
      try {
        const form = new FormData()
        form.append('file', this.file)
        form.append('visibility', this.visibility)
        form.append('changelog', this.changelog)
        const { data } = await api.upload(form)
        const msg = data.status === 'approved'
          ? '上传成功，已自动上架（免审白名单）'
          : '上传成功，等待审核（' + (data.reviewMode === 'manager' ? '直属上级审核' : '平台审核') + '）'
        alert(msg)
        this.$router.push('/skill/' + data.skillId)
      } catch (e) {
        alert(e.response?.data?.message || '上传失败')
      } finally {
        this.uploading = false
        this.scanTip = ''
      }
    }
  }
}
</script>

<style scoped>
.narrow { max-width: 680px; }
.upload-card { padding: 24px; }
.dropzone {
  border: 1.5px dashed var(--border-default); border-radius: var(--radius-lg);
  padding: 36px 20px; text-align: center; cursor: pointer;
  transition: border-color .15s, background .15s; margin-bottom: 8px;
}
.dropzone:hover, .dropzone.dragging {
  border-color: var(--accent-emphasis); background: var(--neutral-subtle);
}
.dropzone.hasfile { border-style: solid; border-color: var(--success-emphasis); background: var(--success-subtle); }
.dz-text { color: var(--fg-muted); font-size: 14px; margin-top: 10px; }
.dz-text b { color: var(--accent-emphasis); }
.file-chip {
  display: inline-flex; align-items: center; gap: 8px;
  background: var(--canvas); border: 1px solid var(--border-default);
  padding: 8px 14px; border-radius: var(--radius); font-size: 14px;
}
.dz-remove {
  background: none; border: none; font-size: 16px; cursor: pointer;
  color: var(--fg-muted); line-height: 1; padding: 0 2px;
}
.dz-remove:hover { color: var(--danger-emphasis); }
.scan-tip {
  background: var(--attention-subtle); color: var(--attention-emphasis);
  padding: 10px 14px; border-radius: var(--radius); font-size: 13px; margin-bottom: 12px;
}
</style>
