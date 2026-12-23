<script setup>
import { ref, computed } from 'vue'
import { Bar, Doughnut } from 'vue-chartjs'
import {
  Chart as ChartJS,
  Title,
  Tooltip,
  Legend,
  BarElement,
  ArcElement,
  CategoryScale,
  LinearScale,
} from 'chart.js'
import {
  ShoppingBag,
  Banknote,
  TrendingUp,
  Package,
  Gauge,
  AlertTriangle,
  ArrowLeftRight,
  PackageX,
  ArrowUpRight,
  Store,
} from 'lucide-vue-next'
import {
  fmtNum,
  fmtCurrencyInt,
  fmtShortCurrency,
  fmtPct,
  fmtDays,
} from '../utils/format'

ChartJS.register(Title, Tooltip, Legend, BarElement, ArcElement, CategoryScale, LinearScale)

const props = defineProps({
  summary: { type: Object, required: true },
  brands: { type: Array, required: true },
  products: { type: Array, required: true },
  stores: { type: Array, required: true },
  periodDays: { type: Number, default: 7 },
  isDark: { type: Boolean, default: false },
})

const emit = defineEmits(['navigate', 'select-brand', 'open-alerts'])

const brandMetric = ref('sales') // 'sales' | 'revenue' | 'profit'

const store1 = computed(() => props.stores[0] || { code: '3401', name: 'Ümraniye Mağazası', shortName: 'Ümraniye' })
const store2 = computed(() => props.stores[1] || { code: '3402', name: 'Avcılar Mağazası', shortName: 'Avcılar' })

const gridColor = computed(() => (props.isDark ? 'rgba(148, 163, 184, 0.12)' : 'rgba(15, 23, 42, 0.06)'))
const tickColor = computed(() => (props.isDark ? '#94A3B8' : '#64748B'))
const legendColor = computed(() => (props.isDark ? '#CBD5E1' : '#334155'))

const topBrandsSorted = computed(() => {
  const list = [...props.brands]
  if (brandMetric.value === 'revenue') return list.sort((a, b) => b.totalRevenue - a.totalRevenue).slice(0, 12)
  if (brandMetric.value === 'profit') return list.sort((a, b) => b.totalProfit - a.totalProfit).slice(0, 12)
  return list.sort((a, b) => b.totalSales - a.totalSales).slice(0, 12)
})

const brandChartData = computed(() => {
  const key1 = brandMetric.value === 'revenue' ? 'uRevenue' : brandMetric.value === 'profit' ? 'uProfit' : 'uSales'
  const key2 = brandMetric.value === 'revenue' ? 'aRevenue' : brandMetric.value === 'profit' ? 'aProfit' : 'aSales'
  return {
    labels: topBrandsSorted.value.map((b) => b.brand),
    datasets: [
      {
        label: `${store1.value.shortName} (${store1.value.code})`,
        data: topBrandsSorted.value.map((b) => Math.round(b[key1])),
        backgroundColor: '#4F46E5',
        hoverBackgroundColor: '#4338CA',
        borderRadius: 6,
        borderSkipped: false,
        maxBarThickness: 28,
      },
      {
        label: `${store2.value.shortName} (${store2.value.code})`,
        data: topBrandsSorted.value.map((b) => Math.round(b[key2])),
        backgroundColor: '#0D9488',
        hoverBackgroundColor: '#0F766E',
        borderRadius: 6,
        borderSkipped: false,
        maxBarThickness: 28,
      },
    ],
  }
})

