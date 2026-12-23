<script setup>
import { ref, computed } from 'vue'
import {
  X,
  Calendar,
  FileSpreadsheet,
  Download,
  Trash2,
  GitCompareArrows,
  Check,
} from 'lucide-vue-next'
import { fmtNum, fmtShortCurrency, fmtPct } from '../utils/format'
import { api } from '../utils/api'

const props = defineProps({
  open: { type: Boolean, default: false },
  reports: { type: Array, default: () => [] },
  activeReportId: { type: Number, default: null },
  canDelete: { type: Boolean, default: false },
})

const emit = defineEmits(['close', 'select', 'deleted'])

const compareA = ref(null)
const compareB = ref(null)
const compareResult = ref(null)
const compareError = ref('')

const canCompare = computed(() => props.reports.length >= 2)

async function runCompare() {
  if (!compareA.value || !compareB.value || compareA.value === compareB.value) {
    compareError.value = 'Karşılaştırma için iki farklı hafta seçin.'
    return
  }
  compareError.value = ''
  try {
    compareResult.value = await api.compareReports(compareA.value, compareB.value)
  } catch (err) {
    compareError.value = err?.message || 'Karşılaştırma yapılamadı.'
  }
}

async function handleDelete(r) {
  if (!confirm(`"${r.title}" raporunu SQL Server'dan silmek istiyor musunuz?`)) return
  try {
    await api.deleteReport(r.id)
    emit('deleted', r.id)
  } catch (err) {
    alert(err?.message || 'Rapor silinemedi.')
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
        class="flex max-h-[85vh] w-full max-w-3xl flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-2xl dark:border-slate-800 dark:bg-slate-900"
      >
        <div class="flex items-center justify-between border-b border-slate-200 px-6 py-4 dark:border-slate-800">
          <div class="flex items-center gap-3">
            <div class="flex h-10 w-10 items-center justify-center rounded-xl bg-indigo-50 text-indigo-600 dark:bg-indigo-500/15 dark:text-indigo-400">
              <Calendar class="h-5 w-5" />
            </div>
            <div>
              <h2 class="font-display text-lg font-bold text-slate-900 dark:text-white">
                Haftalık Rapor Arşivi (SQL Server)
              </h2>
              <p class="text-xs text-slate-500 dark:text-slate-400">
                Veritabanındaki {{ reports.length }} haftalık rapor arasında geçiş yapın veya karşılaştırın
              </p>
            </div>
          </div>
          <button @click="emit('close')" class="rounded-xl p-1.5 text-slate-400 hover:bg-slate-100 dark:hover:bg-slate-800">
            <X class="h-5 w-5" />
          </button>
        </div>

        <div class="flex-1 space-y-5 overflow-y-auto p-6">
          <!-- Rapor Listesi -->
          <div class="space-y-2.5">
            <div
              v-for="r in reports"
              :key="r.id"
              @click="
                () => {
                  emit('select', r.id)
                  emit('close')
                }
              "
              :class="[
                'flex cursor-pointer flex-wrap items-center justify-between gap-3 rounded-2xl border p-4 transition-all',
                r.id === activeReportId
                  ? 'border-indigo-500 bg-indigo-50/60 dark:border-indigo-500/60 dark:bg-indigo-500/10'
                  : 'border-slate-200 hover:border-indigo-300 hover:bg-slate-50 dark:border-slate-800 dark:hover:bg-slate-800/50',
              ]"
            >
              <div class="flex items-start gap-3">
                <div class="mt-0.5 flex h-9 w-9 shrink-0 items-center justify-center rounded-xl bg-emerald-50 text-emerald-600 dark:bg-emerald-500/15 dark:text-emerald-400">
                  <FileSpreadsheet class="h-4 w-4" />
                </div>
                <div>
                  <div class="flex items-center gap-2">
                    <p class="text-sm font-bold text-slate-900 dark:text-white">{{ r.title }}</p>
                    <span
                      v-if="r.id === activeReportId"
                      class="inline-flex items-center gap-0.5 rounded-full bg-indigo-600 px-2 py-0.5 text-[10px] font-bold text-white"
                    >
                      <Check class="h-3 w-3" /> Aktif
                    </span>
                  </div>
                  <p class="mt-0.5 text-[11px] text-slate-500 dark:text-slate-400">
                    {{ r.fileName }} · {{ r.weekStartDate }} → {{ r.weekEndDate }} ({{ r.periodDays }} gün) · Yükleyen: {{ r.uploadedByName || 'Sistem' }}
                  </p>
                </div>
              </div>

              <div class="flex items-center gap-4">
                <div class="hidden text-right text-xs tabular-nums sm:block">
                  <p class="font-bold text-slate-900 dark:text-white">{{ fmtNum(r.totalSalesQty) }} satış</p>
                  <p class="text-[11px] text-slate-500">{{ fmtShortCurrency(r.totalRevenue) }} ciro · {{ r.totalSkuCount }} SKU</p>
                </div>
                <div class="flex items-center gap-1" @click.stop>
                  <a
                    :href="`/api/reports/${r.id}/export`"
                    title="Excel İndir"
                    class="rounded-lg p-2 text-slate-500 hover:bg-slate-200/70 hover:text-emerald-600 dark:hover:bg-slate-700"
                  >
                    <Download class="h-4 w-4" />
                  </a>
                  <button
                    v-if="canDelete && reports.length > 1"
                    @click="handleDelete(r)"
                    title="Raporu Sil"
                    class="rounded-lg p-2 text-slate-500 hover:bg-rose-100 hover:text-rose-600 dark:hover:bg-rose-500/20"
                  >
                    <Trash2 class="h-4 w-4" />
                  </button>
                </div>
              </div>
            </div>
          </div>

          <!-- Haftalık Karşılaştırma -->
          <div
            v-if="canCompare"
            class="rounded-2xl border border-slate-200/80 bg-slate-50/70 p-4 dark:border-slate-800 dark:bg-slate-800/40"
          >
            <div class="mb-3 flex items-center gap-2 text-xs font-bold text-slate-800 dark:text-white">
              <GitCompareArrows class="h-4 w-4 text-indigo-600 dark:text-indigo-400" />
              Hafta Karşılaştırması
            </div>
            <div class="flex flex-wrap items-center gap-2">
              <select
                v-model.number="compareA"
                class="flex-1 rounded-xl border border-slate-200 bg-white px-3 py-2 text-xs dark:border-slate-700 dark:bg-slate-800 dark:text-white"
              >
                <option :value="null">Bu Hafta seçin…</option>
                <option v-for="r in reports" :key="r.id" :value="r.id">{{ r.title }}</option>
              </select>
              <select
                v-model.number="compareB"
                class="flex-1 rounded-xl border border-slate-200 bg-white px-3 py-2 text-xs dark:border-slate-700 dark:bg-slate-800 dark:text-white"
              >
                <option :value="null">Önceki Hafta seçin…</option>
                <option v-for="r in reports" :key="r.id" :value="r.id">{{ r.title }}</option>
              </select>
              <button
                @click="runCompare"
                class="rounded-xl bg-indigo-600 px-4 py-2 text-xs font-bold text-white hover:bg-indigo-700"
              >
                Karşılaştır
              </button>
            </div>
            <p v-if="compareError" class="mt-2 text-xs text-rose-600">{{ compareError }}</p>
            <div v-if="compareResult" class="mt-3 grid grid-cols-3 gap-3 text-center">
              <div class="rounded-xl bg-white p-3 dark:bg-slate-900">
                <p class="text-[10px] text-slate-400">Satış Değişimi</p>
                <p class="tabular-nums text-sm font-bold" :class="compareResult.delta.salesDiff >= 0 ? 'text-emerald-600' : 'text-rose-600'">
                  {{ compareResult.delta.salesDiff >= 0 ? '+' : '' }}{{ fmtNum(compareResult.delta.salesDiff) }}
                  ({{ fmtPct(compareResult.delta.salesPct) }})
                </p>
              </div>
              <div class="rounded-xl bg-white p-3 dark:bg-slate-900">
                <p class="text-[10px] text-slate-400">Ciro Değişimi</p>
                <p class="tabular-nums text-sm font-bold" :class="compareResult.delta.revenueDiff >= 0 ? 'text-emerald-600' : 'text-rose-600'">
                  {{ fmtShortCurrency(compareResult.delta.revenueDiff) }}
                  ({{ fmtPct(compareResult.delta.revenuePct) }})
                </p>
              </div>
              <div class="rounded-xl bg-white p-3 dark:bg-slate-900">
                <p class="text-[10px] text-slate-400">Stok Değişimi</p>
                <p class="tabular-nums text-sm font-bold text-slate-800 dark:text-white">
                  {{ compareResult.delta.inventoryDiff >= 0 ? '+' : '' }}{{ fmtNum(compareResult.delta.inventoryDiff) }}
                </p>
              </div>
            </div>
          </div>
          <p v-else class="rounded-xl bg-slate-50 px-4 py-3 text-xs text-slate-500 dark:bg-slate-800/50 dark:text-slate-400">
            Hafta-hafta karşılaştırma yapabilmek için ikinci bir haftalık Excel raporu yükleyin.
          </p>
        </div>
      </div>
    </div>
  </Transition>
</template>
