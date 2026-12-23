<script setup>
import { ref, onMounted } from 'vue'
import {
  Users,
  ShieldAlert,
  UserPlus,
  KeyRound,
  Trash2,
  CheckCircle2,
  XCircle,
  Lock,
  Loader2,
  RefreshCw,
} from 'lucide-vue-next'
import { api } from '../utils/api'

const props = defineProps({
  currentUserId: { type: String, default: '' },
})

const tab = ref('users') // 'users' | 'audit'
const users = ref([])
const logs = ref([])
const loading = ref(false)
const feedback = ref({ type: '', text: '' })

const showCreate = ref(false)
const newUser = ref({
  fullName: '',
  email: '',
  password: '',
  role: 'Viewer',
  allowedStoreCode: '',
})

const resetTarget = ref(null)
const resetPasswordVal = ref('')

const roleLabels = {
  Admin: { label: 'Admin', cls: 'bg-rose-100 text-rose-700 dark:bg-rose-500/20 dark:text-rose-300' },
  Manager: { label: 'Manager', cls: 'bg-indigo-100 text-indigo-700 dark:bg-indigo-500/20 dark:text-indigo-300' },
  Viewer: { label: 'Viewer', cls: 'bg-slate-100 text-slate-700 dark:bg-slate-700 dark:text-slate-200' },
}

async function loadAll() {
  loading.value = true
  try {
    const [u, l] = await Promise.all([api.listUsers(), api.getAuditLogs(150)])
    users.value = u
    logs.value = l
  } catch (err) {
    showMessage('error', err?.message || 'Veriler alınamadı.')
  } finally {
    loading.value = false
  }
}

function showMessage(type, text) {
  feedback.value = { type, text }
  setTimeout(() => {
    if (feedback.value.text === text) feedback.value = { type: '', text: '' }
  }, 5000)
}

async function createUser() {
  try {
    await api.createUser({
      ...newUser.value,
      allowedStoreCode: newUser.value.allowedStoreCode || null,
    })
    showMessage('success', 'Yeni kullanıcı SQL Server\'a eklendi.')
    showCreate.value = false
    newUser.value = { fullName: '', email: '', password: '', role: 'Viewer', allowedStoreCode: '' }
    await loadAll()
  } catch (err) {
    showMessage('error', err?.message || 'Kullanıcı oluşturulamadı.')
  }
}

async function updateRole(u, role) {
  try {
    await api.updateUser(u.id, {
      fullName: u.fullName,
      role,
      isActive: u.isActive,
      allowedStoreCode: u.allowedStoreCode || null,
    })
    showMessage('success', `${u.email} rolü ${role} olarak güncellendi.`)
    await loadAll()
  } catch (err) {
    showMessage('error', err?.message || 'Rol güncellenemedi.')
  }
}

async function updateStoreScope(u, code) {
  try {
    await api.updateUser(u.id, {
      fullName: u.fullName,
      role: u.role,
      isActive: u.isActive,
      allowedStoreCode: code || null,
    })
    showMessage('success', `${u.email} şube yetkisi güncellendi.`)
    await loadAll()
  } catch (err) {
    showMessage('error', err?.message || 'Şube yetkisi güncellenemedi.')
  }
}

async function toggleActive(u) {
  try {
    await api.updateUser(u.id, {
      fullName: u.fullName,
      role: u.role,
      isActive: !u.isActive,
      allowedStoreCode: u.allowedStoreCode || null,
    })
    showMessage('success', `${u.email} hesabı ${!u.isActive ? 'aktif' : 'pasif'} yapıldı.`)
    await loadAll()
  } catch (err) {
    showMessage('error', err?.message || 'Durum değiştirilemedi.')
  }
}

async function submitResetPassword() {
  if (!resetTarget.value) return
  try {
    await api.resetUserPassword(resetTarget.value.id, resetPasswordVal.value)
    showMessage('success', `${resetTarget.value.email} şifresi sıfırlandı.`)
    resetTarget.value = null
    resetPasswordVal.value = ''
    await loadAll()
  } catch (err) {
    showMessage('error', err?.message || 'Şifre sıfırlanamadı.')
  }
}

async function removeUser(u) {
  if (!confirm(`${u.email} kullanıcısını kalıcı olarak silmek istiyor musunuz?`)) return
  try {
    await api.deleteUser(u.id)
    showMessage('success', `${u.email} silindi.`)
    await loadAll()
  } catch (err) {
    showMessage('error', err?.message || 'Kullanıcı silinemedi.')
  }
}

