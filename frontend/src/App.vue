<script setup>
import { ref, computed, onMounted, watch } from 'vue';
import {
  Wallet,
  LayoutDashboard,
  ListOrdered,
  PiggyBank,
  Receipt,
  Settings,
  Plus,
  LogOut,
  ChevronLeft,
  ChevronRight,
  Moon,
  Sun,
  TrendingUp,
  ShoppingBag,
  Menu,
  X,
  Lightbulb,
  Calendar,
  SlidersHorizontal,
  BellRing,
  Bot,
  ChevronDown
} from 'lucide-vue-next';
import { api } from './utils/api';
import { MONTH_NAMES_TR } from './utils/format';
import AuthView from './components/AuthView.vue';
import DashboardView from './components/DashboardView.vue';
import TransactionsView from './components/TransactionsView.vue';
import SavingsView from './components/SavingsView.vue';
import BillsView from './components/BillsView.vue';
import HouseholdView from './components/HouseholdView.vue';
import AnnualView from './components/AnnualView.vue';
import ShoppingView from './components/ShoppingView.vue';
import InsightsView from './components/InsightsView.vue';
import CalendarView from './components/CalendarView.vue';
import SimulatorView from './components/SimulatorView.vue';
import AssistantView from './components/AssistantView.vue';
import TransactionModal from './components/TransactionModal.vue';

const authLoading = ref(true);
const session = ref(null);

const activeTab = ref('dashboard');
const showAddModal = ref(false);
const modalInitialDate = ref('');
const modalInitialType = ref(2);
const mobileMenuOpen = ref(false);
const moreMenuOpen = ref(false);

function openAddFor(opts = {}) {
  modalInitialDate.value = opts.date || '';
  modalInitialType.value = opts.type || 2;
  showAddModal.value = true;
}
const isDark = ref(localStorage.getItem('evbutcesi_theme') === 'dark');

function selectTab(tabId) {
  activeTab.value = tabId;
  mobileMenuOpen.value = false;
  moreMenuOpen.value = false;
}

function applyTheme(dark) {
  document.documentElement.classList.toggle('dark', dark);
  localStorage.setItem('evbutcesi_theme', dark ? 'dark' : 'light');
}

function toggleTheme() {
  isDark.value = !isDark.value;
  applyTheme(isDark.value);
}

applyTheme(isDark.value);

const now = new Date();
const selectedYear = ref(now.getFullYear());
const selectedMonth = ref(now.getMonth() + 1);
const scopeFilter = ref('all'); // all, shared, mine

const dashboardData = ref(null);
const transactions = ref([]);
const categories = ref([]);
const savingsGoals = ref([]);
const bills = ref([]);
const shoppingItems = ref([]);
const quickTemplates = ref([]);
const marketRates = ref(null);
const rateAlerts = ref([]);

const triggeredAlerts = computed(() => rateAlerts.value.filter((a) => a.triggered));

async function loadAll() {
  if (!session.value) return;
  const [dash, txList, catList, goalList, billList, shopList, tplList, rates, alerts] = await Promise.all([
    api.getDashboard({ year: selectedYear.value, month: selectedMonth.value, scope: scopeFilter.value }),
    api.getTransactions({ year: selectedYear.value, month: selectedMonth.value }),
    api.getCategories(),
    api.getSavings(),
    api.getBills(),
    api.getShopping(),
    api.getQuickTemplates(),
    api.getRates().catch(() => null),
    api.getRateAlerts().catch(() => [])
  ]);
  dashboardData.value = dash;
  transactions.value = txList;
  categories.value = catList;
  savingsGoals.value = goalList;
  bills.value = billList;
  shoppingItems.value = shopList;
  quickTemplates.value = tplList;
  if (rates) marketRates.value = rates;
  rateAlerts.value = alerts || [];
}

async function refreshRates() {
  marketRates.value = await api.getRates(true);
}

onMounted(async () => {
  try {
    session.value = await api.me();
    await loadAll();
  } catch {
    session.value = null;
  } finally {
    authLoading.value = false;
  }
});

watch([selectedYear, selectedMonth, scopeFilter], () => {
  if (session.value) loadAll();
});

function prevMonth() {
  if (selectedMonth.value === 1) {
    selectedMonth.value = 12;
    selectedYear.value--;
  } else {
    selectedMonth.value--;
  }
}

function nextMonth() {
  if (selectedMonth.value === 12) {
    selectedMonth.value = 1;
    selectedYear.value++;
  } else {
    selectedMonth.value++;
  }
}