const brandChartOptions = computed(() => ({
  responsive: true,
  maintainAspectRatio: false,
  interaction: { mode: 'index', intersect: false },
  onClick: (_e, elements) => {
    if (elements.length > 0) {
      const idx = elements[0].index
      const brand = topBrandsSorted.value[idx]
      if (brand) emit('select-brand', brand.brand)
    }
  },
  plugins: {
    legend: {
      position: 'top',
      align: 'end',
      labels: {
        color: legendColor.value,
        usePointStyle: true,
        pointStyle: 'circle',
        boxWidth: 8,
        font: { size: 12, weight: '600' },
      },
    },
    tooltip: {
      backgroundColor: props.isDark ? '#1E293B' : '#0F172A',
      titleFont: { size: 12, weight: '700' },
      bodyFont: { size: 12 },
      padding: 12,
      cornerRadius: 10,
      callbacks: {
        label: (ctx) => {
          const val = ctx.parsed.y
          if (brandMetric.value === 'sales') return ` ${ctx.dataset.label}: ${fmtNum(val)} adet`
          return ` ${ctx.dataset.label}: ${fmtCurrencyInt(val)}`
        },
        footer: (items) => {
          const sum = items.reduce((acc, it) => acc + it.parsed.y, 0)
          return brandMetric.value === 'sales'
            ? `Toplam: ${fmtNum(sum)} adet`
            : `Toplam: ${fmtCurrencyInt(sum)}`
        },
      },
    },
  },
  scales: {
    x: {
      grid: { display: false },
      ticks: {
        color: tickColor.value,
        font: { size: 11, weight: '500' },
        maxRotation: 35,
        minRotation: 0,
      },
    },
    y: {
      grid: { color: gridColor.value },
      border: { display: false },
      ticks: {
        color: tickColor.value,
        font: { size: 11 },
        callback: (val) =>
          brandMetric.value === 'sales' ? fmtNum(val) : fmtShortCurrency(val),
      },
    },
  },
}))

const storeDoughnutData = computed(() => ({
  labels: [
    `${store1.value.shortName} (${store1.value.code})`,
    `${store2.value.shortName} (${store2.value.code})`,
  ],
  datasets: [
    {
      data: [props.summary.uSales, props.summary.aSales],
      backgroundColor: ['#4F46E5', '#0D9488'],
      hoverOffset: 6,
      borderWidth: 0,
    },
  ],
}))

const storeDoughnutOptions = computed(() => ({
  responsive: true,
  maintainAspectRatio: false,
  cutout: '72%',
  plugins: {
    legend: { display: false },
    tooltip: {
      backgroundColor: props.isDark ? '#1E293B' : '#0F172A',
      padding: 10,
      cornerRadius: 10,
      callbacks: {
        label: (ctx) => {
          const val = ctx.parsed
          const pct = props.summary.totalSales > 0 ? (val / props.summary.totalSales) * 100 : 0
          return ` ${ctx.label}: ${fmtNum(val)} adet (${fmtPct(pct)})`
        },
      },
    },
  },
}))

const topProducts = computed(() =>
  [...props.products].sort((a, b) => b.totalSales - a.totalSales).slice(0, 10)
)

const topProductsChartData = computed(() => ({
  labels: topProducts.value.map((p) => (p.name.length > 32 ? p.name.slice(0, 31) + '…' : p.name)),
  datasets: [
    {
      label: store1.value.shortName,
      data: topProducts.value.map((p) => p.uSales),
      backgroundColor: '#4F46E5',
      borderRadius: 4,
      barThickness: 14,
    },
    {
      label: store2.value.shortName,
      data: topProducts.value.map((p) => p.aSales),
      backgroundColor: '#0D9488',
      borderRadius: 4,
      barThickness: 14,
    },
  ],
}))

const topProductsChartOptions = computed(() => ({
  indexAxis: 'y',
  responsive: true,
  maintainAspectRatio: false,
  plugins: {
    legend: {
      position: 'top',
      align: 'end',
      labels: {
        color: legendColor.value,
        usePointStyle: true,
        pointStyle: 'circle',
        boxWidth: 8,
        font: { size: 11, weight: '600' },
      },
    },
    tooltip: {
      backgroundColor: props.isDark ? '#1E293B' : '#0F172A',
      padding: 10,
      cornerRadius: 10,
      callbacks: {
        title: (items) => {
          const idx = items[0]?.dataIndex ?? 0
          return topProducts.value[idx]?.name || ''
        },
        label: (ctx) => ` ${ctx.dataset.label}: ${fmtNum(ctx.parsed.x)} adet`,
      },
    },
  },
  scales: {
    x: {
      stacked: true,
      grid: { color: gridColor.value },
      border: { display: false },
      ticks: { color: tickColor.value, font: { size: 11 } },
    },
    y: {
      stacked: true,
      grid: { display: false },
      ticks: { color: tickColor.value, font: { size: 11, weight: '500' } },
    },
  },
}))

