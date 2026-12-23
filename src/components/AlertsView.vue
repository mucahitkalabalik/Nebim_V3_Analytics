<script setup>
import { ref, computed, watch } from 'vue'
import {
  AlertTriangle,
  ArrowLeftRight,
  PackageX,
  Clock,
  ArrowRight,
  Download,
} from 'lucide-vue-next'
import { fmtNum, fmtCurrencyInt, fmtDays, fmtShortCurrency } from '../utils/format'
import { exportProductsToExcel } from '../utils/excelParser'

const props = defineProps({
  products: { type: Array, required: true },
  stores: { type: Array, required: true },
  initialTab: { type: String, default: 'negative' },
})

const activeTab = ref(props.initialTab || 'negative')

watch(
  () => props.initialTab,
  (val) => {
    if (val) activeTab.value = val
  }
)

const s1 = computed(() => props.stores[0]?.shortName || 'Ümraniye')
const s2 = computed(() => props.stores[1]?.shortName || 'Avcılar')

const negativeItems = computed(() =>
  props.products
    .filter((p) => p.hasNegativeStock)
    .sort((a, b) => Math.min(a.uInv, a.aInv, a.totalInv) - Math.min(b.uInv, b.aInv, b.totalInv))
)

const transferItems = computed(() =>
  props.products
    .filter((p) => !!p.transfer)
    .sort((a, b) => {
      if (a.transfer.severity !== b.transfer.severity) {
        return a.transfer.severity === 'high' ? -1 : 1
      }
      return b.transfer.qty - a.transfer.qty
    })
)

const deadItems = computed(() =>
  props.products
    .filter((p) => p.isDeadStock)
    .sort((a, b) => b.totalStockCost - a.totalStockCost)
)

const criticalItems = computed(() =>
  props.products
    .filter((p) => p.isCriticalLow)
    .sort((a, b) => (a.daysOfStock ?? 999) - (b.daysOfStock ?? 999))
)

const totalDeadCost = computed(() =>
  deadItems.value.reduce((acc, p) => acc + p.totalStockCost, 0)
)

const totalTransferQty = computed(() =>
  transferItems.value.reduce((acc, p) => acc + p.transfer.qty, 0)
)

const tabs = computed(() => [
  {
    id: 'negative',
    label: 'Negatif Stoklar',
    count: negativeItems.value.length,
    icon: AlertTriangle,
    accent: 'text-rose-600 dark:text-rose-400',
  },
  {
    id: 'transfer',
    label: 'Transfer Önerileri',
    count: transferItems.value.length,
    icon: ArrowLeftRight,
    accent: 'text-amber-600 dark:text-amber-400',
  },
  {
    id: 'dead',
    label: 'Atıl Stok (0 Satış)',
    count: deadItems.value.length,
    icon: PackageX,
    accent: 'text-slate-600 dark:text-slate-300',
  },
  {
    id: 'critical',
    label: 'Tükenme Riski (≤21g)',
    count: criticalItems.value.length,
    icon: Clock,
    accent: 'text-indigo-600 dark:text-indigo-400',
  },
])

function exportCurrent() {
  const map = {
    negative: { list: negativeItems.value, name: 'nebim-negatif-stoklar.xlsx' },
    transfer: { list: transferItems.value, name: 'nebim-transfer-onerileri.xlsx' },
    dead: { list: deadItems.value, name: 'nebim-atil-stoklar.xlsx' },
    critical: { list: criticalItems.value, name: 'nebim-kritik-stoklar.xlsx' },
  }
  const target = map[activeTab.value]
  exportProductsToExcel(target.list, props.stores, target.name)
}
</script>

