<script setup>
import { computed } from 'vue'
import { Bar } from 'vue-chartjs'
import {
  X,
  AlertTriangle,
  ArrowLeftRight,
  Package,
  TrendingUp,
  Banknote,
} from 'lucide-vue-next'
import {
  fmtNum,
  fmtCurrency,
  fmtShortCurrency,
  fmtPct,
  fmtDays,
} from '../utils/format'

const props = defineProps({
  brand: { type: Object, default: null },
  stores: { type: Array, required: true },
  isDark: { type: Boolean, default: false },
})

const emit = defineEmits(['close'])

const s1 = computed(() => props.stores[0]?.shortName || 'Ümraniye')
const s2 = computed(() => props.stores[1]?.shortName || 'Avcılar')

const sortedProducts = computed(() => {
  if (!props.brand) return []
  return [...props.brand.products].sort((a, b) => b.totalSales - a.totalSales)
})

const topChartData = computed(() => {
  const list = sortedProducts.value.slice(0, 8)
  return {
    labels: list.map((p) => {
      const clean = p.name.replace(props.brand.brand, '').trim() || p.name
      return clean.length > 26 ? clean.slice(0, 25) + '…' : clean
    }),
    datasets: [
      {
        label: s1.value,
        data: list.map((p) => p.uSales),
        backgroundColor: '#4F46E5',
        borderRadius: 4,
      },
      {
        label: s2.value,
        data: list.map((p) => p.aSales),
        backgroundColor: '#0D9488',
        borderRadius: 4,
      },
    ],
  }
})

const chartOptions = computed(() => ({
  indexAxis: 'y',
  responsive: true,
  maintainAspectRatio: false,
  plugins: {
    legend: {
      position: 'top',
      align: 'end',
      labels: {
        color: props.isDark ? '#CBD5E1' : '#334155',
        usePointStyle: true,
        boxWidth: 8,
        font: { size: 11, weight: '600' },
      },
    },
  },
  scales: {
    x: {
      stacked: true,
      grid: { color: props.isDark ? 'rgba(148,163,184,0.12)' : 'rgba(15,23,42,0.06)' },
      border: { display: false },
      ticks: { color: props.isDark ? '#94A3B8' : '#64748B', font: { size: 10 } },
    },
    y: {
      stacked: true,
      grid: { display: false },
      ticks: { color: props.isDark ? '#CBD5E1' : '#334155', font: { size: 10 } },
    },
  },
}))
</script>

