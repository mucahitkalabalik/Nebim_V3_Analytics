<script setup>
import { ref, computed, watch } from 'vue'
import {
  Search,
  Download,
  ArrowUpDown,
  ArrowUp,
  ArrowDown,
  AlertTriangle,
  ArrowLeftRight,
  ChevronLeft,
  ChevronRight,
  RotateCcw,
} from 'lucide-vue-next'
import { fmtNum, fmtCurrency, fmtCurrencyInt, fmtPct, fmtDays } from '../utils/format'
import { exportProductsToExcel } from '../utils/excelParser'

const props = defineProps({
  products: { type: Array, required: true },
  brands: { type: Array, required: true },
  stores: { type: Array, required: true },
})

const search = ref('')
const selectedBrand = ref('ALL')
const quickFilter = ref('all') // 'all' | 'negative' | 'transfer' | 'low' | 'dead' | 'highMargin'
const storeFocus = ref('all') // 'all' | 'umraniye' | 'avcilar'
const sortKey = ref('totalSales')
const sortDir = ref('desc')
const page = ref(1)
const pageSize = ref(25)

const s1 = computed(() => props.stores[0]?.shortName || 'Ümraniye')
const s2 = computed(() => props.stores[1]?.shortName || 'Avcılar')

const brandOptions = computed(() =>
  [...props.brands].map((b) => b.brand).sort((a, b) => a.localeCompare(b, 'tr-TR'))
)

const quickFilters = computed(() => [
  { id: 'all', label: 'Tümü', count: props.products.length },
  {
    id: 'negative',
    label: 'Negatif Stok',
    count: props.products.filter((p) => p.hasNegativeStock).length,
    danger: true,
  },
  {
    id: 'transfer',
    label: 'Transfer Fırsatı',
    count: props.products.filter((p) => !!p.transfer).length,
  },
  {
    id: 'low',
    label: 'Kritik Stok (≤21g)',
    count: props.products.filter((p) => p.isCriticalLow).length,
  },
  {
    id: 'dead',
    label: 'Sıfır Satış (Atıl)',
    count: props.products.filter((p) => p.isDeadStock).length,
  },
  {
    id: 'highMargin',
    label: 'Yüksek Marj (%45+)',
    count: props.products.filter((p) => p.marginPct >= 45).length,
  },
])

function toggleSort(key) {
  if (sortKey.value === key) {
    sortDir.value = sortDir.value === 'desc' ? 'asc' : 'desc'
  } else {
    sortKey.value = key
    sortDir.value = key === 'name' || key === 'brand' ? 'asc' : 'desc'
  }
}

function resetFilters() {
  search.value = ''
  selectedBrand.value = 'ALL'
  quickFilter.value = 'all'
  storeFocus.value = 'all'
  page.value = 1
}

const filtered = computed(() => {
  const q = search.value.trim().toLocaleLowerCase('tr-TR')
  let list = props.products.filter((p) => {
    if (selectedBrand.value !== 'ALL' && p.brand !== selectedBrand.value) return false
    if (q) {
      const hay = `${p.name} ${p.brand}`.toLocaleLowerCase('tr-TR')
      if (!hay.includes(q)) return false
    }
    if (storeFocus.value === 'umraniye' && !p.uHas) return false
    if (storeFocus.value === 'avcilar' && !p.aHas) return false
    if (quickFilter.value === 'negative' && !p.hasNegativeStock) return false
    if (quickFilter.value === 'transfer' && !p.transfer) return false
    if (quickFilter.value === 'low' && !p.isCriticalLow) return false
    if (quickFilter.value === 'dead' && !p.isDeadStock) return false
    if (quickFilter.value === 'highMargin' && p.marginPct < 45) return false
    return true
  })

  const dir = sortDir.value === 'asc' ? 1 : -1
  list = [...list].sort((a, b) => {
    const va = a[sortKey.value]
    const vb = b[sortKey.value]
    if (sortKey.value === 'name' || sortKey.value === 'brand') {
      return String(va).localeCompare(String(vb), 'tr-TR') * dir
    }
    const na = va === null || va === undefined ? 999999 : va
    const nb = vb === null || vb === undefined ? 999999 : vb
    return (na - nb) * dir
  })

  return list
})