function fmtDate(val) {
  if (!val) return '—'
  return new Date(val).toLocaleString('tr-TR')
}

onMounted(loadAll)
</script>

<template>
  <div class="space-y-4">
    <!-- Üst Sekmeler -->
    <div
      class="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-slate-200/80 bg-white p-4 dark:border-slate-800 dark:bg-slate-900/90"
    >
      <div class="flex flex-wrap gap-2">
        <button
          @click="tab = 'users'"
          :class="[
            'inline-flex items-center gap-2 rounded-xl border px-3.5 py-2 text-xs font-semibold transition',
            tab === 'users'
              ? 'border-indigo-600 bg-indigo-600 text-white'
              : 'border-slate-200 bg-slate-50 text-slate-700 hover:bg-slate-100 dark:border-slate-700 dark:bg-slate-800 dark:text-slate-200',
          ]"
        >
          <Users class="h-4 w-4" />
          Kullanıcılar &amp; Roller ({{ users.length }})
        </button>
        <button
          @click="tab = 'audit'"
          :class="[
            'inline-flex items-center gap-2 rounded-xl border px-3.5 py-2 text-xs font-semibold transition',
            tab === 'audit'
              ? 'border-indigo-600 bg-indigo-600 text-white'
              : 'border-slate-200 bg-slate-50 text-slate-700 hover:bg-slate-100 dark:border-slate-700 dark:bg-slate-800 dark:text-slate-200',
          ]"
        >
          <ShieldAlert class="h-4 w-4" />
          Güvenlik Denetim Günlüğü ({{ logs.length }})
        </button>
      </div>

      <div class="flex items-center gap-2">
        <button
          @click="loadAll"
          class="inline-flex items-center gap-1.5 rounded-xl border border-slate-200 px-3 py-2 text-xs font-semibold text-slate-600 hover:bg-slate-50 dark:border-slate-700 dark:text-slate-300 dark:hover:bg-slate-800"
        >
          <RefreshCw class="h-3.5 w-3.5" :class="loading ? 'animate-spin' : ''" />
          Yenile
        </button>
        <button
          v-if="tab === 'users'"
          @click="showCreate = !showCreate"
          class="inline-flex items-center gap-1.5 rounded-xl bg-indigo-600 px-3.5 py-2 text-xs font-semibold text-white hover:bg-indigo-700"
        >
          <UserPlus class="h-3.5 w-3.5" />
          Yeni Kullanıcı
        </button>
      </div>
    </div>

    <!-- Bildirim -->
    <div
      v-if="feedback.text"
      :class="[
        'rounded-xl border px-4 py-2.5 text-xs font-semibold',
        feedback.type === 'success'
          ? 'border-emerald-200 bg-emerald-50 text-emerald-700 dark:border-emerald-500/30 dark:bg-emerald-500/10 dark:text-emerald-300'
          : 'border-rose-200 bg-rose-50 text-rose-700 dark:border-rose-500/30 dark:bg-rose-500/10 dark:text-rose-300',
      ]"
    >
      {{ feedback.text }}
    </div>

    <!-- Yeni Kullanıcı Formu -->
    <form
      v-if="showCreate && tab === 'users'"
      @submit.prevent="createUser"
      class="grid grid-cols-1 gap-3 rounded-2xl border border-indigo-200 bg-indigo-50/40 p-5 sm:grid-cols-2 lg:grid-cols-5 dark:border-indigo-500/30 dark:bg-indigo-500/10"
    >
      <input
        v-model="newUser.fullName"
        required
        placeholder="Ad Soyad"
        class="rounded-xl border border-slate-200 bg-white px-3 py-2 text-xs dark:border-slate-700 dark:bg-slate-800 dark:text-white"
      />
      <input
        v-model="newUser.email"
        type="email"
        required
        placeholder="E-posta adresi"
        class="rounded-xl border border-slate-200 bg-white px-3 py-2 text-xs dark:border-slate-700 dark:bg-slate-800 dark:text-white"
      />
      <input
        v-model="newUser.password"
        type="password"
        required
        minlength="8"
        placeholder="Şifre (min 8, A-z, 0-9, !)"
        class="rounded-xl border border-slate-200 bg-white px-3 py-2 text-xs dark:border-slate-700 dark:bg-slate-800 dark:text-white"
      />
      <select
        v-model="newUser.role"
        class="rounded-xl border border-slate-200 bg-white px-3 py-2 text-xs font-semibold dark:border-slate-700 dark:bg-slate-800 dark:text-white"
      >
        <option value="Viewer">Viewer (Salt Okunur)</option>
        <option value="Manager">Manager (Excel Yükleme)</option>
        <option value="Admin">Admin (Tam Yetki)</option>
      </select>
      <div class="flex gap-2">
        <select
          v-model="newUser.allowedStoreCode"
          class="flex-1 rounded-xl border border-slate-200 bg-white px-2 py-2 text-xs dark:border-slate-700 dark:bg-slate-800 dark:text-white"
        >
          <option value="">Tüm Şubeler</option>
          <option value="3401">Sadece Ümraniye</option>
          <option value="3402">Sadece Avcılar</option>
        </select>
        <button
          type="submit"
          class="rounded-xl bg-emerald-600 px-4 py-2 text-xs font-bold text-white hover:bg-emerald-700"
        >
          Ekle
        </button>
      </div>
    </form>

    <!-- Kullanıcılar Tablosu -->
    <div
      v-if="tab === 'users'"
      class="overflow-hidden rounded-2xl border border-slate-200/80 bg-white dark:border-slate-800 dark:bg-slate-900/90"
    >
      <div v-if="loading && users.length === 0" class="flex justify-center py-12 text-slate-400">
        <Loader2 class="h-6 w-6 animate-spin" />
      </div>
      <div v-else class="overflow-x-auto">
        <table class="w-full text-left text-xs">
          <thead class="border-b border-slate-200 bg-slate-50 text-[11px] font-semibold uppercase tracking-wide text-slate-500 dark:border-slate-800 dark:bg-slate-800/60 dark:text-slate-400">
            <tr>
              <th class="px-4 py-3">Kullanıcı</th>
              <th class="px-3 py-3">Rol</th>
              <th class="px-3 py-3">Şube Yetkisi</th>
              <th class="px-3 py-3">Durum</th>
              <th class="px-3 py-3">Son Giriş</th>
              <th class="px-4 py-3 text-right">İşlemler</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 dark:divide-slate-800">
            <tr v-for="u in users" :key="u.id" class="hover:bg-slate-50/70 dark:hover:bg-slate-800/40">
              <td class="px-4 py-3">
                <p class="font-semibold text-slate-900 dark:text-white">
                  {{ u.fullName }}
                  <span v-if="u.id === currentUserId" class="ml-1 rounded bg-indigo-100 px-1.5 py-0.5 text-[10px] text-indigo-700 dark:bg-indigo-500/20 dark:text-indigo-300">Siz</span>
                </p>
                <p class="text-[11px] text-slate-400">{{ u.email }}</p>
              </td>
              <td class="px-3 py-3">
                <select
                  :value="u.role"
                  :disabled="u.id === currentUserId"
                  @change="updateRole(u, $event.target.value)"
                  class="rounded-lg border border-slate-200 bg-white px-2 py-1 text-xs font-semibold disabled:opacity-50 dark:border-slate-700 dark:bg-slate-800 dark:text-white"
                >
                  <option value="Admin">Admin</option>
                  <option value="Manager">Manager</option>
                  <option value="Viewer">Viewer</option>
                </select>
              </td>
              <td class="px-3 py-3">
                <select
                  :value="u.allowedStoreCode || ''"
                  @change="updateStoreScope(u, $event.target.value)"
                  class="rounded-lg border border-slate-200 bg-white px-2 py-1 text-xs dark:border-slate-700 dark:bg-slate-800 dark:text-white"
                >
                  <option value="">Tüm Şubeler</option>
                  <option value="3401">Ümraniye (3401)</option>
                  <option value="3402">Avcılar (3402)</option>
                </select>
              </td>
              <td class="px-3 py-3">
                <span
                  v-if="u.isLockedOut"
                  class="inline-flex items-center gap-1 rounded-full bg-amber-100 px-2 py-0.5 text-[11px] font-semibold text-amber-800 dark:bg-amber-500/20 dark:text-amber-300"
                >
                  <Lock class="h-3 w-3" /> Kilitli
                </span>
                <button
                  v-else
                  :disabled="u.id === currentUserId"
                  @click="toggleActive(u)"
                  class="inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-[11px] font-semibold disabled:cursor-default"
                  :class="u.isActive ? 'bg-emerald-100 text-emerald-700 dark:bg-emerald-500/20 dark:text-emerald-300' : 'bg-rose-100 text-rose-700 dark:bg-rose-500/20 dark:text-rose-300'"
                >
                  <CheckCircle2 v-if="u.isActive" class="h-3 w-3" />
                  <XCircle v-else class="h-3 w-3" />
                  {{ u.isActive ? 'Aktif' : 'Pasif' }}
                </button>
              </td>
              <td class="tabular-nums px-3 py-3 text-slate-500 dark:text-slate-400">
                {{ fmtDate(u.lastLoginAt) }}
              </td>
              <td class="px-4 py-3 text-right">
                <div class="inline-flex items-center gap-1">
                  <button
                    @click="resetTarget = u"
                    title="Şifre Sıfırla"
                    class="rounded-lg p-1.5 text-slate-500 hover:bg-slate-100 hover:text-indigo-600 dark:hover:bg-slate-800"
                  >
                    <KeyRound class="h-4 w-4" />
                  </button>
                  <button
                    v-if="u.id !== currentUserId"
                    @click="removeUser(u)"
                    title="Kullanıcıyı Sil"
                    class="rounded-lg p-1.5 text-slate-500 hover:bg-rose-50 hover:text-rose-600 dark:hover:bg-rose-500/10"
                  >
                    <Trash2 class="h-4 w-4" />
                  </button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>

    <!-- Audit Logs Tablosu -->
    <div
      v-if="tab === 'audit'"
      class="overflow-hidden rounded-2xl border border-slate-200/80 bg-white dark:border-slate-800 dark:bg-slate-900/90"
    >
      <div class="overflow-x-auto">
        <table class="w-full text-left text-xs">
          <thead class="border-b border-slate-200 bg-slate-50 text-[11px] font-semibold uppercase tracking-wide text-slate-500 dark:border-slate-800 dark:bg-slate-800/60 dark:text-slate-400">
            <tr>
              <th class="px-4 py-3">Tarih</th>
              <th class="px-3 py-3">İşlem</th>
              <th class="px-3 py-3">Kullanıcı</th>
              <th class="px-3 py-3">Hedef</th>
              <th class="px-3 py-3">IP</th>
              <th class="px-4 py-3">Detay</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 dark:divide-slate-800">
            <tr v-for="l in logs" :key="l.id" class="hover:bg-slate-50/70 dark:hover:bg-slate-800/40">
              <td class="tabular-nums whitespace-nowrap px-4 py-2.5 text-slate-500 dark:text-slate-400">
                {{ fmtDate(l.createdAt) }}
              </td>
              <td class="whitespace-nowrap px-3 py-2.5">
                <span
                  class="rounded-full px-2 py-0.5 text-[10px] font-bold"
                  :class="l.isSuccess ? 'bg-emerald-100 text-emerald-700 dark:bg-emerald-500/20 dark:text-emerald-300' : 'bg-rose-100 text-rose-700 dark:bg-rose-500/20 dark:text-rose-300'"
                >
                  {{ l.action }}
                </span>
              </td>
              <td class="px-3 py-2.5 font-medium text-slate-800 dark:text-slate-200">{{ l.userEmail }}</td>
              <td class="px-3 py-2.5 text-slate-600 dark:text-slate-300">{{ l.target }}</td>
              <td class="tabular-nums px-3 py-2.5 text-slate-400">{{ l.ipAddress }}</td>
              <td class="px-4 py-2.5 text-slate-500 dark:text-slate-400">{{ l.details || '—' }}</td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>

    <!-- Şifre Sıfırlama Modalı -->
    <div
      v-if="resetTarget"
      class="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-[2px]"
      @click.self="resetTarget = null"
    >
      <form
        @submit.prevent="submitResetPassword"
        class="w-full max-w-sm rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl dark:border-slate-800 dark:bg-slate-900"
      >
        <h3 class="font-display text-base font-bold text-slate-900 dark:text-white">
          Şifre Sıfırla
        </h3>
        <p class="mt-1 text-xs text-slate-500">{{ resetTarget.email }}</p>
        <input
          v-model="resetPasswordVal"
          type="password"
          required
          minlength="8"
          placeholder="Yeni güçlü şifre (min 8 karakter)"
          class="mt-4 w-full rounded-xl border border-slate-200 bg-slate-50 px-3 py-2.5 text-sm dark:border-slate-700 dark:bg-slate-800 dark:text-white"
        />
        <div class="mt-4 flex justify-end gap-2">
          <button
            type="button"
            @click="resetTarget = null"
            class="rounded-xl border border-slate-200 px-3.5 py-2 text-xs font-semibold text-slate-600 dark:border-slate-700 dark:text-slate-300"
          >
            İptal
          </button>
          <button
            type="submit"
            class="rounded-xl bg-indigo-600 px-4 py-2 text-xs font-bold text-white hover:bg-indigo-700"
          >
            Sıfırla
          </button>
        </div>
      </form>
    </div>
  </div>
</template>