<template>
  <Transition name="fade">
    <div
      v-if="brand"
      class="fixed inset-0 z-50 flex justify-end bg-slate-950/40 backdrop-blur-[2px]"
      @click.self="emit('close')"
    >
      <Transition name="slide" appear>
        <aside
          class="flex h-full w-full max-w-2xl flex-col border-l border-slate-200 bg-white shadow-2xl dark:border-slate-800 dark:bg-slate-900"
        >
          <!-- Header -->
          <div class="flex items-start justify-between border-b border-slate-200 p-6 dark:border-slate-800">
            <div>
              <span class="inline-flex items-center rounded-full bg-indigo-50 px-2.5 py-0.5 text-[11px] font-semibold text-indigo-700 dark:bg-indigo-500/15 dark:text-indigo-300">
                Marka Detayı · {{ brand.skuCount }} SKU
              </span>
              <h2 class="mt-2 font-display text-2xl font-extrabold text-slate-900 dark:text-white">
                {{ brand.brand }}
              </h2>
              <p class="mt-0.5 text-xs text-slate-500 dark:text-slate-400">
                {{ brand.activeSkuCount }} aktif satan ürün · Sell-Through {{ fmtPct(brand.sellThroughPct) }}
              </p>
            </div>
            <button
              @click="emit('close')"
              class="rounded-xl p-2 text-slate-400 transition hover:bg-slate-100 hover:text-slate-700 dark:hover:bg-slate-800 dark:hover:text-slate-200"
            >
              <X class="h-5 w-5" />
            </button>
          </div>

          <!-- Content -->
          <div class="flex-1 overflow-y-auto p-6 space-y-6">
            <!-- Özet KPI'lar -->
            <div class="grid grid-cols-2 gap-3 sm:grid-cols-4">
              <div class="rounded-xl border border-slate-200/80 bg-slate-50/70 p-3 dark:border-slate-800 dark:bg-slate-800/50">
                <p class="flex items-center gap-1 text-[11px] font-medium text-slate-500 dark:text-slate-400">
                  <Package class="h-3.5 w-3.5" /> Satış
                </p>
                <p class="mt-1 font-display tabular-nums text-lg font-bold text-slate-900 dark:text-white">
                  {{ fmtNum(brand.totalSales) }}
                </p>
              </div>
              <div class="rounded-xl border border-slate-200/80 bg-slate-50/70 p-3 dark:border-slate-800 dark:bg-slate-800/50">
                <p class="flex items-center gap-1 text-[11px] font-medium text-slate-500 dark:text-slate-400">
                  <Banknote class="h-3.5 w-3.5" /> Ciro
                </p>
                <p class="mt-1 font-display tabular-nums text-lg font-bold text-slate-900 dark:text-white">
                  {{ fmtShortCurrency(brand.totalRevenue) }}
                </p>
              </div>
              <div class="rounded-xl border border-slate-200/80 bg-slate-50/70 p-3 dark:border-slate-800 dark:bg-slate-800/50">
                <p class="flex items-center gap-1 text-[11px] font-medium text-slate-500 dark:text-slate-400">
                  <TrendingUp class="h-3.5 w-3.5" /> Brüt Kâr
                </p>
                <p class="mt-1 font-display tabular-nums text-lg font-bold text-emerald-600 dark:text-emerald-400">
                  {{ fmtShortCurrency(brand.totalProfit) }}
                </p>
              </div>
              <div class="rounded-xl border border-slate-200/80 bg-slate-50/70 p-3 dark:border-slate-800 dark:bg-slate-800/50">
                <p class="text-[11px] font-medium text-slate-500 dark:text-slate-400">Envanter</p>
                <p class="mt-1 font-display tabular-nums text-lg font-bold text-slate-900 dark:text-white">
                  {{ fmtNum(brand.totalInv) }}
                </p>
              </div>
            </div>

            <!-- Grafik -->
            <div class="rounded-xl border border-slate-200/80 p-4 dark:border-slate-800">
              <h3 class="mb-2 text-xs font-bold uppercase tracking-wider text-slate-500 dark:text-slate-400">
                En Çok Satan Ürünler ({{ s1 }} vs {{ s2 }})
              </h3>
              <div class="h-56 w-full">
                <Bar :data="topChartData" :options="chartOptions" />
              </div>
            </div>

            <!-- SKU Tablosu -->
            <div>
              <h3 class="mb-3 text-xs font-bold uppercase tracking-wider text-slate-500 dark:text-slate-400">
                Tüm Marka Ürünleri ({{ sortedProducts.length }})
              </h3>
              <div class="overflow-x-auto rounded-xl border border-slate-200/80 dark:border-slate-800">
                <table class="w-full text-left text-xs">
                  <thead class="bg-slate-50 text-[11px] font-semibold uppercase tracking-wide text-slate-500 dark:bg-slate-800/80 dark:text-slate-400">
                    <tr>
                      <th class="px-3 py-2.5">Ürün Adı</th>
                      <th class="px-2 py-2.5 text-right">Fiyat</th>
                      <th class="px-2 py-2.5 text-right">{{ s1 }}</th>
                      <th class="px-2 py-2.5 text-right">{{ s2 }}</th>
                      <th class="px-2 py-2.5 text-right">Top. Satış</th>
                      <th class="px-2 py-2.5 text-right">Top. Stok</th>
                      <th class="px-2 py-2.5 text-right">Süre</th>
                    </tr>
                  </thead>
                  <tbody class="divide-y divide-slate-100 dark:divide-slate-800">
                    <tr
                      v-for="p in sortedProducts"
                      :key="p.id"
                      class="hover:bg-slate-50/80 dark:hover:bg-slate-800/40"
                    >
                      <td class="px-3 py-2.5 font-medium text-slate-800 dark:text-slate-200">
                        <div class="flex items-center gap-1.5">
                          <span>{{ p.name }}</span>
                          <AlertTriangle
                            v-if="p.hasNegativeStock"
                            class="h-3.5 w-3.5 shrink-0 text-rose-500"
                            title="Negatif Stok"
                          />
                          <ArrowLeftRight
                            v-if="p.transfer"
                            class="h-3.5 w-3.5 shrink-0 text-amber-500"
                            :title="`Transfer önerisi: ${p.transfer.fromLabel} → ${p.transfer.toLabel} (${p.transfer.qty} adet)`"
                          />
                        </div>
                        <span class="text-[10px] text-slate-400">
                          Alış {{ fmtCurrency(p.cost) }} · Marj {{ fmtPct(p.marginPct) }}
                        </span>
                      </td>
                      <td class="tabular-nums px-2 py-2.5 text-right font-medium text-slate-700 dark:text-slate-300">
                        {{ fmtCurrency(p.price) }}
                      </td>
                      <td class="tabular-nums px-2 py-2.5 text-right">
                        <div v-if="p.uHas">
                          <span class="font-semibold text-indigo-600 dark:text-indigo-400">{{ fmtNum(p.uSales) }}</span>
                          <span class="mx-0.5 text-slate-300">/</span>
                          <span :class="p.uInv < 0 ? 'font-bold text-rose-600 dark:text-rose-400' : 'text-slate-500 dark:text-slate-400'">
                            {{ fmtNum(p.uInv) }}
                          </span>
                        </div>
                        <span v-else class="text-slate-300 dark:text-slate-600">—</span>
                      </td>
                      <td class="tabular-nums px-2 py-2.5 text-right">
                        <div v-if="p.aHas">
                          <span class="font-semibold text-teal-600 dark:text-teal-400">{{ fmtNum(p.aSales) }}</span>
                          <span class="mx-0.5 text-slate-300">/</span>
                          <span :class="p.aInv < 0 ? 'font-bold text-rose-600 dark:text-rose-400' : 'text-slate-500 dark:text-slate-400'">
                            {{ fmtNum(p.aInv) }}
                          </span>
                        </div>
                        <span v-else class="text-slate-300 dark:text-slate-600">—</span>
                      </td>
                      <td class="tabular-nums px-2 py-2.5 text-right font-bold text-slate-900 dark:text-white">
                        {{ fmtNum(p.totalSales) }}
                      </td>
                      <td
                        class="tabular-nums px-2 py-2.5 text-right font-semibold"
                        :class="p.totalInv < 0 ? 'text-rose-600 dark:text-rose-400' : 'text-slate-700 dark:text-slate-300'"
                      >
                        {{ fmtNum(p.totalInv) }}
                      </td>
                      <td class="tabular-nums px-2 py-2.5 text-right text-slate-500 dark:text-slate-400">
                        {{ fmtDays(p.daysOfStock) }}
                      </td>
                    </tr>
                  </tbody>
                </table>
              </div>
            </div>
          </div>
        </aside>
      </Transition>
    </div>
  </Transition>
</template>