const topProfitBrands = computed(() =>
  [...props.brands].sort((a, b) => b.totalProfit - a.totalProfit).slice(0, 8)
)

const profitChartData = computed(() => ({
  labels: topProfitBrands.value.map((b) => b.brand),
  datasets: [
    {
      label: 'Brüt Kâr (₺)',
      data: topProfitBrands.value.map((b) => Math.round(b.totalProfit)),
      backgroundColor: topProfitBrands.value.map((_, i) =>
        i === 0 ? '#10B981' : i < 3 ? '#34D399' : '#6EE7B7'
      ),
      borderRadius: 6,
      maxBarThickness: 32,
    },
  ],
}))

const profitChartOptions = computed(() => ({
  responsive: true,
  maintainAspectRatio: false,
  onClick: (_e, elements) => {
    if (elements.length > 0) {
      const brand = topProfitBrands.value[elements[0].index]
      if (brand) emit('select-brand', brand.brand)
    }
  },
  plugins: {
    legend: { display: false },
    tooltip: {
      backgroundColor: props.isDark ? '#1E293B' : '#0F172A',
      padding: 10,
      cornerRadius: 10,
      callbacks: {
        label: (ctx) => {
          const b = topProfitBrands.value[ctx.dataIndex]
          return [
            ` Brüt Kâr: ${fmtCurrencyInt(ctx.parsed.y)}`,
            ` Kâr Marjı: ${fmtPct(b?.marginPct || 0)}`,
          ]
        },
      },
    },
  },
  scales: {
    x: {
      grid: { display: false },
      ticks: { color: tickColor.value, font: { size: 11, weight: '500' } },
    },
    y: {
      grid: { color: gridColor.value },
      border: { display: false },
      ticks: {
        color: tickColor.value,
        font: { size: 11 },
        callback: (val) => fmtShortCurrency(val),
      },
    },
  },
}))

const kpiCards = computed(() => [
  {
    label: `Toplam Satış (${props.periodDays} Gün)`,
    value: `${fmtNum(props.summary.totalSales)}`,
    suffix: 'adet',
    sub: `Günlük ort. ${fmtNum(props.summary.dailySales)} adet`,
    icon: ShoppingBag,
    iconBg: 'bg-indigo-50 text-indigo-600 dark:bg-indigo-500/15 dark:text-indigo-400',
  },
  {
    label: 'Tahmini Ciro',
    value: fmtShortCurrency(props.summary.totalRevenue),
    sub: `Ort. satış fiyatı ${fmtCurrencyInt(props.summary.avgBasketPrice)}`,
    title: fmtCurrencyInt(props.summary.totalRevenue),
    icon: Banknote,
    iconBg: 'bg-emerald-50 text-emerald-600 dark:bg-emerald-500/15 dark:text-emerald-400',
  },
  {
    label: 'Brüt Kâr & Marj',
    value: fmtShortCurrency(props.summary.totalProfit),
    badge: fmtPct(props.summary.marginPct),
    sub: `Maliyet üstü kârlı ${props.summary.activeSkuCount} SKU`,
    title: fmtCurrencyInt(props.summary.totalProfit),
    icon: TrendingUp,
    iconBg: 'bg-teal-50 text-teal-600 dark:bg-teal-500/15 dark:text-teal-400',
  },
  {
    label: 'Toplam Envanter',
    value: fmtNum(props.summary.totalInv),
    suffix: 'adet',
    sub: `Maliyet değeri ${fmtShortCurrency(props.summary.totalStockCost)}`,
    icon: Package,
    iconBg: 'bg-sky-50 text-sky-600 dark:bg-sky-500/15 dark:text-sky-400',
  },
  {
    label: 'Satış Hızı (Sell-Through)',
    value: fmtPct(props.summary.sellThroughPct),
    sub: `Mevcut stok ~${fmtDays(props.summary.daysOfStock)} yeterli`,
    icon: Gauge,
    iconBg: 'bg-violet-50 text-violet-600 dark:bg-violet-500/15 dark:text-violet-400',
  },
  {
    label: 'Negatif Stoklu SKU',
    value: `${props.summary.negativeCount}`,
    suffix: 'ürün',
    sub: `${store1.value.shortName}: ${props.summary.uNegativeCount} · ${store2.value.shortName}: ${props.summary.aNegativeCount}`,
    icon: AlertTriangle,
    iconBg: 'bg-rose-50 text-rose-600 dark:bg-rose-500/15 dark:text-rose-400',
    alert: props.summary.negativeCount > 0,
    click: () => emit('open-alerts', 'negative'),
  },
])
</script>