const totalPages = computed(() =>
  pageSize.value === 0 ? 1 : Math.max(1, Math.ceil(filtered.value.length / pageSize.value))
)

const paginated = computed(() => {
  if (pageSize.value === 0) return filtered.value
  const start = (page.value - 1) * pageSize.value
  return filtered.value.slice(start, start + pageSize.value)
})

const filteredTotals = computed(() => {
  let uS = 0, uI = 0, aS = 0, aI = 0, rev = 0, prof = 0
  for (const p of filtered.value) {
    uS += p.uSales
    uI += p.uInv
    aS += p.aSales
    aI += p.aInv
    rev += p.totalRevenue
    prof += p.totalProfit
  }
  return { uS, uI, aS, aI, tS: uS + aS, tI: uI + aI, rev, prof }
})

watch([search, selectedBrand, quickFilter, storeFocus, pageSize], () => {
  page.value = 1
})

function handleExport() {
  exportProductsToExcel(filtered.value, props.stores, 'nebim-v3-filtrelenmis-urunler.xlsx')
}
</script>

<template>
  <div class="space-y-4">
    <!-- Filtre & Arama Kartı -->
    <div
      class="space-y-4 rounded-2xl border border-slate-200/80 bg-white p-4 dark:border-slate-800 dark:bg-slate-900/90"
    >
      <div class="flex flex-wrap items-center gap-3">
        <!-- Arama -->
        <div class="relative min-w-[220px] flex-1">
          <Search class="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
          <input
            v-model="search"
            type="text"
            placeholder="Ürün adı veya marka kodu ara (örn. 801, PİJAMA, BERE)..."
            class="w-full rounded-xl border border-slate-200 bg-slate-50 py-2 pl-9 pr-3 text-sm text-slate-800 placeholder:text-slate-400 focus:border-indigo-500 focus:bg-white focus:outline-none focus:ring-2 focus:ring-indigo-500/20 dark:border-slate-700 dark:bg-slate-800/70 dark:text-slate-100 dark:focus:bg-slate-800"
          />
        </div>

        <!-- Marka Seçici -->
        <select
          v-model="selectedBrand"
          class="rounded-xl border border-slate-200 bg-slate-50 px-3 py-2 text-sm font-medium text-slate-700 focus:border-indigo-500 focus:bg-white focus:outline-none focus:ring-2 focus:ring-indigo-500/20 dark:border-slate-700 dark:bg-slate-800 dark:text-slate-200"
        >
          <option value="ALL">Tüm Markalar ({{ brandOptions.length }})</option>
          <option v-for="b in brandOptions" :key="b" :value="b">{{ b }}</option>
        </select>

        <!-- Şube Görünümü -->
        <div class="inline-flex rounded-xl bg-slate-100 p-1 text-xs font-semibold dark:bg-slate-800">
          <button
            v-for="opt in [
              { id: 'all', label: 'Tümü' },
              { id: 'umraniye', label: s1 },
              { id: 'avcilar', label: s2 },
            ]"
            :key="opt.id"
            @click="storeFocus = opt.id"
            :class="[
              'rounded-lg px-2.5 py-1.5 transition',
              storeFocus === opt.id
                ? 'bg-white text-slate-900 shadow-sm dark:bg-slate-700 dark:text-white'
                : 'text-slate-500 hover:text-slate-800 dark:text-slate-400 dark:hover:text-slate-200',
            ]"
          >
            {{ opt.label }}
          </button>
        </div>

        <!-- Sıfırla & Dışa Aktar -->
        <button
          @click="resetFilters"
          class="inline-flex items-center gap-1.5 rounded-xl border border-slate-200 px-3 py-2 text-xs font-semibold text-slate-600 transition hover:bg-slate-50 dark:border-slate-700 dark:text-slate-300 dark:hover:bg-slate-800"
        >
          <RotateCcw class="h-3.5 w-3.5" />
          Sıfırla
        </button>

        <button
          @click="handleExport"
          class="inline-flex items-center gap-1.5 rounded-xl bg-emerald-600 px-3.5 py-2 text-xs font-semibold text-white shadow-sm transition hover:bg-emerald-700"
        >
          <Download class="h-3.5 w-3.5" />
          Excel İndir
        </button>
      </div>

      <!-- Hızlı Filtre Pill'leri -->
      <div class="flex flex-wrap items-center gap-2">
        <button
          v-for="f in quickFilters"
          :key="f.id"
          @click="quickFilter = f.id"
          :class="[
            'inline-flex items-center gap-1.5 rounded-full border px-3 py-1 text-xs font-semibold transition',
            quickFilter === f.id
              ? f.danger
                ? 'border-rose-600 bg-rose-600 text-white'
                : 'border-indigo-600 bg-indigo-600 text-white'
              : 'border-slate-200 bg-slate-50 text-slate-600 hover:border-slate-300 hover:bg-slate-100 dark:border-slate-700 dark:bg-slate-800/60 dark:text-slate-300 dark:hover:bg-slate-800',
          ]"
        >
          <span>{{ f.label }}</span>
          <span
            class="tabular-nums rounded-full px-1.5 py-0.2 text-[10px]"
            :class="
              quickFilter === f.id
                ? 'bg-white/20 text-white'
                : f.danger
                ? 'bg-rose-100 text-rose-700 dark:bg-rose-500/20 dark:text-rose-300'
                : 'bg-slate-200/80 text-slate-600 dark:bg-slate-700 dark:text-slate-300'
            "
          >
            {{ f.count }}
          </span>
        </button>
      </div>
    </div>

    <!-- Filtre Toplam Şeridi -->
    <div
      class="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-indigo-100 bg-indigo-50/50 px-4 py-2.5 text-xs dark:border-indigo-500/20 dark:bg-indigo-500/10"
    >
      <span class="font-medium text-indigo-900 dark:text-indigo-200">
        Filtrelenen <strong>{{ filtered.length }}</strong> ürün özeti:
      </span>
      <div class="flex flex-wrap items-center gap-4 tabular-nums">
        <span class="text-slate-600 dark:text-slate-300">
          Satış: <strong class="text-slate-900 dark:text-white">{{ fmtNum(filteredTotals.tS) }}</strong>
        </span>
        <span class="text-slate-600 dark:text-slate-300">
          Envanter: <strong class="text-slate-900 dark:text-white">{{ fmtNum(filteredTotals.tI) }}</strong>
        </span>
        <span class="text-slate-600 dark:text-slate-300">
          Ciro: <strong class="text-slate-900 dark:text-white">{{ fmtCurrencyInt(filteredTotals.rev) }}</strong>
        </span>
        <span class="text-slate-600 dark:text-slate-300">
          Brüt Kâr: <strong class="text-emerald-700 dark:text-emerald-400">{{ fmtCurrencyInt(filteredTotals.prof) }}</strong>
        </span>
      </div>
    </div>

    <!-- Ana Tablo -->
    <div
      class="overflow-hidden rounded-2xl border border-slate-200/80 bg-white shadow-sm dark:border-slate-800 dark:bg-slate-900/90"
    >
      <div class="overflow-x-auto">
        <table class="w-full border-collapse text-left text-xs">
          <thead
            class="border-b border-slate-200 bg-slate-50/90 text-[11px] font-semibold uppercase tracking-wide text-slate-500 dark:border-slate-800 dark:bg-slate-800/60 dark:text-slate-400"
          >
            <tr>
              <th rowspan="2" @click="toggleSort('name')" class="cursor-pointer select-none px-3.5 py-2.5 align-bottom hover:text-slate-900 dark:hover:text-white">
                <span class="inline-flex items-center gap-1">
                  Ürün Adı / Marka
                  <ArrowUp v-if="sortKey === 'name' && sortDir === 'asc'" class="h-3 w-3 text-indigo-600" />
                  <ArrowDown v-else-if="sortKey === 'name' && sortDir === 'desc'" class="h-3 w-3 text-indigo-600" />
                  <ArrowUpDown v-else class="h-3 w-3 opacity-35" />
                </span>
              </th>
              <th rowspan="2" @click="toggleSort('cost')" class="cursor-pointer select-none whitespace-nowrap px-2.5 py-2.5 text-right align-bottom hover:text-slate-900 dark:hover:text-white">
                Alış
              </th>
              <th rowspan="2" @click="toggleSort('price')" class="cursor-pointer select-none whitespace-nowrap px-2.5 py-2.5 text-right align-bottom hover:text-slate-900 dark:hover:text-white">
                Satış F.
              </th>
              <th rowspan="2" @click="toggleSort('marginPct')" class="cursor-pointer select-none whitespace-nowrap px-2.5 py-2.5 text-right align-bottom hover:text-slate-900 dark:hover:text-white">
                Marj
              </th>
              <th colspan="2" class="border-l border-slate-200 bg-indigo-50/60 px-2 py-1.5 text-center text-indigo-700 dark:border-slate-700 dark:bg-indigo-500/10 dark:text-indigo-300">
                {{ s1 }} ({{ stores[0]?.code || '3401' }})
              </th>
              <th colspan="2" class="border-l border-slate-200 bg-teal-50/60 px-2 py-1.5 text-center text-teal-700 dark:border-slate-700 dark:bg-teal-500/10 dark:text-teal-300">
                {{ s2 }} ({{ stores[1]?.code || '3402' }})
              </th>
              <th colspan="2" class="border-l border-slate-200 bg-slate-100/80 px-2 py-1.5 text-center text-slate-700 dark:border-slate-700 dark:bg-slate-800 dark:text-slate-200">
                Genel Toplam
              </th>
              <th rowspan="2" @click="toggleSort('totalRevenue')" class="cursor-pointer select-none whitespace-nowrap border-l border-slate-200 px-2.5 py-2.5 text-right align-bottom dark:border-slate-700 hover:text-slate-900 dark:hover:text-white">
                Ciro
              </th>
              <th rowspan="2" @click="toggleSort('sellThroughPct')" class="cursor-pointer select-none whitespace-nowrap px-2.5 py-2.5 text-right align-bottom hover:text-slate-900 dark:hover:text-white">
                Sell-Thr.
              </th>
              <th rowspan="2" @click="toggleSort('daysOfStock')" class="cursor-pointer select-none whitespace-nowrap px-2.5 py-2.5 text-right align-bottom hover:text-slate-900 dark:hover:text-white">
                Süre
              </th>
            </tr>
            <tr class="text-[10px]">
              <th @click="toggleSort('uSales')" class="cursor-pointer border-l border-t border-slate-200 px-2 py-1.5 text-right dark:border-slate-700">Satış</th>
              <th @click="toggleSort('uInv')" class="cursor-pointer border-t border-slate-200 px-2 py-1.5 text-right dark:border-slate-700">Stok</th>
              <th @click="toggleSort('aSales')" class="cursor-pointer border-l border-t border-slate-200 px-2 py-1.5 text-right dark:border-slate-700">Satış</th>
              <th @click="toggleSort('aInv')" class="cursor-pointer border-t border-slate-200 px-2 py-1.5 text-right dark:border-slate-700">Stok</th>
              <th @click="toggleSort('totalSales')" class="cursor-pointer border-l border-t border-slate-200 px-2 py-1.5 text-right dark:border-slate-700">Satış</th>
              <th @click="toggleSort('totalInv')" class="cursor-pointer border-t border-slate-200 px-2 py-1.5 text-right dark:border-slate-700">Stok</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 dark:divide-slate-800/80">
            <tr
              v-for="p in paginated"
              :key="p.id"
              class="transition-colors hover:bg-slate-50/90 dark:hover:bg-slate-800/40"
            >
              <td class="min-w-[240px] max-w-[340px] px-3.5 py-2.5">
                <div class="flex items-start gap-1.5">
                  <span class="font-medium leading-snug text-slate-900 dark:text-slate-100">
                    {{ p.name }}
                  </span>
                  <AlertTriangle
                    v-if="p.hasNegativeStock"
                    class="mt-0.5 h-3.5 w-3.5 shrink-0 text-rose-500"
                    title="Negatif Stok"
                  />
                  <ArrowLeftRight
                    v-if="p.transfer"
                    class="mt-0.5 h-3.5 w-3.5 shrink-0 text-amber-500"
                    :title="`Öneri: ${p.transfer.fromLabel} → ${p.transfer.toLabel} (${p.transfer.qty} adet)`"
                  />
                </div>
                <div class="mt-0.5 flex items-center gap-1.5 text-[10px]">
                  <span class="rounded bg-slate-100 px-1.5 py-0.5 font-semibold text-slate-500 dark:bg-slate-800 dark:text-slate-400">
                    {{ p.brand }}
                  </span>
                  <span v-if="p.isDeadStock" class="rounded bg-slate-200/70 px-1.5 py-0.5 font-semibold text-slate-600 dark:bg-slate-700 dark:text-slate-300">
                    Atıl
                  </span>
                  <span v-if="p.isCriticalLow" class="rounded bg-amber-100 px-1.5 py-0.5 font-semibold text-amber-700 dark:bg-amber-500/20 dark:text-amber-300">
                    Kritik
                  </span>
                </div>
              </td>
              <td class="tabular-nums whitespace-nowrap px-2.5 py-2.5 text-right text-slate-500 dark:text-slate-400">
                {{ fmtCurrency(p.cost) }}
              </td>
              <td class="tabular-nums whitespace-nowrap px-2.5 py-2.5 text-right font-medium text-slate-800 dark:text-slate-200">
                {{ fmtCurrency(p.price) }}
              </td>
              <td class="tabular-nums whitespace-nowrap px-2.5 py-2.5 text-right">
                <span
                  class="rounded px-1.5 py-0.5 text-[11px] font-semibold"
                  :class="
                    p.marginPct >= 45
                      ? 'bg-emerald-50 text-emerald-700 dark:bg-emerald-500/15 dark:text-emerald-400'
                      : p.marginPct >= 30
                      ? 'bg-sky-50 text-sky-700 dark:bg-sky-500/15 dark:text-sky-400'
                      : 'bg-amber-50 text-amber-700 dark:bg-amber-500/15 dark:text-amber-400'
                  "
                >
                  {{ fmtPct(p.marginPct) }}
                </span>
              </td>
              <!-- Ümraniye -->
              <td class="tabular-nums border-l border-slate-100 px-2.5 py-2.5 text-right font-semibold text-indigo-600 dark:border-slate-800 dark:text-indigo-400">
                {{ p.uHas ? fmtNum(p.uSales) : '—' }}
              </td>
              <td
                class="tabular-nums px-2.5 py-2.5 text-right"
                :class="
                  !p.uHas
                    ? 'text-slate-300 dark:text-slate-600'
                    : p.uInv < 0
                    ? 'rounded font-bold text-rose-600 dark:text-rose-400'
                    : 'text-slate-600 dark:text-slate-300'
                "
              >
                {{ p.uHas ? fmtNum(p.uInv) : '—' }}
              </td>
              <!-- Avcılar -->
              <td class="tabular-nums border-l border-slate-100 px-2.5 py-2.5 text-right font-semibold text-teal-600 dark:border-slate-800 dark:text-teal-400">
                {{ p.aHas ? fmtNum(p.aSales) : '—' }}
              </td>
              <td
                class="tabular-nums px-2.5 py-2.5 text-right"
                :class="
                  !p.aHas
                    ? 'text-slate-300 dark:text-slate-600'
                    : p.aInv < 0
                    ? 'font-bold text-rose-600 dark:text-rose-400'
                    : 'text-slate-600 dark:text-slate-300'
                "
              >
                {{ p.aHas ? fmtNum(p.aInv) : '—' }}
              </td>
              <!-- Genel Toplam -->
              <td class="tabular-nums border-l border-slate-100 px-2.5 py-2.5 text-right font-bold text-slate-900 dark:border-slate-800 dark:text-white">
                {{ fmtNum(p.totalSales) }}
              </td>
              <td
                class="tabular-nums px-2.5 py-2.5 text-right font-semibold"
                :class="p.totalInv < 0 ? 'text-rose-600 dark:text-rose-400' : 'text-slate-700 dark:text-slate-200'"
              >
                {{ fmtNum(p.totalInv) }}
              </td>
              <td class="tabular-nums whitespace-nowrap border-l border-slate-100 px-2.5 py-2.5 text-right font-medium text-slate-700 dark:border-slate-800 dark:text-slate-300">
                {{ fmtCurrencyInt(p.totalRevenue) }}
              </td>
              <td class="tabular-nums px-2.5 py-2.5 text-right">
                <div class="flex items-center justify-end gap-1.5">
                  <div class="hidden h-1.5 w-10 overflow-hidden rounded-full bg-slate-100 sm:block dark:bg-slate-800">
                    <div
                      class="h-full rounded-full bg-indigo-500"
                      :style="{ width: Math.min(100, p.sellThroughPct) + '%' }"
                    ></div>
                  </div>
                  <span class="w-10 text-right text-slate-600 dark:text-slate-300">{{ fmtPct(p.sellThroughPct) }}</span>
                </div>
              </td>
              <td
                class="tabular-nums whitespace-nowrap px-2.5 py-2.5 text-right text-[11px]"
                :class="
                  p.daysOfStock !== null && p.daysOfStock < 0
                    ? 'font-bold text-rose-600 dark:text-rose-400'
                    : p.isCriticalLow
                    ? 'font-bold text-amber-600 dark:text-amber-400'
                    : 'text-slate-500 dark:text-slate-400'
                "
              >
                {{ fmtDays(p.daysOfStock) }}
              </td>
            </tr>
            <tr v-if="paginated.length === 0">
              <td colspan="13" class="px-6 py-12 text-center text-sm text-slate-400">
                Seçilen filtrelere uygun ürün bulunamadı.
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- Pagination -->
      <div
        class="flex flex-wrap items-center justify-between gap-3 border-t border-slate-200 px-4 py-3 text-xs text-slate-500 dark:border-slate-800 dark:text-slate-400"
      >
        <div class="flex items-center gap-2">
          <span>Sayfa başına:</span>
          <select
            v-model.number="pageSize"
            class="rounded-lg border border-slate-200 bg-white px-2 py-1 text-xs font-semibold text-slate-700 dark:border-slate-700 dark:bg-slate-800 dark:text-slate-200"
          >
            <option :value="25">25</option>
            <option :value="50">50</option>
            <option :value="100">100</option>
            <option :value="0">Tümü ({{ filtered.length }})</option>
          </select>
        </div>

        <div class="flex items-center gap-2">
          <span class="tabular-nums">
            Sayfa <strong>{{ page }}</strong> / {{ totalPages }}
          </span>
          <button
            :disabled="page <= 1"
            @click="page--"
            class="rounded-lg border border-slate-200 p-1.5 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-40 dark:border-slate-700 dark:hover:bg-slate-800"
          >
            <ChevronLeft class="h-4 w-4" />
          </button>
          <button
            :disabled="page >= totalPages"
            @click="page++"
            class="rounded-lg border border-slate-200 p-1.5 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-40 dark:border-slate-700 dark:hover:bg-slate-800"
          >
            <ChevronRight class="h-4 w-4" />
          </button>
        </div>
      </div>
    </div>
  </div>
</template>