async function onAuthenticated(data) {
  session.value = data;
  await loadAll();
}

async function handleLogout() {
  await api.logout();
  session.value = null;
  dashboardData.value = null;
}

const primaryTabs = [
  { id: 'dashboard', label: 'Genel Bakış', icon: LayoutDashboard },
  { id: 'transactions', label: 'İşlemler', icon: ListOrdered },
  { id: 'savings', label: 'Birikimler', icon: PiggyBank },
  { id: 'bills', label: 'Sabit Masraflar', icon: Receipt },
  { id: 'calendar', label: 'Takvim', icon: Calendar },
  { id: 'assistant', label: 'Asistan', icon: Bot }
];

const secondaryTabs = [
  { id: 'shopping', label: 'Alınacaklar', icon: ShoppingBag },
  { id: 'insights', label: 'Öneriler', icon: Lightbulb },
  { id: 'simulator', label: 'Simülatör', icon: SlidersHorizontal },
  { id: 'annual', label: 'Yıllık Özet', icon: TrendingUp },
  { id: 'household', label: 'Hane & Ayarlar', icon: Settings }
];

const tabs = [...primaryTabs, ...secondaryTabs];
</script>

<template>
  <div v-if="authLoading" class="min-h-screen flex items-center justify-center text-sm text-slate-500">
    Yükleniyor...
  </div>

  <AuthView v-else-if="!session" @authenticated="onAuthenticated" />

  <div v-else class="min-h-screen bg-slate-50 dark:bg-slate-950 text-slate-900 dark:text-slate-100">
    <header class="bg-white/95 dark:bg-slate-900/95 backdrop-blur-sm border-b border-slate-200/80 sticky top-0 z-30">
      <div class="max-w-7xl mx-auto px-4 sm:px-6 py-3 flex flex-wrap items-center justify-between gap-3">
        <div class="flex items-center gap-3">
          <div class="w-9 h-9 rounded-xl bg-emerald-600 text-white flex items-center justify-center">
            <Wallet class="w-5 h-5" />
          </div>
          <div>
            <h1 class="text-base font-bold text-slate-900 leading-tight">{{ session.household.name }}</h1>
            <p class="text-xs text-slate-500">
              Hoş geldin, <strong :style="{ color: session.user.avatarColor }">{{ session.user.displayName }}</strong>
            </p>
          </div>
        </div>

        <div class="flex flex-wrap items-center gap-2">
          <!-- Ay Seçici -->
          <div class="inline-flex items-center bg-slate-100 rounded-xl p-1">
            <button @click="prevMonth" class="p-1 rounded-lg hover:bg-white text-slate-600 cursor-pointer">
              <ChevronLeft class="w-4 h-4" />
            </button>
            <span class="px-3 text-xs font-semibold text-slate-800 min-w-[110px] text-center">
              {{ MONTH_NAMES_TR[selectedMonth - 1] }} {{ selectedYear }}
            </span>
            <button @click="nextMonth" class="p-1 rounded-lg hover:bg-white text-slate-600 cursor-pointer">
              <ChevronRight class="w-4 h-4" />
            </button>
          </div>

          <!-- Kapsam Filtresi -->
          <select v-model="scopeFilter" class="px-3 py-1.5 rounded-xl border border-slate-200 text-xs font-medium bg-white">
            <option value="all">Tümü (Ortak + Kişisel)</option>
            <option value="shared">Sadece Ortak</option>
            <option value="mine">Sadece Benim</option>
          </select>

          <button @click="openAddFor()"
            class="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-semibold cursor-pointer">
            <Plus class="w-4 h-4" /> İşlem Ekle
          </button>

          <button @click="toggleTheme" :title="isDark ? 'Açık Tema' : 'Koyu Tema'"
            class="hidden md:inline-flex p-2 rounded-xl border border-slate-200 text-slate-500 hover:text-amber-500 hover:bg-slate-100 cursor-pointer">
            <Sun v-if="isDark" class="w-4 h-4 text-amber-400" />
            <Moon v-else class="w-4 h-4" />
          </button>

          <button @click="handleLogout" title="Çıkış Yap"
            class="hidden md:inline-flex p-2 rounded-xl border border-slate-200 text-slate-500 hover:text-rose-600 hover:bg-rose-50 cursor-pointer">
            <LogOut class="w-4 h-4" />
          </button>

          <!-- Mobil Hamburger Butonu -->
          <button @click="mobileMenuOpen = true" aria-label="Menüyü Aç"
            class="md:hidden p-2 rounded-xl border border-slate-200 text-slate-700 dark:text-slate-200 hover:bg-slate-100 cursor-pointer transition active:scale-95">
            <Menu class="w-5 h-5" />
          </button>
        </div>
      </div>

      <!-- Masaüstü Sekmeler (Sadeleştirilmiş) -->
      <div class="hidden md:flex max-w-7xl mx-auto px-4 sm:px-6 items-center gap-1">
        <button
          v-for="tab in primaryTabs"
          :key="tab.id"
          @click="selectTab(tab.id)"
          :class="activeTab === tab.id
            ? 'border-emerald-600 text-emerald-700 bg-emerald-50 dark:border-emerald-400 dark:text-emerald-300 dark:bg-emerald-500/15'
            : 'border-transparent text-slate-600 dark:text-slate-300 hover:text-slate-900 dark:hover:text-white'"
          class="inline-flex items-center gap-1.5 px-3.5 py-2.5 text-xs font-semibold border-b-2 whitespace-nowrap transition cursor-pointer"
        >
          <component :is="tab.icon" class="w-4 h-4" />
          {{ tab.label }}
        </button>

        <div class="relative">
          <button
            @click="moreMenuOpen = !moreMenuOpen"
            :class="secondaryTabs.some(t => t.id === activeTab)
              ? 'border-emerald-600 text-emerald-700 bg-emerald-50 dark:border-emerald-400 dark:text-emerald-300 dark:bg-emerald-500/15'
              : 'border-transparent text-slate-600 dark:text-slate-300 hover:text-slate-900 dark:hover:text-white'"
            class="inline-flex items-center gap-1 px-3.5 py-2.5 text-xs font-semibold border-b-2 whitespace-nowrap transition cursor-pointer"
          >
            <span>Diğer</span>
            <ChevronDown class="w-3.5 h-3.5" />
          </button>
          <div v-if="moreMenuOpen"
            class="absolute left-0 top-full mt-1 w-48 bg-white dark:bg-slate-900 rounded-2xl shadow-xl border border-slate-200 py-1.5 z-50">
            <button
              v-for="tab in secondaryTabs"
              :key="tab.id"
              @click="selectTab(tab.id)"
              :class="activeTab === tab.id ? 'bg-emerald-50 dark:bg-emerald-500/15 text-emerald-700 dark:text-emerald-300' : 'text-slate-700 dark:text-slate-200 hover:bg-slate-50 dark:hover:bg-slate-800'"
              class="w-full flex items-center gap-2.5 px-3.5 py-2 text-xs font-semibold transition cursor-pointer"
            >
              <component :is="tab.icon" class="w-4 h-4" />
              {{ tab.label }}
            </button>
          </div>
        </div>
      </div>
    </header>

    <!-- Tam Ekran Animasyonlu Mobil Menü -->
    <Transition name="mobile-menu">
      <div v-if="mobileMenuOpen"
        class="fixed inset-0 z-50 md:hidden bg-white/95 dark:bg-slate-950/95 backdrop-blur-xl flex flex-col justify-between p-6 overflow-y-auto">
        <div>
          <div class="flex items-center justify-between mb-8">
            <div class="flex items-center gap-3">
              <div class="w-10 h-10 rounded-xl bg-emerald-600 text-white flex items-center justify-center shadow-sm">
                <Wallet class="w-5 h-5" />
              </div>
              <div>
                <h2 class="text-base font-bold text-slate-900">{{ session.household.name }}</h2>
                <p class="text-xs text-slate-500">
                  <strong :style="{ color: session.user.avatarColor }">{{ session.user.displayName }}</strong>
                </p>
              </div>
            </div>
            <button @click="mobileMenuOpen = false" aria-label="Menüyü Kapat"
              class="p-2.5 rounded-2xl bg-slate-100 text-slate-700 dark:text-slate-200 hover:rotate-90 transition-transform duration-300 cursor-pointer">
              <X class="w-5 h-5" />
            </button>
          </div>

          <nav class="space-y-2.5">
            <button
              v-for="(tab, idx) in tabs"
              :key="tab.id"
              @click="selectTab(tab.id)"
              :style="{ animationDelay: `${idx * 45}ms` }"
              :class="activeTab === tab.id
                ? 'bg-emerald-600 text-white shadow-md shadow-emerald-600/20'
                : 'bg-slate-100/80 dark:bg-slate-900 text-slate-800 dark:text-slate-200 hover:bg-slate-200/70'"
              class="mobile-menu-item w-full flex items-center gap-3.5 px-4 py-3.5 rounded-2xl text-sm font-semibold transition active:scale-[0.98] cursor-pointer"
            >
              <component :is="tab.icon" class="w-5 h-5 shrink-0" />
              <span>{{ tab.label }}</span>
            </button>
          </nav>
        </div>

        <div class="pt-6 mt-6 border-t border-slate-200 dark:border-slate-800 grid grid-cols-2 gap-3">
          <button @click="toggleTheme"
            class="flex items-center justify-center gap-2 py-3 rounded-2xl border border-slate-200 text-xs font-semibold text-slate-700 dark:text-slate-200 cursor-pointer">
            <Sun v-if="isDark" class="w-4 h-4 text-amber-400" />
            <Moon v-else class="w-4 h-4" />
            {{ isDark ? 'Açık Tema' : 'Koyu Tema' }}
          </button>
          <button @click="mobileMenuOpen = false; handleLogout()"
            class="flex items-center justify-center gap-2 py-3 rounded-2xl bg-rose-50 dark:bg-rose-500/15 text-rose-600 dark:text-rose-400 text-xs font-semibold cursor-pointer">
            <LogOut class="w-4 h-4" /> Çıkış Yap
          </button>
        </div>
      </div>
    </Transition>

    <main class="max-w-7xl mx-auto px-4 sm:px-6 py-6 relative z-10">
      <div v-if="triggeredAlerts.length > 0"
        @click="selectTab('savings')"
        class="mb-4 p-3.5 rounded-2xl bg-amber-50 dark:bg-amber-500/15 border border-amber-300 dark:border-amber-500/30 flex flex-wrap items-center justify-between gap-2 cursor-pointer">
        <div class="flex items-center gap-2 text-xs font-semibold text-amber-900 dark:text-amber-200">
          <BellRing class="w-4 h-4 text-amber-600 animate-bounce shrink-0" />
          <span>
            Kur Alarmı Tetiklendi:
            {{ triggeredAlerts.map(a => `${a.assetName} (${Number(a.currentPrice).toLocaleString('tr-TR')} ₺)`).join(' · ') }}
          </span>
        </div>
        <span class="text-[11px] font-bold text-amber-700 dark:text-amber-300">Birikimlere Git →</span>
      </div>
      <DashboardView
        v-if="activeTab === 'dashboard' && dashboardData"
        :data="dashboardData"
        :marketRates="marketRates"
        :quickTemplates="quickTemplates"
        :categories="categories"
        @openAdd="showAddModal = true"
        @navigate="activeTab = $event"
        @refresh="loadAll"
      />
      <TransactionsView
        v-else-if="activeTab === 'transactions'"
        :transactions="transactions"
        :categories="categories"
        :members="session.household.members"
        :year="selectedYear"
        :month="selectedMonth"
        @openAdd="showAddModal = true"
        @refresh="loadAll"
      />
      <SavingsView
        v-else-if="activeTab === 'savings'"
        :goals="savingsGoals"
        :marketRates="marketRates"
        :rateAlerts="rateAlerts"
        @refresh="loadAll"
        @refreshRates="refreshRates"
      />
      <BillsView
        v-else-if="activeTab === 'bills'"
        :bills="bills"
        :categories="categories"
        @refresh="loadAll"
      />
      <CalendarView
        v-else-if="activeTab === 'calendar'"
        :year="selectedYear"
        :month="selectedMonth"
        :bills="bills"
        :transactions="transactions"
        @refresh="loadAll"
        @addForDate="openAddFor"
      />
      <ShoppingView
        v-else-if="activeTab === 'shopping'"
        :items="shoppingItems"
        :categories="categories"
        @refresh="loadAll"
      />
      <InsightsView
        v-else-if="activeTab === 'insights'"
      />
      <AssistantView
        v-else-if="activeTab === 'assistant'"
        :year="selectedYear"
        :month="selectedMonth"
      />
      <SimulatorView
        v-else-if="activeTab === 'simulator'"
        :dashboardData="dashboardData"
        :goals="savingsGoals"
      />
      <AnnualView
        v-else-if="activeTab === 'annual'"
        :year="selectedYear"
      />
      <HouseholdView
        v-else-if="activeTab === 'household'"
        :user="session.user"
        :household="session.household"
        :categories="categories"
        @refresh="loadAll"
        @profileUpdated="session = $event; loadAll()"
      />
    </main>

    <TransactionModal
      :open="showAddModal"
      :categories="categories"
      :savingsGoals="savingsGoals"
      :initialDate="modalInitialDate"
      :initialType="modalInitialType"
      @close="showAddModal = false"
      @saved="loadAll"
    />
  </div>
</template>
