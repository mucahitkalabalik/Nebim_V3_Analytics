<script setup>
import { ref, computed, watch, onMounted } from "vue";
import {
  LayoutDashboard,
  Layers,
  Table2,
  BellRing,
  Upload,
  Sun,
  Moon,
  FileSpreadsheet,
  Menu,
  X,
  Calendar,
  ShieldCheck,
  LogOut,
  KeyRound,
  Loader2,
  Database,
} from "lucide-vue-next";
import {
  enrichProducts,
  aggregateBrands,
  computeSummary,
} from "./utils/analytics";
import { api } from "./utils/api";
import OverviewView from "./components/OverviewView.vue";
import BrandsView from "./components/BrandsView.vue";
import ProductsView from "./components/ProductsView.vue";
import AlertsView from "./components/AlertsView.vue";
import BrandDetailDrawer from "./components/BrandDetailDrawer.vue";
import ImportModal from "./components/ImportModal.vue";
import LoginView from "./components/LoginView.vue";
import AdminUsersView from "./components/AdminUsersView.vue";
import ReportsHistoryModal from "./components/ReportsHistoryModal.vue";

// Auth state
const authChecked = ref(false);
const currentUser = ref(null);

// Data state from SQL Server
const reportsList = ref([]);
const activeReportId = ref(null);
const rows = ref([]);
const meta = ref({
  fileName: "—",
  title: "Yükleniyor…",
  periodDays: 7,
  source: "SQL Server",
  scopedStoreCode: null,
  stores: [
    {
      id: "umraniye",
      code: "3401",
      name: "Ümraniye Mağazası",
      shortName: "Ümraniye",
      color: "#4F46E5",
    },
    {
      id: "avcilar",
      code: "3402",
      name: "Avcılar Mağazası",
      shortName: "Avcılar",
      color: "#0D9488",
    },
  ],
});
const dataLoading = ref(false);
const dataError = ref("");
const toastMsg = ref("");

// UI state
const activeView = ref("overview"); // 'overview' | 'brands' | 'products' | 'alerts' | 'admin'
const alertsInitialTab = ref("negative");
const selectedBrandName = ref(null);
const importOpen = ref(false);
const historyOpen = ref(false);
const passwordModalOpen = ref(false);
const mobileMenuOpen = ref(false);
const isDark = ref(false);

// Change password form
const cpCurrent = ref("");
const cpNew = ref("");
const cpMsg = ref({ type: "", text: "" });

const canUpload = computed(() =>
  ["Admin", "Manager"].includes(currentUser.value?.role),
);
const isAdmin = computed(() => currentUser.value?.role === "Admin");

onMounted(async () => {
  const saved = localStorage.getItem("nebim-theme");
  if (saved === "dark") {
    isDark.value = true;
  } else if (saved === "light") {
    isDark.value = false;
  } else {
    isDark.value =
      window.matchMedia?.("(prefers-color-scheme: dark)").matches || false;
  }
  applyTheme();
  await bootstrapSession();
});

function applyTheme() {
  document.documentElement.classList.toggle("dark", isDark.value);
  localStorage.setItem("nebim-theme", isDark.value ? "dark" : "light");
}

function toggleTheme() {
  isDark.value = !isDark.value;
  applyTheme();
}

function notify(text) {
  toastMsg.value = text;
  setTimeout(() => {
    if (toastMsg.value === text) toastMsg.value = "";
  }, 4500);
}

async function bootstrapSession() {
  try {
    const user = await api.getMe();
    currentUser.value = user;
    await loadReports();
  } catch {
    currentUser.value = null;
  } finally {
    authChecked.value = true;
  }
}

async function onAuthenticated(user) {
  currentUser.value = user;
  activeView.value = "overview";
  await loadReports();
}

async function loadReports(selectId = null) {
  dataLoading.value = true;
  dataError.value = "";
  try {
    const list = await api.listReports();
    reportsList.value = list;
    if (list.length > 0) {
      const targetId =
        selectId && list.some((r) => r.id === selectId) ? selectId : list[0].id;
      await loadReportData(targetId);
    } else {
      rows.value = [];
      activeReportId.value = null;
    }
  } catch (err) {
    if (err?.status === 401) {
      currentUser.value = null;
    } else {
      dataError.value = err?.message || "Rapor listesi sunucudan alınamadı.";
    }
  } finally {
    dataLoading.value = false;
  }
}

