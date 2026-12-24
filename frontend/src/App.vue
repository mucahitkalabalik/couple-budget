<script setup>
import { ref, onMounted, watch } from 'vue';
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
  ShoppingBag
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
import TransactionModal from './components/TransactionModal.vue';

const authLoading = ref(true);
const session = ref(null);

const activeTab = ref('dashboard');
const showAddModal = ref(false);
const isDark = ref(localStorage.getItem('evbutcesi_theme') === 'dark');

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
const marketRates = ref(null);

async function loadAll() {
  if (!session.value) return;
  const [dash, txList, catList, goalList, billList, shopList, rates] = await Promise.all([
    api.getDashboard({ year: selectedYear.value, month: selectedMonth.value, scope: scopeFilter.value }),
    api.getTransactions({ year: selectedYear.value, month: selectedMonth.value }),
    api.getCategories(),
    api.getSavings(),
    api.getBills(),
    api.getShopping(),
    api.getRates().catch(() => null)
  ]);
  dashboardData.value = dash;
  transactions.value = txList;
  categories.value = catList;
  savingsGoals.value = goalList;
  bills.value = billList;
  shoppingItems.value = shopList;
  if (rates) marketRates.value = rates;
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

const tabs = [
  { id: 'dashboard', label: 'Genel Bakış', icon: LayoutDashboard },
  { id: 'transactions', label: 'İşlemler', icon: ListOrdered },
  { id: 'savings', label: 'Birikimler', icon: PiggyBank },
  { id: 'bills', label: 'Sabit Masraflar', icon: Receipt },
  { id: 'shopping', label: 'Alınacaklar', icon: ShoppingBag },
  { id: 'annual', label: 'Yıllık Özet', icon: TrendingUp },
  { id: 'household', label: 'Hane & Ayarlar', icon: Settings }
];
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

          <button @click="showAddModal = true"
            class="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-semibold cursor-pointer">
            <Plus class="w-4 h-4" /> İşlem Ekle
          </button>

          <button @click="toggleTheme" :title="isDark ? 'Açık Tema' : 'Koyu Tema'"
            class="p-2 rounded-xl border border-slate-200 text-slate-500 hover:text-amber-500 hover:bg-slate-100 cursor-pointer">
            <Sun v-if="isDark" class="w-4 h-4 text-amber-400" />
            <Moon v-else class="w-4 h-4" />
          </button>

          <button @click="handleLogout" title="Çıkış Yap"
            class="p-2 rounded-xl border border-slate-200 text-slate-500 hover:text-rose-600 hover:bg-rose-50 cursor-pointer">
            <LogOut class="w-4 h-4" />
          </button>
        </div>
      </div>

      <!-- Sekmeler -->
      <div class="max-w-7xl mx-auto px-4 sm:px-6 flex gap-1 overflow-x-auto">
        <button
          v-for="tab in tabs"
          :key="tab.id"
          @click="activeTab = tab.id"
          :class="activeTab === tab.id
            ? 'border-emerald-600 text-emerald-700 bg-emerald-50 dark:border-emerald-400 dark:text-emerald-300 dark:bg-emerald-500/15'
            : 'border-transparent text-slate-600 dark:text-slate-300 hover:text-slate-900 dark:hover:text-white'"
          class="inline-flex items-center gap-1.5 px-4 py-2.5 text-xs font-semibold border-b-2 whitespace-nowrap transition cursor-pointer"
        >
          <component :is="tab.icon" class="w-4 h-4" />
          {{ tab.label }}
        </button>
      </div>
    </header>

    <main class="max-w-7xl mx-auto px-4 sm:px-6 py-6 relative z-10">
      <DashboardView
        v-if="activeTab === 'dashboard' && dashboardData"
        :data="dashboardData"
        :marketRates="marketRates"
        @openAdd="showAddModal = true"
        @navigate="activeTab = $event"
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
        @refresh="loadAll"
        @refreshRates="refreshRates"
      />
      <BillsView
        v-else-if="activeTab === 'bills'"
        :bills="bills"
        :categories="categories"
        @refresh="loadAll"
      />
      <ShoppingView
        v-else-if="activeTab === 'shopping'"
        :items="shoppingItems"
        :categories="categories"
        @refresh="loadAll"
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
      @close="showAddModal = false"
      @saved="loadAll"
    />
  </div>
</template>
