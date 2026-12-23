<script setup>
import { ref, computed } from 'vue'
import {
  Search,
  ArrowUpDown,
  ArrowUp,
  ArrowDown,
  AlertTriangle,
  ArrowLeftRight,
  ChevronRight,
} from 'lucide-vue-next'
import { fmtNum, fmtCurrencyInt, fmtPct, fmtDays } from '../utils/format'

const props = defineProps({
  brands: { type: Array, required: true },
  stores: { type: Array, required: true },
})

const emit = defineEmits(['select-brand'])

const search = ref('')
const sortKey = ref('totalSales')
const sortDir = ref('desc')

const s1 = computed(() => props.stores[0]?.shortName || 'Ümraniye')
const s2 = computed(() => props.stores[1]?.shortName || 'Avcılar')

function toggleSort(key) {
  if (sortKey.value === key) {
    sortDir.value = sortDir.value === 'desc' ? 'asc' : 'desc'
  } else {
    sortKey.value = key
    sortDir.value = key === 'brand' ? 'asc' : 'desc'
  }
}

const filteredBrands = computed(() => {
  const q = search.value.trim().toLocaleLowerCase('tr-TR')
  let list = props.brands.filter((b) =>
    q ? b.brand.toLocaleLowerCase('tr-TR').includes(q) : true
  )
  const dir = sortDir.value === 'asc' ? 1 : -1
  list = [...list].sort((a, b) => {
    const va = a[sortKey.value]
    const vb = b[sortKey.value]
    if (sortKey.value === 'brand') {
      return va.localeCompare(vb, 'tr-TR') * dir
    }
    const na = va === null || va === undefined ? Infinity : va
    const nb = vb === null || vb === undefined ? Infinity : vb
    return (na - nb) * dir
  })
  return list
})

const columns = computed(() => [
  { key: 'brand', label: 'Marka', align: 'left' },
  { key: 'skuCount', label: 'SKU', align: 'right' },
  { key: 'uSales', label: `${s1.value} Satış`, align: 'right' },
  { key: 'aSales', label: `${s2.value} Satış`, align: 'right' },
  { key: 'totalSales', label: 'Toplam Satış', align: 'right' },
  { key: 'uSharePct', label: 'Şube Dağılımı', align: 'center' },
  { key: 'totalRevenue', label: 'Ciro (₺)', align: 'right' },
  { key: 'totalProfit', label: 'Brüt Kâr', align: 'right' },
  { key: 'marginPct', label: 'Marj', align: 'right' },
  { key: 'totalInv', label: 'Envanter', align: 'right' },
  { key: 'sellThroughPct', label: 'Sell-Through', align: 'right' },
  { key: 'daysOfStock', label: 'Stok Süresi', align: 'right' },
])
</script>