async function loadReportData(reportId) {
  dataLoading.value = true;
  dataError.value = "";
  try {
    const data = await api.getReportData(reportId);
    rows.value = data.rows;
    meta.value = data.meta;
    activeReportId.value = reportId;
    selectedBrandName.value = null;
  } catch (err) {
    if (err?.status === 401) {
      currentUser.value = null;
    } else {
      dataError.value = err?.message || "Rapor verisi yüklenemedi.";
    }
  } finally {
    dataLoading.value = false;
  }
}

async function onReportUploaded(result) {
  notify(
    `"${result.reportId}" numaralı haftalık rapor SQL Server'a kaydedildi (${result.skuCount} SKU).`,
  );
  await loadReports(result.reportId);
  activeView.value = "overview";
}

async function onReportDeleted(deletedId) {
  notify("Rapor veritabanından silindi.");
  const nextId =
    activeReportId.value === deletedId ? null : activeReportId.value;
  await loadReports(nextId);
}

async function handleLogout() {
  try {
    await api.logout();
  } catch {
    // ignore
  }
  currentUser.value = null;
  rows.value = [];
  reportsList.value = [];
  activeReportId.value = null;
  selectedBrandName.value = null;
}

async function handleChangePassword() {
  cpMsg.value = { type: "", text: "" };
  try {
    await api.changePassword(cpCurrent.value, cpNew.value);
    cpMsg.value = { type: "success", text: "Şifreniz başarıyla güncellendi." };
    cpCurrent.value = "";
    cpNew.value = "";
    setTimeout(() => {
      passwordModalOpen.value = false;
      cpMsg.value = { type: "", text: "" };
    }, 1200);
  } catch (err) {
    cpMsg.value = {
      type: "error",
      text: err?.message || "Şifre güncellenemedi.",
    };
  }
}

const products = computed(() =>
  enrichProducts(rows.value, meta.value.periodDays || 7),
);
const brands = computed(() =>
  aggregateBrands(products.value, meta.value.periodDays || 7),
);
const summary = computed(() =>
  computeSummary(products.value, meta.value.periodDays || 7),
);

const selectedBrand = computed(() =>
  selectedBrandName.value
    ? brands.value.find((b) => b.brand === selectedBrandName.value) || null
    : null,
);

const navItems = computed(() => {
  const items = [
    { id: "overview", label: "Genel Bakış", icon: LayoutDashboard },
    {
      id: "brands",
      label: "Marka Analizi",
      icon: Layers,
      badge: brands.value.length,
    },
    {
      id: "products",
      label: "Ürün Tablosu",
      icon: Table2,
      badge: products.value.length,
    },
    {
      id: "alerts",
      label: "Stok & Uyarılar",
      icon: BellRing,
      badge: summary.value.negativeCount + summary.value.transferCount,
      alert: summary.value.negativeCount > 0,
    },
  ];
  if (isAdmin.value) {
    items.push({
      id: "admin",
      label: "Kullanıcı & Güvenlik",
      icon: ShieldCheck,
    });
  }
  return items;
});

const viewTitle = computed(() => {
  const map = {
    overview: {
      title: "Satış ve Envanter Özeti",
      sub: `${meta.value.title || meta.value.fileName} · ${meta.value.periodDays} günlük SQL Server verisi`,
    },
    brands: {
      title: "Marka Analizi",
      sub: `${brands.value.length} marka · Ciro, brüt kâr, marj ve şube dengesi karşılaştırması`,
    },
    products: {
      title: "Tüm Ürünler",
      sub: `${products.value.length} SKU · Gelişmiş arama, filtreleme, sıralama ve Excel çıktısı`,
    },
    alerts: {
      title: "Stok & Transfer Merkezi",
      sub: "Negatif stok tespiti, şubeler arası transfer önerileri ve atıl/kritik stok takibi",
    },
    admin: {
      title: "Kullanıcı & Güvenlik Yönetimi",
      sub: "Rol bazlı yetkilendirme (Admin / Manager / Viewer), şube kısıtı ve denetim günlüğü",
    },
  };
  return map[activeView.value] || map.overview;
});

