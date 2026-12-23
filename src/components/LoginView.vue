<script setup>
import { ref } from 'vue'
import {
  FileSpreadsheet,
  Lock,
  Mail,
  ShieldCheck,
  AlertCircle,
  Loader2,
  Eye,
  EyeOff,
} from 'lucide-vue-next'
import { api } from '../utils/api'

const emit = defineEmits(['authenticated'])

const email = ref('')
const password = ref('')
const rememberMe = ref(true)
const showPassword = ref(false)
const loading = ref(false)
const errorMsg = ref('')

const demoAccounts = [
  { role: 'Admin', email: 'admin@nebimpanel.local', pass: 'Admin123!', desc: 'Tam yetki + Kullanıcı & Audit' },
  { role: 'Manager', email: 'yonetici@nebimpanel.local', pass: 'Manager123!', desc: 'Haftalık Excel yükleme' },
  { role: 'Viewer', email: 'izleyici@nebimpanel.local', pass: 'Viewer123!', desc: 'Salt okunur rapor görüntüleme' },
]

function fillDemo(acc) {
  email.value = acc.email
  password.value = acc.pass
  errorMsg.value = ''
}

async function handleSubmit() {
  errorMsg.value = ''
  loading.value = true
  try {
    const user = await api.login(email.value, password.value, rememberMe.value)
    emit('authenticated', user)
  } catch (err) {
    errorMsg.value = err?.message || 'Giriş yapılamadı.'
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <div class="flex min-h-screen items-center justify-center bg-[#F6F7FB] p-4 dark:bg-[#0B0F19]">
    <div
      class="grid w-full max-w-4xl overflow-hidden rounded-3xl border border-slate-200/80 bg-white shadow-2xl shadow-slate-900/5 md:grid-cols-5 dark:border-slate-800 dark:bg-slate-900"
    >
      <!-- Sol Tanıtım & Güvenlik Paneli -->
      <div
        class="relative flex flex-col justify-between bg-gradient-to-br from-indigo-600 via-indigo-700 to-teal-600 p-8 text-white md:col-span-2"
      >
        <div>
          <div class="flex items-center gap-3">
            <div class="flex h-11 w-11 items-center justify-center rounded-2xl bg-white/15 backdrop-blur">
              <FileSpreadsheet class="h-6 w-6" />
            </div>
            <div>
              <h1 class="font-display text-lg font-extrabold tracking-tight">Nebim V3 Analytics</h1>
              <p class="text-[11px] font-medium text-indigo-100">ASP.NET Core MVC · SQL Server</p>
            </div>
          </div>

          <h2 class="mt-8 font-display text-2xl font-bold leading-snug">
            Haftalık satış ve envanter verileriniz tek, güvenli panelde.
          </h2>
          <p class="mt-3 text-xs leading-relaxed text-indigo-100/90">
            Rol bazlı yetkilendirme, şubeye özel veri erişim kısıtı, şifreli oturum yönetimi ve SQL Server arşivleme ile Nebim V3 raporlarınızı güvenle yönetin.
          </p>
        </div>

        <div class="mt-8 space-y-2.5 rounded-2xl bg-white/10 p-4 text-[11px] backdrop-blur">
          <div class="flex items-center gap-2 font-semibold">
            <ShieldCheck class="h-4 w-4 text-emerald-300" />
            <span>Güvenlik Katmanı Aktif</span>
          </div>
          <ul class="space-y-1 text-indigo-100/90">
            <li>• HttpOnly + SameSite oturum çerezi</li>
            <li>• Anti-Forgery (CSRF) &amp; Rate Limiting</li>
            <li>• 5 hatalı denemede otomatik hesap kilidi</li>
            <li>• Tüm işlemler SQL AuditLog'a kaydedilir</li>
          </ul>
        </div>
      </div>

      <!-- Sağ Giriş Formu -->
      <div class="flex flex-col justify-center p-8 md:col-span-3 sm:p-10">
        <div>
          <h2 class="font-display text-2xl font-extrabold text-slate-900 dark:text-white">
            Giriş Yap
          </h2>
          <p class="mt-1 text-xs text-slate-500 dark:text-slate-400">
            Devam etmek için kurumsal hesabınızla oturum açın.
          </p>
        </div>

        <form @submit.prevent="handleSubmit" class="mt-6 space-y-4">
          <div>
            <label class="mb-1.5 block text-xs font-semibold text-slate-700 dark:text-slate-300">
              E-posta Adresi
            </label>
            <div class="relative">
              <Mail class="pointer-events-none absolute left-3.5 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
              <input
                v-model="email"
                type="email"
                required
                autocomplete="username"
                placeholder="ornek@nebimpanel.local"
                class="w-full rounded-xl border border-slate-200 bg-slate-50 py-2.5 pl-10 pr-4 text-sm text-slate-900 placeholder:text-slate-400 focus:border-indigo-500 focus:bg-white focus:outline-none focus:ring-2 focus:ring-indigo-500/20 dark:border-slate-700 dark:bg-slate-800 dark:text-white"
              />
            </div>
          </div>

          <div>
            <label class="mb-1.5 block text-xs font-semibold text-slate-700 dark:text-slate-300">
              Şifre
            </label>
            <div class="relative">
              <Lock class="pointer-events-none absolute left-3.5 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
              <input
                v-model="password"
                :type="showPassword ? 'text' : 'password'"
                required
                autocomplete="current-password"
                placeholder="••••••••"
                class="w-full rounded-xl border border-slate-200 bg-slate-50 py-2.5 pl-10 pr-10 text-sm text-slate-900 placeholder:text-slate-400 focus:border-indigo-500 focus:bg-white focus:outline-none focus:ring-2 focus:ring-indigo-500/20 dark:border-slate-700 dark:bg-slate-800 dark:text-white"
              />
              <button
                type="button"
                @click="showPassword = !showPassword"
                class="absolute right-3 top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-600 dark:hover:text-slate-200"
              >
                <EyeOff v-if="showPassword" class="h-4 w-4" />
                <Eye v-else class="h-4 w-4" />
              </button>
            </div>
          </div>

          <label class="flex items-center gap-2 text-xs text-slate-600 dark:text-slate-400">
            <input
              v-model="rememberMe"
              type="checkbox"
              class="h-4 w-4 rounded border-slate-300 text-indigo-600 focus:ring-indigo-500"
            />
            Oturumumu açık tut (8 saat)
          </label>

          <div
            v-if="errorMsg"
            class="flex items-start gap-2 rounded-xl border border-rose-200 bg-rose-50 p-3 text-xs font-medium text-rose-700 dark:border-rose-500/30 dark:bg-rose-500/10 dark:text-rose-300"
          >
            <AlertCircle class="mt-0.5 h-4 w-4 shrink-0" />
            <span>{{ errorMsg }}</span>
          </div>

          <button
            type="submit"
            :disabled="loading"
            class="flex w-full items-center justify-center gap-2 rounded-xl bg-indigo-600 py-3 text-sm font-bold text-white shadow-md shadow-indigo-500/25 transition hover:bg-indigo-700 disabled:opacity-60"
          >
            <Loader2 v-if="loading" class="h-4 w-4 animate-spin" />
            <span>{{ loading ? 'Doğrulanıyor…' : 'Güvenli Giriş Yap' }}</span>
          </button>
        </form>

        <!-- Geliştirme Örnek Hesapları -->
        <div class="mt-6 border-t border-slate-100 pt-5 dark:border-slate-800">
          <p class="mb-2.5 text-[11px] font-bold uppercase tracking-wider text-slate-400">
            Hızlı Test Hesapları (Geliştirme Ortamı)
          </p>
          <div class="grid grid-cols-1 gap-2 sm:grid-cols-3">
            <button
              v-for="acc in demoAccounts"
              :key="acc.email"
              type="button"
              @click="fillDemo(acc)"
              class="rounded-xl border border-slate-200 bg-slate-50/70 p-2.5 text-left transition hover:border-indigo-300 hover:bg-indigo-50/50 dark:border-slate-700 dark:bg-slate-800/50 dark:hover:border-indigo-500/40"
            >
              <span class="block text-xs font-bold text-slate-800 dark:text-white">{{ acc.role }}</span>
              <span class="block truncate text-[10px] text-slate-500 dark:text-slate-400">{{ acc.desc }}</span>
            </button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