<template>
  <div class="space-y-6">
    <!-- KPI Kartları -->
    <section class="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-3 2xl:grid-cols-6">
      <div
        v-for="card in kpiCards"
        :key="card.label"
        :title="card.title || ''"
        @click="card.click && card.click()"
        :class="[
          'group relative overflow-hidden rounded-2xl border bg-white p-5 transition-all duration-200 dark:bg-slate-900/90',
          card.alert
            ? 'border-rose-200 hover:border-rose-300 dark:border-rose-500/30 dark:hover:border-rose-500/50'
            : 'border-slate-200/80 hover:border-slate-300 dark:border-slate-800 dark:hover:border-slate-700',
          card.click ? 'cursor-pointer hover:-translate-y-0.5 hover:shadow-md' : 'hover:shadow-sm',
        ]"
      >
        <div class="flex items-start justify-between gap-3">
          <div class="min-w-0">
            <p class="truncate text-xs font-medium text-slate-500 dark:text-slate-400">
              {{ card.label }}
            </p>
            <div class="mt-2 flex items-baseline gap-1.5">
              <span
                class="font-display tabular-nums text-2xl font-bold tracking-tight"
                :class="card.alert ? 'text-rose-600 dark:text-rose-400' : 'text-slate-900 dark:text-white'"
              >
                {{ card.value }}
              </span>
              <span v-if="card.suffix" class="text-xs font-medium text-slate-400">
                {{ card.suffix }}
              </span>
              <span
                v-if="card.badge"
                class="ml-1 inline-flex items-center rounded-full bg-emerald-50 px-2 py-0.5 text-[11px] font-semibold text-emerald-700 dark:bg-emerald-500/15 dark:text-emerald-400"
              >
                {{ card.badge }}
              </span>
            </div>
          </div>
          <div
            :class="[
              'flex h-10 w-10 shrink-0 items-center justify-center rounded-xl transition-transform group-hover:scale-105',
              card.iconBg,
            ]"
          >
            <component :is="card.icon" class="h-5 w-5" />
          </div>
        </div>
        <p class="mt-2.5 truncate text-xs text-slate-500 dark:text-slate-400">
          {{ card.sub }}
        </p>
      </div>
    </section>

    <!-- Mağaza Karşılaştırma & Dağılım -->
    <section class="grid grid-cols-1 gap-4 lg:grid-cols-3">
      <!-- Sol 2 Kolon: Mağaza Karşılaştırma Paneli -->
      <div
        class="rounded-2xl border border-slate-200/80 bg-white p-6 lg:col-span-2 dark:border-slate-800 dark:bg-slate-900/90"
      >
        <div class="mb-5 flex flex-wrap items-center justify-between gap-2">
          <div>
            <h2 class="font-display text-base font-bold text-slate-900 dark:text-white">
              Mağaza Performans Karşılaştırması
            </h2>
            <p class="text-xs text-slate-500 dark:text-slate-400">
              {{ store1.shortName }} ({{ store1.code }}) ve {{ store2.shortName }} ({{ store2.code }}) şubelerinin satış, ciro ve stok dengesi
            </p>
          </div>
          <div class="flex items-center gap-3 text-xs font-semibold">
            <span class="flex items-center gap-1.5 text-slate-700 dark:text-slate-300">
              <span class="h-2.5 w-2.5 rounded-full bg-indigo-600"></span>
              {{ store1.shortName }}
            </span>
            <span class="flex items-center gap-1.5 text-slate-700 dark:text-slate-300">
              <span class="h-2.5 w-2.5 rounded-full bg-teal-600"></span>
              {{ store2.shortName }}
            </span>
          </div>
        </div>

        <div class="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <!-- Ümraniye Kartı -->
          <div
            class="rounded-xl border border-indigo-100 bg-gradient-to-br from-indigo-50/70 to-white p-4 dark:border-indigo-500/20 dark:from-indigo-500/10 dark:to-slate-900"
          >
            <div class="flex items-center justify-between">
              <div class="flex items-center gap-2">
                <div class="flex h-8 w-8 items-center justify-center rounded-lg bg-indigo-600 text-white">
                  <Store class="h-4 w-4" />
                </div>
                <div>
                  <p class="text-sm font-bold text-slate-900 dark:text-white">{{ store1.name }}</p>
                  <p class="text-[11px] font-medium text-indigo-600 dark:text-indigo-400">Kod: {{ store1.code }}</p>
                </div>
              </div>
              <span class="rounded-full bg-indigo-600/10 px-2.5 py-1 text-xs font-bold text-indigo-700 dark:bg-indigo-500/20 dark:text-indigo-300">
                {{ fmtPct(summary.uSalesSharePct) }}
              </span>
            </div>
            <div class="mt-4 grid grid-cols-3 gap-2 text-xs">
              <div>
                <p class="text-slate-500 dark:text-slate-400">Satış</p>
                <p class="mt-0.5 tabular-nums text-sm font-bold text-slate-900 dark:text-white">
                  {{ fmtNum(summary.uSales) }}
                </p>
              </div>
              <div>
                <p class="text-slate-500 dark:text-slate-400">Ciro</p>
                <p class="mt-0.5 tabular-nums text-sm font-bold text-slate-900 dark:text-white">
                  {{ fmtShortCurrency(summary.uRevenue) }}
                </p>
              </div>
              <div>
                <p class="text-slate-500 dark:text-slate-400">Envanter</p>
                <p class="mt-0.5 tabular-nums text-sm font-bold text-slate-900 dark:text-white">
                  {{ fmtNum(summary.uInv) }}
                </p>
              </div>
            </div>
            <div class="mt-3 flex items-center justify-between border-t border-indigo-100/80 pt-2.5 text-[11px] dark:border-indigo-500/15">
              <span class="text-slate-500 dark:text-slate-400">
                Sell-Through: <strong class="text-slate-700 dark:text-slate-200">{{ fmtPct(summary.uSellThroughPct) }}</strong>
              </span>
              <span class="font-semibold text-rose-600 dark:text-rose-400">
                {{ summary.uNegativeCount }} negatif SKU
              </span>
            </div>
          </div>

          <!-- Avcılar Kartı -->
          <div
            class="rounded-xl border border-teal-100 bg-gradient-to-br from-teal-50/70 to-white p-4 dark:border-teal-500/20 dark:from-teal-500/10 dark:to-slate-900"
          >
            <div class="flex items-center justify-between">
              <div class="flex items-center gap-2">
                <div class="flex h-8 w-8 items-center justify-center rounded-lg bg-teal-600 text-white">
                  <Store class="h-4 w-4" />
                </div>
                <div>
                  <p class="text-sm font-bold text-slate-900 dark:text-white">{{ store2.name }}</p>
                  <p class="text-[11px] font-medium text-teal-600 dark:text-teal-400">Kod: {{ store2.code }}</p>
                </div>
              </div>
              <span class="rounded-full bg-teal-600/10 px-2.5 py-1 text-xs font-bold text-teal-700 dark:bg-teal-500/20 dark:text-teal-300">
                {{ fmtPct(summary.aSalesSharePct) }}
              </span>
            </div>
            <div class="mt-4 grid grid-cols-3 gap-2 text-xs">
              <div>
                <p class="text-slate-500 dark:text-slate-400">Satış</p>
                <p class="mt-0.5 tabular-nums text-sm font-bold text-slate-900 dark:text-white">
                  {{ fmtNum(summary.aSales) }}
                </p>
              </div>
              <div>
                <p class="text-slate-500 dark:text-slate-400">Ciro</p>
                <p class="mt-0.5 tabular-nums text-sm font-bold text-slate-900 dark:text-white">
                  {{ fmtShortCurrency(summary.aRevenue) }}
                </p>
              </div>
              <div>
                <p class="text-slate-500 dark:text-slate-400">Envanter</p>
                <p class="mt-0.5 tabular-nums text-sm font-bold text-slate-900 dark:text-white">
                  {{ fmtNum(summary.aInv) }}
                </p>
              </div>
            </div>
            <div class="mt-3 flex items-center justify-between border-t border-teal-100/80 pt-2.5 text-[11px] dark:border-teal-500/15">
              <span class="text-slate-500 dark:text-slate-400">
                Sell-Through: <strong class="text-slate-700 dark:text-slate-200">{{ fmtPct(summary.aSellThroughPct) }}</strong>
              </span>
              <span class="font-semibold text-rose-600 dark:text-rose-400">
                {{ summary.aNegativeCount }} negatif SKU
              </span>
            </div>
          </div>
        </div>

        <!-- Karşılaştırmalı Pay Çubukları -->
        <div class="mt-5 space-y-3">
          <div>
            <div class="mb-1 flex justify-between text-[11px] font-medium text-slate-500 dark:text-slate-400">
              <span>Satış Adedi Payı ({{ store1.shortName }} {{ fmtPct(summary.uSalesSharePct) }})</span>
              <span>{{ fmtNum(summary.aSales) }} adet ({{ fmtPct(summary.aSalesSharePct) }})</span>
            </div>
            <div class="flex h-2.5 overflow-hidden rounded-full bg-slate-100 dark:bg-slate-800">
              <div class="bg-indigo-600 transition-all duration-500" :style="{ width: summary.uSalesSharePct + '%' }"></div>
              <div class="bg-teal-600 transition-all duration-500" :style="{ width: summary.aSalesSharePct + '%' }"></div>
            </div>
          </div>
          <div>
            <div class="mb-1 flex justify-between text-[11px] font-medium text-slate-500 dark:text-slate-400">
              <span>Ciro Payı ({{ store1.shortName }} {{ fmtPct(summary.uRevSharePct) }})</span>
              <span>{{ fmtShortCurrency(summary.aRevenue) }} ({{ fmtPct(summary.aRevSharePct) }})</span>
            </div>
            <div class="flex h-2.5 overflow-hidden rounded-full bg-slate-100 dark:bg-slate-800">
              <div class="bg-indigo-500 transition-all duration-500" :style="{ width: summary.uRevSharePct + '%' }"></div>
              <div class="bg-teal-500 transition-all duration-500" :style="{ width: summary.aRevSharePct + '%' }"></div>
            </div>
          </div>
          <div>
            <div class="mb-1 flex justify-between text-[11px] font-medium text-slate-500 dark:text-slate-400">
              <span>Envanter Payı ({{ store1.shortName }} {{ fmtPct(summary.uInvSharePct) }})</span>
              <span>{{ fmtNum(summary.aInv) }} adet ({{ fmtPct(summary.aInvSharePct) }})</span>
            </div>
            <div class="flex h-2.5 overflow-hidden rounded-full bg-slate-100 dark:bg-slate-800">
              <div class="bg-indigo-400 transition-all duration-500" :style="{ width: summary.uInvSharePct + '%' }"></div>
              <div class="bg-teal-400 transition-all duration-500" :style="{ width: summary.aInvSharePct + '%' }"></div>
            </div>
          </div>
        </div>
      </div>

      <!-- Sağ 1 Kolon: Doughnut + Özet -->
      <div
        class="flex flex-col justify-between rounded-2xl border border-slate-200/80 bg-white p-6 dark:border-slate-800 dark:bg-slate-900/90"
      >
        <div>
          <h2 class="font-display text-base font-bold text-slate-900 dark:text-white">
            Satış Dağılımı
          </h2>
          <p class="text-xs text-slate-500 dark:text-slate-400">Şubelere göre toplam satış payı</p>
        </div>
        <div class="relative mx-auto my-4 h-48 w-48">
          <Doughnut :data="storeDoughnutData" :options="storeDoughnutOptions" />
          <div class="pointer-events-none absolute inset-0 flex flex-col items-center justify-center">
            <span class="text-[11px] font-medium text-slate-400">Toplam</span>
            <span class="font-display tabular-nums text-xl font-extrabold text-slate-900 dark:text-white">
              {{ fmtNum(summary.totalSales) }}
            </span>
            <span class="text-[11px] text-slate-500">adet</span>
          </div>
        </div>
        <div class="space-y-2 border-t border-slate-100 pt-3 dark:border-slate-800">
          <div class="flex items-center justify-between text-xs">
            <span class="flex items-center gap-2 text-slate-600 dark:text-slate-300">
              <span class="h-2.5 w-2.5 rounded-full bg-indigo-600"></span>
              {{ store1.shortName }}
            </span>
            <span class="tabular-nums font-bold text-slate-900 dark:text-white">
              {{ fmtNum(summary.uSales) }} <span class="font-normal text-slate-400">({{ fmtPct(summary.uSalesSharePct) }})</span>
            </span>
          </div>
          <div class="flex items-center justify-between text-xs">
            <span class="flex items-center gap-2 text-slate-600 dark:text-slate-300">
              <span class="h-2.5 w-2.5 rounded-full bg-teal-600"></span>
              {{ store2.shortName }}
            </span>
            <span class="tabular-nums font-bold text-slate-900 dark:text-white">
              {{ fmtNum(summary.aSales) }} <span class="font-normal text-slate-400">({{ fmtPct(summary.aSalesSharePct) }})</span>
            </span>
          </div>
        </div>
      </div>
    </section>

    <!-- Hızlı Aksiyon Uyarı Kartları -->
    <section class="grid grid-cols-1 gap-4 md:grid-cols-3">
      <button
        @click="emit('open-alerts', 'negative')"
        class="group flex items-center justify-between rounded-2xl border border-rose-200/80 bg-rose-50/50 p-4 text-left transition-all hover:border-rose-300 hover:bg-rose-50 dark:border-rose-500/25 dark:bg-rose-500/5 dark:hover:bg-rose-500/10"
      >
        <div class="flex items-center gap-3.5">
          <div class="flex h-11 w-11 shrink-0 items-center justify-center rounded-xl bg-rose-100 text-rose-600 dark:bg-rose-500/20 dark:text-rose-400">
            <AlertTriangle class="h-5 w-5" />
          </div>
          <div>
            <p class="text-xs font-semibold text-rose-700 dark:text-rose-400">Negatif Stok Uyarısı</p>
            <p class="font-display tabular-nums text-lg font-bold text-slate-900 dark:text-white">
              {{ summary.negativeCount }} ürün
            </p>
            <p class="text-[11px] text-slate-500 dark:text-slate-400">Sayım / fatura girişi kontrolü gerekli</p>
          </div>
        </div>
        <ArrowUpRight class="h-5 w-5 text-rose-400 transition-transform group-hover:translate-x-0.5 group-hover:-translate-y-0.5" />
      </button>

      <button
        @click="emit('open-alerts', 'transfer')"
        class="group flex items-center justify-between rounded-2xl border border-amber-200/80 bg-amber-50/50 p-4 text-left transition-all hover:border-amber-300 hover:bg-amber-50 dark:border-amber-500/25 dark:bg-amber-500/5 dark:hover:bg-amber-500/10"
      >
        <div class="flex items-center gap-3.5">
          <div class="flex h-11 w-11 shrink-0 items-center justify-center rounded-xl bg-amber-100 text-amber-600 dark:bg-amber-500/20 dark:text-amber-400">
            <ArrowLeftRight class="h-5 w-5" />
          </div>
          <div>
            <p class="text-xs font-semibold text-amber-700 dark:text-amber-400">Transfer Önerileri</p>
            <p class="font-display tabular-nums text-lg font-bold text-slate-900 dark:text-white">
              {{ summary.transferCount }} fırsat
            </p>
            <p class="text-[11px] text-slate-500 dark:text-slate-400">Şubeler arası otomatik stok dengeleme</p>
          </div>
        </div>
        <ArrowUpRight class="h-5 w-5 text-amber-400 transition-transform group-hover:translate-x-0.5 group-hover:-translate-y-0.5" />
      </button>

      <button
        @click="emit('open-alerts', 'dead')"
        class="group flex items-center justify-between rounded-2xl border border-slate-200/80 bg-slate-50/70 p-4 text-left transition-all hover:border-slate-300 hover:bg-slate-100/80 dark:border-slate-700/80 dark:bg-slate-800/40 dark:hover:bg-slate-800/70"
      >
        <div class="flex items-center gap-3.5">
          <div class="flex h-11 w-11 shrink-0 items-center justify-center rounded-xl bg-slate-200/80 text-slate-600 dark:bg-slate-700 dark:text-slate-300">
            <PackageX class="h-5 w-5" />
          </div>
          <div>
            <p class="text-xs font-semibold text-slate-600 dark:text-slate-300">Hareketsiz (Atıl) Stok</p>
            <p class="font-display tabular-nums text-lg font-bold text-slate-900 dark:text-white">
              {{ summary.deadStockCount }} ürün
            </p>
            <p class="text-[11px] text-slate-500 dark:text-slate-400">
              Bağlı maliyet: {{ fmtShortCurrency(summary.deadStockCost) }}
            </p>
          </div>
        </div>
        <ArrowUpRight class="h-5 w-5 text-slate-400 transition-transform group-hover:translate-x-0.5 group-hover:-translate-y-0.5" />
      </button>
    </section>

    <!-- Ana Grafik: Top 12 Marka Karşılaştırma -->
    <section
      class="rounded-2xl border border-slate-200/80 bg-white p-6 dark:border-slate-800 dark:bg-slate-900/90"
    >
      <div class="mb-5 flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 class="font-display text-base font-bold text-slate-900 dark:text-white">
            En İyi 12 Marka · Mağaza Karşılaştırması
          </h2>
          <p class="text-xs text-slate-500 dark:text-slate-400">
            Herhangi bir marka sütununa tıklayarak ürün detaylarını açabilirsiniz
          </p>
        </div>
        <div class="inline-flex rounded-xl bg-slate-100 p-1 dark:bg-slate-800">
          <button
            v-for="opt in [
              { id: 'sales', label: 'Adet' },
              { id: 'revenue', label: 'Ciro (₺)' },
              { id: 'profit', label: 'Brüt Kâr (₺)' },
            ]"
            :key="opt.id"
            @click="brandMetric = opt.id"
            :class="[
              'rounded-lg px-3 py-1.5 text-xs font-semibold transition-all',
              brandMetric === opt.id
                ? 'bg-white text-slate-900 shadow-sm dark:bg-slate-700 dark:text-white'
                : 'text-slate-500 hover:text-slate-800 dark:text-slate-400 dark:hover:text-slate-200',
            ]"
          >
            {{ opt.label }}
          </button>
        </div>
      </div>
      <div class="h-80 w-full">
        <Bar :data="brandChartData" :options="brandChartOptions" />
      </div>
    </section>

    <!-- Alt Grafikler -->
    <section class="grid grid-cols-1 gap-4 xl:grid-cols-2">
      <!-- En Çok Satan 10 Ürün -->
      <div
        class="rounded-2xl border border-slate-200/80 bg-white p-6 dark:border-slate-800 dark:bg-slate-900/90"
      >
        <div class="mb-4 flex items-center justify-between">
          <div>
            <h2 class="font-display text-base font-bold text-slate-900 dark:text-white">
              En Çok Satan 10 Ürün
            </h2>
            <p class="text-xs text-slate-500 dark:text-slate-400">Yığılmış mağaza satış adedi</p>
          </div>
          <button
            @click="emit('navigate', 'products')"
            class="text-xs font-semibold text-indigo-600 hover:text-indigo-700 dark:text-indigo-400"
          >
            Tüm ürünler →
          </button>
        </div>
        <div class="h-80 w-full">
          <Bar :data="topProductsChartData" :options="topProductsChartOptions" />
        </div>
      </div>

      <!-- En Yüksek Brüt Kârlı 8 Marka -->
      <div
        class="rounded-2xl border border-slate-200/80 bg-white p-6 dark:border-slate-800 dark:bg-slate-900/90"
      >
        <div class="mb-4 flex items-center justify-between">
          <div>
            <h2 class="font-display text-base font-bold text-slate-900 dark:text-white">
              En Çok Kâr Getiren 8 Marka
            </h2>
            <p class="text-xs text-slate-500 dark:text-slate-400">
              (Satış Fiyatı − Alış Fiyatı) × Satış Adedi
            </p>
          </div>
          <button
            @click="emit('navigate', 'brands')"
            class="text-xs font-semibold text-indigo-600 hover:text-indigo-700 dark:text-indigo-400"
          >
            Tüm markalar →
          </button>
        </div>
        <div class="h-80 w-full">
          <Bar :data="profitChartData" :options="profitChartOptions" />
        </div>
      </div>
    </section>
  </div>
</template>
