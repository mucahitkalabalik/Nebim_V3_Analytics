<script setup>
import { ref } from 'vue'
import { UploadCloud, FileSpreadsheet, X, CheckCircle2, AlertCircle, Loader2 } from 'lucide-vue-next'
import { api } from '../utils/api'

const props = defineProps({
  open: { type: Boolean, default: false },
  currentFileName: { type: String, default: '7gün.xlsx' },
})

const emit = defineEmits(['close', 'uploaded'])

const isDragging = ref(false)
const loading = ref(false)
const errorMsg = ref('')
const selectedFile = ref(null)
const fileInput = ref(null)

const title = ref('')
const weekStartDate = ref('')
const weekEndDate = ref('')
const notes = ref('')

function pickFile(file) {
  if (!file) return
  errorMsg.value = ''
  if (!/\.xlsx$/i.test(file.name)) {
    errorMsg.value = 'Güvenlik nedeniyle yalnızca .xlsx (OOXML) formatındaki Nebim V3 Excel dosyaları kabul edilir.'
    return
  }
  if (file.size > 10 * 1024 * 1024) {
    errorMsg.value = 'Dosya boyutu maksimum 10 MB olabilir.'
    return
  }
  selectedFile.value = file
  if (!title.value) {
    title.value = file.name.replace(/\.xlsx$/i, '')
  }
}

function onDrop(e) {
  isDragging.value = false
  pickFile(e.dataTransfer?.files?.[0])
}

function onFileChange(e) {
  pickFile(e.target?.files?.[0])
  if (fileInput.value) fileInput.value.value = ''
}