const roleBadgeClass = computed(() => {
  if (currentUser.value?.role === "Admin")
    return "bg-rose-100 text-rose-700 dark:bg-rose-500/20 dark:text-rose-300";
  if (currentUser.value?.role === "Manager")
    return "bg-indigo-100 text-indigo-700 dark:bg-indigo-500/20 dark:text-indigo-300";
  return "bg-slate-200 text-slate-700 dark:bg-slate-700 dark:text-slate-200";
});

function navigate(view) {
  activeView.value = view;
  mobileMenuOpen.value = false;
}

function openAlerts(tab = "negative") {
  alertsInitialTab.value = tab;
  activeView.value = "alerts";
  mobileMenuOpen.value = false;
}

watch(activeView, () => {
  window.scrollTo({ top: 0, behavior: "smooth" });
});
</script>

<template>
  <!-- İlk oturum kontrolü -->
  <div
    v-if="!authChecked"
    class="flex min-h-screen items-center justify-center bg-[#F6F7FB] dark:bg-[#0B0F19]"
  >
    <div class="flex items-center gap-3 text-sm font-semibold text-slate-500">
      <Loader2 class="h-5 w-5 animate-spin text-indigo-600" />
      <span>Oturum doğrulanıyor…</span>
    </div>
  </div>

  <!-- Giriş Ekranı -->
  <LoginView v-else-if="!currentUser" @authenticated="onAuthenticated" />

  <!-- Ana Panel -->
  <div
    v-else
    class="flex min-h-screen bg-[#F6F7FB] text-slate-900 dark:bg-[#0B0F19] dark:text-slate-100"
  >
    <!-- Desktop Sidebar -->
    <aside
      class="sticky top-0 hidden h-screen w-64 shrink-0 flex-col border-r border-slate-200/80 bg-white lg:flex dark:border-slate-800 dark:bg-slate-900"
    >
      <div
        class="flex items-center gap-3 border-b border-slate-100 px-5 py-5 dark:border-slate-800"
      >
        <div
          class="flex h-10 w-10 items-center justify-center rounded-xl bg-gradient-to-br from-indigo-600 to-teal-500 text-white shadow-md shadow-indigo-500/20"
        >
          <FileSpreadsheet class="h-5 w-5" />
        </div>
        <div>
          <h1
            class="font-display text-sm font-extrabold tracking-tight text-slate-900 dark:text-white"
          >
            Seni seviyom Medo !!!!
          </h1>
          <p
            class="flex items-center gap-1 text-[10px] font-semibold text-emerald-600 dark:text-emerald-400"
          >
            <Database class="h-2.5 w-2.5" /> SQL Server Bağlı
          </p>
        </div>
      </div>

      <nav class="flex-1 space-y-1 p-3">
        <p
          class="px-3 pb-1.5 pt-2 text-[10px] font-bold uppercase tracking-wider text-slate-400"
        >
          Menü
        </p>
        <button
          v-for="item in navItems"
          :key="item.id"
          @click="navigate(item.id)"
          :class="[
            'flex w-full items-center justify-between rounded-xl px-3 py-2.5 text-sm font-semibold transition-all',
            activeView === item.id
              ? 'bg-indigo-600 text-white shadow-sm shadow-indigo-500/25'
              : 'text-slate-600 hover:bg-slate-100 hover:text-slate-900 dark:text-slate-400 dark:hover:bg-slate-800 dark:hover:text-white',
          ]"
        >
          <span class="flex items-center gap-2.5">
            <component :is="item.icon" class="h-4 w-4" />
            <span>{{ item.label }}</span>
          </span>
          <span
            v-if="item.badge !== undefined"
            :class="[
              'tabular-nums rounded-full px-2 py-0.5 text-[10px] font-bold',
              activeView === item.id
                ? 'bg-white/20 text-white'
                : item.alert
                  ? 'bg-rose-100 text-rose-700 dark:bg-rose-500/20 dark:text-rose-300'
                  : 'bg-slate-100 text-slate-500 dark:bg-slate-800 dark:text-slate-400',
            ]"
          >
            {{ item.badge }}
          </span>
        </button>
      </nav>

      <!-- Kullanıcı & Aksiyonlar -->
      <div
        class="space-y-2.5 border-t border-slate-100 p-4 dark:border-slate-800"
      >
        <button
          @click="historyOpen = true"
          class="flex w-full items-center justify-between rounded-xl border border-slate-200 bg-slate-50 px-3 py-2 text-xs font-semibold text-slate-700 transition hover:bg-slate-100 dark:border-slate-700 dark:bg-slate-800 dark:text-slate-200"
        >
          <span class="flex items-center gap-2">
            <Calendar
              class="h-3.5 w-3.5 text-indigo-600 dark:text-indigo-400"
            />
            Haftalık Arşiv
          </span>
          <span
            class="tabular-nums rounded-full bg-slate-200 px-1.5 py-0.5 text-[10px] font-bold text-slate-600 dark:bg-slate-700 dark:text-slate-200"
          >
            {{ reportsList.length }}
          </span>
        </button>

        <button
          v-if="canUpload"
          @click="importOpen = true"
          class="flex w-full items-center justify-center gap-2 rounded-xl border border-dashed border-indigo-300 bg-indigo-50/70 px-3 py-2.5 text-xs font-bold text-indigo-700 transition hover:bg-indigo-100 dark:border-indigo-500/40 dark:bg-indigo-500/10 dark:text-indigo-300 dark:hover:bg-indigo-500/20"
        >
          <Upload class="h-4 w-4" />
          Haftalık Excel Yükle
        </button>

        <!-- Kullanıcı Kartı -->
        <div class="rounded-xl bg-slate-50 p-3 dark:bg-slate-800/60">
          <div class="flex items-start justify-between gap-2">
            <div class="min-w-0">
              <p
                class="truncate text-xs font-bold text-slate-900 dark:text-white"
              >
                {{ currentUser.fullName }}
              </p>
              <p
                class="truncate text-[10px] text-slate-500 dark:text-slate-400"
              >
                {{ currentUser.email }}
              </p>
            </div>
            <span
              class="shrink-0 rounded-md px-1.5 py-0.5 text-[10px] font-bold"
              :class="roleBadgeClass"
            >
              {{ currentUser.role }}
            </span>
          </div>
          <p
            v-if="currentUser.allowedStoreCode"
            class="mt-1.5 text-[10px] font-semibold text-amber-600 dark:text-amber-400"
          >
            Şube Kısıtı: {{ currentUser.allowedStoreCode }}
          </p>
          <div
            class="mt-2.5 flex items-center gap-1.5 border-t border-slate-200/70 pt-2 dark:border-slate-700"
          >
            <button
              @click="passwordModalOpen = true"
              class="flex flex-1 items-center justify-center gap-1 rounded-lg bg-white px-2 py-1.5 text-[11px] font-semibold text-slate-600 hover:text-indigo-600 dark:bg-slate-900 dark:text-slate-300"
            >
              <KeyRound class="h-3 w-3" /> Şifre
            </button>
            <button
              @click="handleLogout"
              class="flex flex-1 items-center justify-center gap-1 rounded-lg bg-white px-2 py-1.5 text-[11px] font-semibold text-rose-600 hover:bg-rose-50 dark:bg-slate-900 dark:text-rose-400 dark:hover:bg-rose-500/10"
            >
              <LogOut class="h-3 w-3" /> Çıkış
            </button>
          </div>
        </div>
      </div>
    </aside>

    <!-- Mobile Drawer -->
    <Transition name="fade">
      <div
        v-if="mobileMenuOpen"
        class="fixed inset-0 z-50 flex bg-slate-950/50 backdrop-blur-[2px] lg:hidden"
        @click.self="mobileMenuOpen = false"
      >
        <div
          class="flex h-full w-64 flex-col bg-white p-4 shadow-xl dark:bg-slate-900"
        >
          <div
            class="mb-4 flex items-center justify-between border-b border-slate-100 pb-3 dark:border-slate-800"
          >
            <span
              class="font-display text-sm font-extrabold text-slate-900 dark:text-white"
            >
              Nebim V3 Analytics
            </span>
            <button @click="mobileMenuOpen = false" class="p-1 text-slate-400">
              <X class="h-5 w-5" />
            </button>
          </div>
          <nav class="flex-1 space-y-1">
            <button
              v-for="item in navItems"
              :key="item.id"
              @click="navigate(item.id)"
              :class="[
                'flex w-full items-center justify-between rounded-xl px-3 py-2.5 text-sm font-semibold',
                activeView === item.id
                  ? 'bg-indigo-600 text-white'
                  : 'text-slate-600 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-800',
              ]"
            >
              <span class="flex items-center gap-2.5">
                <component :is="item.icon" class="h-4 w-4" />
                {{ item.label }}
              </span>
              <span
                v-if="item.badge !== undefined"
                class="text-[11px] font-bold opacity-80"
              >
                {{ item.badge }}
              </span>
            </button>
          </nav>
          <div
            class="space-y-2 border-t border-slate-100 pt-3 dark:border-slate-800"
          >
            <button
              @click="
                () => {
                  mobileMenuOpen = false;
                  historyOpen = true;
                }
              "
              class="flex w-full items-center justify-center gap-2 rounded-xl border border-slate-200 px-3 py-2 text-xs font-bold dark:border-slate-700"
            >
              <Calendar class="h-4 w-4" /> Haftalık Arşiv
            </button>
            <button
              v-if="canUpload"
              @click="
                () => {
                  mobileMenuOpen = false;
                  importOpen = true;
                }
              "
              class="flex w-full items-center justify-center gap-2 rounded-xl bg-indigo-600 px-3 py-2.5 text-xs font-bold text-white"
            >
              <Upload class="h-4 w-4" /> Excel Yükle
            </button>
            <button
              @click="handleLogout"
              class="flex w-full items-center justify-center gap-2 rounded-xl bg-rose-50 px-3 py-2 text-xs font-bold text-rose-600 dark:bg-rose-500/15 dark:text-rose-300"
            >
              <LogOut class="h-4 w-4" /> Çıkış Yap
            </button>
          </div>
        </div>
      </div>
    </Transition>

    <!-- Main Area -->
    <div class="flex min-w-0 flex-1 flex-col">
      <header
        class="sticky top-0 z-30 flex items-center justify-between gap-4 border-b border-slate-200/80 bg-white/85 px-4 py-3.5 backdrop-blur-md sm:px-6 lg:px-8 dark:border-slate-800 dark:bg-slate-900/85"
      >
        <div class="flex min-w-0 items-center gap-3">
          <button
            @click="mobileMenuOpen = true"
            class="rounded-xl border border-slate-200 p-2 text-slate-600 lg:hidden dark:border-slate-700 dark:text-slate-300"
          >
            <Menu class="h-5 w-5" />
          </button>
          <div class="min-w-0">
            <h1
              class="truncate font-display text-lg font-extrabold tracking-tight text-slate-900 sm:text-xl dark:text-white"
            >
              {{ viewTitle.title }}
            </h1>
            <p class="truncate text-xs text-slate-500 dark:text-slate-400">
              {{ viewTitle.sub }}
            </p>
          </div>
        </div>

        <div class="flex shrink-0 items-center gap-2">
          <button
            @click="historyOpen = true"
            class="hidden items-center gap-1.5 rounded-full border border-emerald-200 bg-emerald-50 px-3 py-1.5 text-xs font-semibold text-emerald-700 transition hover:bg-emerald-100 sm:inline-flex dark:border-emerald-500/30 dark:bg-emerald-500/10 dark:text-emerald-400"
          >
            <span class="h-1.5 w-1.5 rounded-full bg-emerald-500"></span>
            {{ meta.fileName }}
          </button>

          <button
            @click="toggleTheme"
            :title="isDark ? 'Açık Tema' : 'Koyu Tema'"
            class="flex h-9 w-9 items-center justify-center rounded-xl border border-slate-200 bg-white text-slate-600 transition hover:bg-slate-50 hover:text-slate-900 dark:border-slate-700 dark:bg-slate-800 dark:text-slate-300 dark:hover:bg-slate-700 dark:hover:text-white"
          >
            <Sun v-if="isDark" class="h-4 w-4 text-amber-400" />
            <Moon v-else class="h-4 w-4" />
          </button>
        </div>
      </header>

      <main class="mx-auto w-full max-w-[1600px] flex-1 p-4 sm:p-6 lg:p-8">
        <!-- Toast Bildirimi -->
        <div
          v-if="toastMsg"
          class="mb-4 rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-2.5 text-xs font-semibold text-emerald-700 dark:border-emerald-500/30 dark:bg-emerald-500/10 dark:text-emerald-300"
        >
          {{ toastMsg }}
        </div>

        <div
          v-if="dataError"
          class="mb-4 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-xs font-semibold text-rose-700 dark:border-rose-500/30 dark:bg-rose-500/10 dark:text-rose-300"
        >
          {{ dataError }}
        </div>

        <div
          v-if="dataLoading"
          class="flex items-center justify-center py-24 text-slate-400"
        >
          <Loader2 class="mr-2 h-6 w-6 animate-spin text-indigo-600" />
          <span class="text-sm font-medium"
            >SQL Server'dan rapor verileri getiriliyor…</span
          >
        </div>

        <template v-else>
          <OverviewView
            v-if="activeView === 'overview'"
            :summary="summary"
            :brands="brands"
            :products="products"
            :stores="meta.stores"
            :period-days="meta.periodDays"
            :is-dark="isDark"
            @navigate="navigate"
            @select-brand="selectedBrandName = $event"
            @open-alerts="openAlerts"
          />

          <BrandsView
            v-else-if="activeView === 'brands'"
            :brands="brands"
            :stores="meta.stores"
            @select-brand="selectedBrandName = $event"
          />

          <ProductsView
            v-else-if="activeView === 'products'"
            :products="products"
            :brands="brands"
            :stores="meta.stores"
          />

          <AlertsView
            v-else-if="activeView === 'alerts'"
            :products="products"
            :stores="meta.stores"
            :initial-tab="alertsInitialTab"
          />

          <AdminUsersView
            v-else-if="activeView === 'admin' && isAdmin"
            :current-user-id="currentUser.id"
          />
        </template>
      </main>

      <footer
        class="border-t border-slate-200/70 px-6 py-4 text-center text-[11px] text-slate-400 dark:border-slate-800/70"
      >
        Nebim V3 Analytics · ASP.NET Core 10 MVC + SQL Server · Aktif Rapor:
        {{ meta.title || meta.fileName }}
      </footer>
    </div>

    <!-- Marka Detay Çekmecesi -->
    <BrandDetailDrawer
      :brand="selectedBrand"
      :stores="meta.stores"
      :is-dark="isDark"
      @close="selectedBrandName = null"
    />

    <!-- Haftalık Excel Yükleme Modalı -->
    <ImportModal
      :open="importOpen"
      :current-file-name="meta.fileName"
      @close="importOpen = false"
      @uploaded="onReportUploaded"
    />

    <!-- Haftalık Rapor Arşivi & Karşılaştırma Modalı -->
    <ReportsHistoryModal
      :open="historyOpen"
      :reports="reportsList"
      :active-report-id="activeReportId"
      :can-delete="isAdmin"
      @close="historyOpen = false"
      @select="loadReportData"
      @deleted="onReportDeleted"
    />

    <!-- Şifre Değiştir Modalı -->
    <Transition name="fade">
      <div
        v-if="passwordModalOpen"
        class="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4 backdrop-blur-[2px]"
        @click.self="passwordModalOpen = false"
      >
        <form
          @submit.prevent="handleChangePassword"
          class="w-full max-w-sm rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl dark:border-slate-800 dark:bg-slate-900"
        >
          <h3
            class="font-display text-base font-bold text-slate-900 dark:text-white"
          >
            Şifre Değiştir
          </h3>
          <p class="mt-1 text-xs text-slate-500">{{ currentUser.email }}</p>
          <div class="mt-4 space-y-3">
            <input
              v-model="cpCurrent"
              type="password"
              required
              placeholder="Mevcut şifre"
              class="w-full rounded-xl border border-slate-200 bg-slate-50 px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-800 dark:text-white"
            />
            <input
              v-model="cpNew"
              type="password"
              required
              minlength="8"
              placeholder="Yeni şifre (min 8, A-z, 0-9, !)"
              class="w-full rounded-xl border border-slate-200 bg-slate-50 px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-800 dark:text-white"
            />
          </div>
          <p
            v-if="cpMsg.text"
            class="mt-3 text-xs font-semibold"
            :class="
              cpMsg.type === 'success' ? 'text-emerald-600' : 'text-rose-600'
            "
          >
            {{ cpMsg.text }}
          </p>
          <div class="mt-4 flex justify-end gap-2">
            <button
              type="button"
              @click="passwordModalOpen = false"
              class="rounded-xl border border-slate-200 px-3.5 py-2 text-xs font-semibold text-slate-600 dark:border-slate-700 dark:text-slate-300"
            >
              İptal
            </button>
            <button
              type="submit"
              class="rounded-xl bg-indigo-600 px-4 py-2 text-xs font-bold text-white hover:bg-indigo-700"
            >
              Güncelle
            </button>
          </div>
        </form>
      </div>
    </Transition>
  </div>
</template>