<template>
  <div class="space-y-4">
    <!-- Üst Filtre Çubuğu -->
    <div
      class="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-slate-200/80 bg-white p-4 dark:border-slate-800 dark:bg-slate-900/90"
    >
      <div>
        <h2 class="font-display text-base font-bold text-slate-900 dark:text-white">
          Marka Bazlı Performans Analizi
        </h2>
        <p class="text-xs text-slate-500 dark:text-slate-400">
          Toplam <strong>{{ filteredBrands.length }}</strong> marka listeleniyor · Detay için herhangi bir satıra tıklayın
        </p>
      </div>
      <div class="relative w-full sm:w-72">
        <Search class="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
        <input
          v-model="search"
          type="text"
          placeholder="Marka ara (örn. SILA SELLA, RİNDA)..."
          class="w-full rounded-xl border border-slate-200 bg-slate-50 py-2 pl-9 pr-3 text-sm text-slate-800 placeholder:text-slate-400 focus:border-indigo-500 focus:bg-white focus:outline-none focus:ring-2 focus:ring-indigo-500/20 dark:border-slate-700 dark:bg-slate-800/70 dark:text-slate-100 dark:focus:bg-slate-800"
        />
      </div>
    </div>

    <!-- Tablo -->
    <div
      class="overflow-hidden rounded-2xl border border-slate-200/80 bg-white shadow-sm dark:border-slate-800 dark:bg-slate-900/90"
    >
      <div class="overflow-x-auto">
        <table class="w-full border-collapse text-left text-xs">
          <thead
            class="border-b border-slate-200 bg-slate-50/90 text-[11px] font-semibold uppercase tracking-wide text-slate-500 dark:border-slate-800 dark:bg-slate-800/60 dark:text-slate-400"
          >
            <tr>
              <th
                v-for="col in columns"
                :key="col.key"
                @click="toggleSort(col.key)"
                :class="[
                  'cursor-pointer select-none whitespace-nowrap px-3.5 py-3 transition hover:text-slate-900 dark:hover:text-white',
                  col.align === 'right' ? 'text-right' : col.align === 'center' ? 'text-center' : 'text-left',
                ]"
              >
                <span class="inline-flex items-center gap-1">
                  {{ col.label }}
                  <ArrowUp v-if="sortKey === col.key && sortDir === 'asc'" class="h-3 w-3 text-indigo-600 dark:text-indigo-400" />
                  <ArrowDown v-else-if="sortKey === col.key && sortDir === 'desc'" class="h-3 w-3 text-indigo-600 dark:text-indigo-400" />
                  <ArrowUpDown v-else class="h-3 w-3 opacity-35" />
                </span>
              </th>
              <th class="w-8 px-2 py-3"></th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 dark:divide-slate-800/80">
            <tr
              v-for="b in filteredBrands"
              :key="b.brand"
              @click="emit('select-brand', b.brand)"
              class="group cursor-pointer transition-colors hover:bg-indigo-50/40 dark:hover:bg-slate-800/50"
            >
              <td class="whitespace-nowrap px-3.5 py-3 font-semibold text-slate-900 dark:text-white">
                <div class="flex items-center gap-2">
                  <span>{{ b.brand }}</span>
                  <span
                    v-if="b.negativeSkuCount > 0"
                    class="inline-flex items-center gap-0.5 rounded-full bg-rose-50 px-1.5 py-0.5 text-[10px] font-semibold text-rose-600 dark:bg-rose-500/15 dark:text-rose-400"
                    :title="`${b.negativeSkuCount} negatif stoklu ürün`"
                  >
                    <AlertTriangle class="h-2.5 w-2.5" />
                    {{ b.negativeSkuCount }}
                  </span>
                  <span
                    v-if="b.transferCount > 0"
                    class="inline-flex items-center gap-0.5 rounded-full bg-amber-50 px-1.5 py-0.5 text-[10px] font-semibold text-amber-700 dark:bg-amber-500/15 dark:text-amber-400"
                    :title="`${b.transferCount} transfer fırsatı`"
                  >
                    <ArrowLeftRight class="h-2.5 w-2.5" />
                    {{ b.transferCount }}
                  </span>
                </div>
              </td>
              <td class="tabular-nums px-3.5 py-3 text-right text-slate-500 dark:text-slate-400">
                {{ b.skuCount }}
              </td>
              <td class="tabular-nums px-3.5 py-3 text-right font-semibold text-indigo-600 dark:text-indigo-400">
                {{ fmtNum(b.uSales) }}
              </td>
              <td class="tabular-nums px-3.5 py-3 text-right font-semibold text-teal-600 dark:text-teal-400">
                {{ fmtNum(b.aSales) }}
              </td>
              <td class="tabular-nums px-3.5 py-3 text-right font-bold text-slate-900 dark:text-white">
                {{ fmtNum(b.totalSales) }}
              </td>
              <td class="px-3.5 py-3">
                <div class="mx-auto flex w-24 items-center gap-1">
                  <div class="flex h-2 flex-1 overflow-hidden rounded-full bg-slate-100 dark:bg-slate-800">
                    <div
                      class="bg-indigo-600"
                      :style="{ width: (b.totalSales > 0 ? b.uSharePct : 0) + '%' }"
                    ></div>
                    <div
                      class="bg-teal-600"
                      :style="{ width: (b.totalSales > 0 ? 100 - b.uSharePct : 0) + '%' }"
                    ></div>
                  </div>
                </div>
              </td>
              <td class="tabular-nums whitespace-nowrap px-3.5 py-3 text-right font-medium text-slate-700 dark:text-slate-300">
                {{ fmtCurrencyInt(b.totalRevenue) }}
              </td>
              <td class="tabular-nums whitespace-nowrap px-3.5 py-3 text-right font-semibold text-emerald-600 dark:text-emerald-400">
                {{ fmtCurrencyInt(b.totalProfit) }}
              </td>
              <td class="tabular-nums px-3.5 py-3 text-right">
                <span
                  class="rounded-md px-1.5 py-0.5 text-[11px] font-semibold"
                  :class="
                    b.marginPct >= 45
                      ? 'bg-emerald-50 text-emerald-700 dark:bg-emerald-500/15 dark:text-emerald-400'
                      : b.marginPct >= 30
                      ? 'bg-sky-50 text-sky-700 dark:bg-sky-500/15 dark:text-sky-400'
                      : 'bg-amber-50 text-amber-700 dark:bg-amber-500/15 dark:text-amber-400'
                  "
                >
                  {{ fmtPct(b.marginPct) }}
                </span>
              </td>
              <td
                class="tabular-nums px-3.5 py-3 text-right font-semibold"
                :class="b.totalInv < 0 ? 'text-rose-600 dark:text-rose-400' : 'text-slate-700 dark:text-slate-300'"
              >
                {{ fmtNum(b.totalInv) }}
              </td>
              <td class="tabular-nums px-3.5 py-3 text-right text-slate-600 dark:text-slate-300">
                {{ fmtPct(b.sellThroughPct) }}
              </td>
              <td class="tabular-nums px-3.5 py-3 text-right text-slate-500 dark:text-slate-400">
                {{ fmtDays(b.daysOfStock) }}
              </td>
              <td class="px-2 py-3 text-right text-slate-300 group-hover:text-indigo-500 dark:text-slate-600">
                <ChevronRight class="h-4 w-4" />
              </td>
            </tr>
            <tr v-if="filteredBrands.length === 0">
              <td colspan="13" class="px-6 py-12 text-center text-sm text-slate-400">
                Aramanızla eşleşen marka bulunamadı.
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  </div>
</template>