<template>
  <div class="space-y-4">
    <!-- Başlık & Alt Sekmeler -->
    <div
      class="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-slate-200/80 bg-white p-4 dark:border-slate-800 dark:bg-slate-900/90"
    >
      <div class="flex flex-wrap gap-2">
        <button
          v-for="t in tabs"
          :key="t.id"
          @click="activeTab = t.id"
          :class="[
            'inline-flex items-center gap-2 rounded-xl border px-3.5 py-2 text-xs font-semibold transition-all',
            activeTab === t.id
              ? 'border-indigo-600 bg-indigo-600 text-white shadow-sm'
              : 'border-slate-200 bg-slate-50 text-slate-700 hover:bg-slate-100 dark:border-slate-700 dark:bg-slate-800/70 dark:text-slate-200 dark:hover:bg-slate-800',
          ]"
        >
          <component :is="t.icon" class="h-4 w-4" :class="activeTab === t.id ? 'text-white' : t.accent" />
          <span>{{ t.label }}</span>
          <span
            class="tabular-nums rounded-full px-1.5 py-0.5 text-[10px]"
            :class="activeTab === t.id ? 'bg-white/20 text-white' : 'bg-slate-200/80 text-slate-700 dark:bg-slate-700 dark:text-slate-200'"
          >
            {{ t.count }}
          </span>
        </button>
      </div>

      <button
        @click="exportCurrent"
        class="inline-flex items-center gap-1.5 rounded-xl bg-emerald-600 px-3.5 py-2 text-xs font-semibold text-white transition hover:bg-emerald-700"
      >
        <Download class="h-3.5 w-3.5" />
        Bu Listeyi Excel İndir
      </button>
    </div>

    <!-- 1. Negatif Stoklar -->
    <div
      v-if="activeTab === 'negative'"
      class="overflow-hidden rounded-2xl border border-slate-200/80 bg-white dark:border-slate-800 dark:bg-slate-900/90"
    >
      <div class="border-b border-rose-100 bg-rose-50/60 px-5 py-3 text-xs text-rose-800 dark:border-rose-500/20 dark:bg-rose-500/10 dark:text-rose-200">
        <strong>{{ negativeItems.length }} üründe</strong> en az bir mağazada eksi envanter tespit edildi. Nebim V3'te alış irsaliyesi, şube transfer fişi veya sayım düzeltmesi önerilir.
      </div>
      <div class="overflow-x-auto">
        <table class="w-full text-left text-xs">
          <thead class="border-b border-slate-200 bg-slate-50 text-[11px] font-semibold uppercase tracking-wide text-slate-500 dark:border-slate-800 dark:bg-slate-800/60 dark:text-slate-400">
            <tr>
              <th class="px-4 py-3">Ürün / Marka</th>
              <th class="px-3 py-3 text-right">{{ s1 }} Satış</th>
              <th class="px-3 py-3 text-right">{{ s1 }} Stok</th>
              <th class="px-3 py-3 text-right">{{ s2 }} Satış</th>
              <th class="px-3 py-3 text-right">{{ s2 }} Stok</th>
              <th class="px-3 py-3 text-right">Toplam Stok</th>
              <th class="px-4 py-3 text-left">Durum</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 dark:divide-slate-800">
            <tr v-for="p in negativeItems" :key="p.id" class="hover:bg-rose-50/30 dark:hover:bg-slate-800/40">
              <td class="px-4 py-3">
                <p class="font-semibold text-slate-900 dark:text-white">{{ p.name }}</p>
                <p class="text-[10px] text-slate-400">{{ p.brand }}</p>
              </td>
              <td class="tabular-nums px-3 py-3 text-right text-slate-600 dark:text-slate-300">
                {{ p.uHas ? fmtNum(p.uSales) : '—' }}
              </td>
              <td
                class="tabular-nums px-3 py-3 text-right font-bold"
                :class="p.uInv < 0 ? 'text-rose-600 dark:text-rose-400' : 'text-emerald-600 dark:text-emerald-400'"
              >
                {{ p.uHas ? fmtNum(p.uInv) : '—' }}
              </td>
              <td class="tabular-nums px-3 py-3 text-right text-slate-600 dark:text-slate-300">
                {{ p.aHas ? fmtNum(p.aSales) : '—' }}
              </td>
              <td
                class="tabular-nums px-3 py-3 text-right font-bold"
                :class="p.aInv < 0 ? 'text-rose-600 dark:text-rose-400' : 'text-emerald-600 dark:text-emerald-400'"
              >
                {{ p.aHas ? fmtNum(p.aInv) : '—' }}
              </td>
              <td
                class="tabular-nums px-3 py-3 text-right font-bold"
                :class="p.totalInv < 0 ? 'text-rose-600 dark:text-rose-400' : 'text-slate-700 dark:text-slate-200'"
              >
                {{ fmtNum(p.totalInv) }}
              </td>
              <td class="px-4 py-3">
                <span
                  v-if="p.transfer"
                  class="inline-flex items-center gap-1 rounded-full bg-amber-100 px-2.5 py-0.5 text-[11px] font-semibold text-amber-800 dark:bg-amber-500/20 dark:text-amber-300"
                >
                  <ArrowLeftRight class="h-3 w-3" />
                  {{ p.transfer.fromLabel }} → {{ p.transfer.toLabel }} ({{ p.transfer.qty }})
                </span>
                <span
                  v-else
                  class="inline-flex items-center rounded-full bg-rose-100 px-2.5 py-0.5 text-[11px] font-semibold text-rose-700 dark:bg-rose-500/20 dark:text-rose-300"
                >
                  Sayım / İrsaliye Kontrol
                </span>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>

    <!-- 2. Transfer Önerileri -->
    <div
      v-if="activeTab === 'transfer'"
      class="overflow-hidden rounded-2xl border border-slate-200/80 bg-white dark:border-slate-800 dark:bg-slate-900/90"
    >
      <div class="border-b border-amber-100 bg-amber-50/60 px-5 py-3 text-xs text-amber-800 dark:border-amber-500/20 dark:bg-amber-500/10 dark:text-amber-200">
        Toplam <strong>{{ transferItems.length }} transfer fırsatı</strong> tespit edildi (toplam önerilen miktar: <strong>{{ fmtNum(totalTransferQty) }} adet</strong>). Negatif stoklu veya hızlı tükenen şubelere fazla stoku olan şubeden aktarım önerileri.
      </div>
      <div class="overflow-x-auto">
        <table class="w-full text-left text-xs">
          <thead class="border-b border-slate-200 bg-slate-50 text-[11px] font-semibold uppercase tracking-wide text-slate-500 dark:border-slate-800 dark:bg-slate-800/60 dark:text-slate-400">
            <tr>
              <th class="px-4 py-3">Ürün / Marka</th>
              <th class="px-3 py-3 text-center">Önerilen Yön</th>
              <th class="px-3 py-3 text-right">Önerilen Adet</th>
              <th class="px-3 py-3 text-right">{{ s1 }} (S / E)</th>
              <th class="px-3 py-3 text-right">{{ s2 }} (S / E)</th>
              <th class="px-4 py-3">Sebep</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 dark:divide-slate-800">
            <tr v-for="p in transferItems" :key="p.id" class="hover:bg-amber-50/30 dark:hover:bg-slate-800/40">
              <td class="px-4 py-3">
                <p class="font-semibold text-slate-900 dark:text-white">{{ p.name }}</p>
                <p class="text-[10px] text-slate-400">{{ p.brand }}</p>
              </td>
              <td class="px-3 py-3 text-center">
                <span class="inline-flex items-center gap-1.5 rounded-full bg-slate-100 px-3 py-1 text-[11px] font-bold dark:bg-slate-800">
                  <span :class="p.transfer.from === 'umraniye' ? 'text-indigo-600 dark:text-indigo-400' : 'text-teal-600 dark:text-teal-400'">
                    {{ p.transfer.fromLabel }}
                  </span>
                  <ArrowRight class="h-3.5 w-3.5 text-slate-400" />
                  <span :class="p.transfer.to === 'umraniye' ? 'text-indigo-600 dark:text-indigo-400' : 'text-teal-600 dark:text-teal-400'">
                    {{ p.transfer.toLabel }}
                  </span>
                </span>
              </td>
              <td class="tabular-nums px-3 py-3 text-right">
                <span class="rounded-lg bg-amber-100 px-2.5 py-1 text-xs font-extrabold text-amber-800 dark:bg-amber-500/20 dark:text-amber-300">
                  {{ fmtNum(p.transfer.qty) }} ad.
                </span>
              </td>
              <td class="tabular-nums px-3 py-3 text-right">
                <span class="font-semibold text-indigo-600 dark:text-indigo-400">{{ fmtNum(p.uSales) }}</span>
                <span class="mx-1 text-slate-300">/</span>
                <span :class="p.uInv < 0 ? 'font-bold text-rose-600 dark:text-rose-400' : 'text-slate-600 dark:text-slate-300'">{{ fmtNum(p.uInv) }}</span>
              </td>
              <td class="tabular-nums px-3 py-3 text-right">
                <span class="font-semibold text-teal-600 dark:text-teal-400">{{ fmtNum(p.aSales) }}</span>
                <span class="mx-1 text-slate-300">/</span>
                <span :class="p.aInv < 0 ? 'font-bold text-rose-600 dark:text-rose-400' : 'text-slate-600 dark:text-slate-300'">{{ fmtNum(p.aInv) }}</span>
              </td>
              <td class="px-4 py-3">
                <span
                  :class="[
                    'rounded-full px-2.5 py-0.5 text-[11px] font-semibold',
                    p.transfer.severity === 'high'
                      ? 'bg-rose-100 text-rose-700 dark:bg-rose-500/20 dark:text-rose-300'
                      : 'bg-indigo-100 text-indigo-700 dark:bg-indigo-500/20 dark:text-indigo-300',
                  ]"
                >
                  {{ p.transfer.reason }}
                </span>
              </td>
            </tr>
            <tr v-if="transferItems.length === 0">
              <td colspan="6" class="px-6 py-10 text-center text-sm text-slate-400">
                Şubeler arasında acil transfer gerektiren dengesizlik bulunmuyor.
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>

    <!-- 3. Atıl Stoklar -->
    <div
      v-if="activeTab === 'dead'"
      class="overflow-hidden rounded-2xl border border-slate-200/80 bg-white dark:border-slate-800 dark:bg-slate-900/90"
    >
      <div class="border-b border-slate-200 bg-slate-50 px-5 py-3 text-xs text-slate-600 dark:border-slate-800 dark:bg-slate-800/50 dark:text-slate-300">
        Son 7 günde hiç satılmayan ancak pozitif envanteri bulunan <strong>{{ deadItems.length }} ürün</strong> var. Bağlı toplam maliyet değeri: <strong>{{ fmtShortCurrency(totalDeadCost) }}</strong>.
      </div>
      <div class="overflow-x-auto">
        <table class="w-full text-left text-xs">
          <thead class="border-b border-slate-200 bg-slate-50 text-[11px] font-semibold uppercase tracking-wide text-slate-500 dark:border-slate-800 dark:bg-slate-800/60 dark:text-slate-400">
            <tr>
              <th class="px-4 py-3">Ürün / Marka</th>
              <th class="px-3 py-3 text-right">{{ s1 }} Stok</th>
              <th class="px-3 py-3 text-right">{{ s2 }} Stok</th>
              <th class="px-3 py-3 text-right">Toplam Stok</th>
              <th class="px-3 py-3 text-right">Birim Alış</th>
              <th class="px-4 py-3 text-right">Bağlı Maliyet</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 dark:divide-slate-800">
            <tr v-for="p in deadItems" :key="p.id" class="hover:bg-slate-50 dark:hover:bg-slate-800/40">
              <td class="px-4 py-3">
                <p class="font-semibold text-slate-900 dark:text-white">{{ p.name }}</p>
                <p class="text-[10px] text-slate-400">{{ p.brand }}</p>
              </td>
              <td class="tabular-nums px-3 py-3 text-right text-slate-600 dark:text-slate-300">
                {{ p.uHas ? fmtNum(p.uInv) : '—' }}
              </td>
              <td class="tabular-nums px-3 py-3 text-right text-slate-600 dark:text-slate-300">
                {{ p.aHas ? fmtNum(p.aInv) : '—' }}
              </td>
              <td class="tabular-nums px-3 py-3 text-right font-bold text-slate-900 dark:text-white">
                {{ fmtNum(p.totalInv) }}
              </td>
              <td class="tabular-nums px-3 py-3 text-right text-slate-500 dark:text-slate-400">
                {{ fmtCurrencyInt(p.cost) }}
              </td>
              <td class="tabular-nums px-4 py-3 text-right font-bold text-slate-800 dark:text-slate-200">
                {{ fmtCurrencyInt(p.totalStockCost) }}
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>

    <!-- 4. Tükenme Riski -->
    <div
      v-if="activeTab === 'critical'"
      class="overflow-hidden rounded-2xl border border-slate-200/80 bg-white dark:border-slate-800 dark:bg-slate-900/90"
    >
      <div class="border-b border-indigo-100 bg-indigo-50/60 px-5 py-3 text-xs text-indigo-800 dark:border-indigo-500/20 dark:bg-indigo-500/10 dark:text-indigo-200">
        Mevcut 7 günlük satış hızıyla <strong>21 gün veya daha kısa sürede tükenmesi beklenen</strong> <strong>{{ criticalItems.length }} hızlı ürün</strong>. Yeniden sipariş / üretim planlaması için önceliklidir.
      </div>
      <div class="overflow-x-auto">
        <table class="w-full text-left text-xs">
          <thead class="border-b border-slate-200 bg-slate-50 text-[11px] font-semibold uppercase tracking-wide text-slate-500 dark:border-slate-800 dark:bg-slate-800/60 dark:text-slate-400">
            <tr>
              <th class="px-4 py-3">Ürün / Marka</th>
              <th class="px-3 py-3 text-right">7g Satış</th>
              <th class="px-3 py-3 text-right">Toplam Stok</th>
              <th class="px-3 py-3 text-right">Tahmini Süre</th>
              <th class="px-3 py-3 text-right">{{ s1 }} (S / E)</th>
              <th class="px-4 py-3 text-right">{{ s2 }} (S / E)</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 dark:divide-slate-800">
            <tr v-for="p in criticalItems" :key="p.id" class="hover:bg-indigo-50/30 dark:hover:bg-slate-800/40">
              <td class="px-4 py-3">
                <p class="font-semibold text-slate-900 dark:text-white">{{ p.name }}</p>
                <p class="text-[10px] text-slate-400">{{ p.brand }}</p>
              </td>
              <td class="tabular-nums px-3 py-3 text-right font-bold text-slate-900 dark:text-white">
                {{ fmtNum(p.totalSales) }}
              </td>
              <td class="tabular-nums px-3 py-3 text-right font-semibold text-amber-700 dark:text-amber-400">
                {{ fmtNum(p.totalInv) }}
              </td>
              <td class="tabular-nums px-3 py-3 text-right">
                <span class="rounded-full bg-amber-100 px-2 py-0.5 text-[11px] font-bold text-amber-800 dark:bg-amber-500/20 dark:text-amber-300">
                  {{ fmtDays(p.daysOfStock) }}
                </span>
              </td>
              <td class="tabular-nums px-3 py-3 text-right text-slate-600 dark:text-slate-300">
                {{ p.uHas ? `${fmtNum(p.uSales)} / ${fmtNum(p.uInv)}` : '—' }}
              </td>
              <td class="tabular-nums px-4 py-3 text-right text-slate-600 dark:text-slate-300">
                {{ p.aHas ? `${fmtNum(p.aSales)} / ${fmtNum(p.aInv)}` : '—' }}
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  </div>
</template>