async function submitUpload() {
  if (!selectedFile.value) {
    errorMsg.value = 'Lütfen önce bir .xlsx dosyası seçin.'
    return
  }
  errorMsg.value = ''
  loading.value = true
  try {
    const fd = new FormData()
    fd.append('file', selectedFile.value)
    if (title.value) fd.append('title', title.value)
    if (weekStartDate.value) fd.append('weekStartDate', weekStartDate.value)
    if (weekEndDate.value) fd.append('weekEndDate', weekEndDate.value)
    if (notes.value) fd.append('notes', notes.value)

    const result = await api.uploadReport(fd)
    selectedFile.value = null
    title.value = ''
    weekStartDate.value = ''
    weekEndDate.value = ''
    notes.value = ''
    emit('uploaded', result)
    emit('close')
  } catch (err) {
    errorMsg.value = err?.message || 'Excel dosyası yüklenirken sunucu hatası oluştu.'
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <Transition name="fade">
    <div
      v-if="open"
      class="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-[2px]"
      @click.self="emit('close')"
    >
      <div
        class="w-full max-w-lg rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl dark:border-slate-800 dark:bg-slate-900"
      >
        <div class="flex items-start justify-between">
          <div class="flex items-center gap-3">
            <div class="flex h-10 w-10 items-center justify-center rounded-xl bg-emerald-50 text-emerald-600 dark:bg-emerald-500/15 dark:text-emerald-400">
              <FileSpreadsheet class="h-5 w-5" />
            </div>
            <div>
              <h2 class="font-display text-lg font-bold text-slate-900 dark:text-white">
                Haftalık Excel Yükle (SQL Server)
              </h2>
              <p class="text-xs text-slate-500 dark:text-slate-400">
                ASP.NET Core MVC sunucusu doğrular ve veritabanına arşivler
              </p>
            </div>
          </div>
          <button
            @click="emit('close')"
            class="rounded-xl p-1.5 text-slate-400 hover:bg-slate-100 hover:text-slate-700 dark:hover:bg-slate-800 dark:hover:text-slate-200"
          >
            <X class="h-5 w-5" />
          </button>
        </div>

        <form @submit.prevent="submitUpload" class="mt-5 space-y-4">
          <!-- Dropzone -->
          <div
            class="flex cursor-pointer flex-col items-center justify-center rounded-2xl border-2 border-dashed px-6 py-7 text-center transition-all"
            :class="
              isDragging
                ? 'border-indigo-500 bg-indigo-50/70 dark:bg-indigo-500/10'
                : selectedFile
                ? 'border-emerald-400 bg-emerald-50/40 dark:border-emerald-500/40 dark:bg-emerald-500/10'
                : 'border-slate-300 bg-slate-50/70 hover:border-indigo-400 hover:bg-indigo-50/30 dark:border-slate-700 dark:bg-slate-800/40 dark:hover:border-indigo-500/50'
            "
            @dragover.prevent="isDragging = true"
            @dragleave.prevent="isDragging = false"
            @drop.prevent="onDrop"
            @click="fileInput?.click()"
          >
            <input
              ref="fileInput"
              type="file"
              accept=".xlsx"
              class="hidden"
              @change="onFileChange"
            />
            <div
              class="flex h-11 w-11 items-center justify-center rounded-2xl"
              :class="selectedFile ? 'bg-emerald-100 text-emerald-600 dark:bg-emerald-500/20 dark:text-emerald-400' : 'bg-indigo-100 text-indigo-600 dark:bg-indigo-500/20 dark:text-indigo-400'"
            >
              <CheckCircle2 v-if="selectedFile" class="h-6 w-6" />
              <UploadCloud v-else class="h-6 w-6" />
            </div>
            <p class="mt-2.5 text-sm font-semibold text-slate-900 dark:text-white">
              {{ selectedFile ? selectedFile.name : 'Dosyayı buraya sürükleyin veya seçin' }}
            </p>
            <p class="mt-0.5 text-[11px] text-slate-500 dark:text-slate-400">
              Sadece .xlsx (Maks. 10 MB) · Magic-byte imza &amp; SHA-256 tekillik kontrolü
            </p>
          </div>

          <div class="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <div class="sm:col-span-2">
              <label class="mb-1 block text-xs font-semibold text-slate-600 dark:text-slate-300">Rapor Başlığı</label>
              <input
                v-model="title"
                type="text"
                maxlength="120"
                placeholder="Örn: 52. Hafta · Aralık Satış Raporu"
                class="w-full rounded-xl border border-slate-200 bg-slate-50 px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-800 dark:text-white"
              />
            </div>
            <div>
              <label class="mb-1 block text-xs font-semibold text-slate-600 dark:text-slate-300">Hafta Başlangıç</label>
              <input
                v-model="weekStartDate"
                type="date"
                class="w-full rounded-xl border border-slate-200 bg-slate-50 px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-800 dark:text-white"
              />
            </div>
            <div>
              <label class="mb-1 block text-xs font-semibold text-slate-600 dark:text-slate-300">Hafta Bitiş</label>
              <input
                v-model="weekEndDate"
                type="date"
                class="w-full rounded-xl border border-slate-200 bg-slate-50 px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-800 dark:text-white"
              />
            </div>
            <div class="sm:col-span-2">
              <label class="mb-1 block text-xs font-semibold text-slate-600 dark:text-slate-300">Not (Opsiyonel)</label>
              <input
                v-model="notes"
                type="text"
                maxlength="400"
                placeholder="Kampanya, indirim veya sayım notu..."
                class="w-full rounded-xl border border-slate-200 bg-slate-50 px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-800 dark:text-white"
              />
            </div>
          </div>

          <div
            v-if="errorMsg"
            class="flex items-start gap-2.5 rounded-xl border border-rose-200 bg-rose-50 p-3 text-xs text-rose-700 dark:border-rose-500/30 dark:bg-rose-500/10 dark:text-rose-300"
          >
            <AlertCircle class="mt-0.5 h-4 w-4 shrink-0" />
            <span>{{ errorMsg }}</span>
          </div>

          <div class="flex items-center justify-between border-t border-slate-100 pt-4 dark:border-slate-800">
            <span class="text-[11px] text-slate-400">Aktif: {{ currentFileName }}</span>
            <div class="flex gap-2">
              <button
                type="button"
                @click="emit('close')"
                class="rounded-xl border border-slate-200 px-4 py-2 text-xs font-semibold text-slate-600 hover:bg-slate-50 dark:border-slate-700 dark:text-slate-300 dark:hover:bg-slate-800"
              >
                İptal
              </button>
              <button
                type="submit"
                :disabled="loading || !selectedFile"
                class="inline-flex items-center gap-1.5 rounded-xl bg-indigo-600 px-4 py-2 text-xs font-bold text-white shadow-sm hover:bg-indigo-700 disabled:opacity-50"
              >
                <Loader2 v-if="loading" class="h-3.5 w-3.5 animate-spin" />
                <span>{{ loading ? 'Yükleniyor…' : 'Veritabanına Kaydet' }}</span>
              </button>
            </div>
          </div>
        </form>
      </div>
    </div>
  </Transition>
</template>
