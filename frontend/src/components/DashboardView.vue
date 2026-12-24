<script setup>
import { ref, computed } from 'vue';
import {
  Chart as ChartJS,
  CategoryScale,
  LinearScale,
  BarElement,
  ArcElement,
  Tooltip,
  Legend
} from 'chart.js';
import { Bar, Doughnut } from 'vue-chartjs';
import {
  ArrowUpRight,
  ArrowDownRight,
  Receipt,
  PiggyBank,
  Wallet,
  Plus,
  BellRing,
  Zap,
  X
} from 'lucide-vue-next';
import { api } from '../utils/api';
import { formatTRY, formatDateTR, TYPE_META } from '../utils/format';
import CurrencyInput from './CurrencyInput.vue';

ChartJS.register(CategoryScale, LinearScale, BarElement, ArcElement, Tooltip, Legend);

const props = defineProps({
  data: { type: Object, required: true },
  marketRates: { type: Object, default: null },
  quickTemplates: { type: Array, default: () => [] },
  categories: { type: Array, default: () => [] }
});

const emit = defineEmits(['openAdd', 'navigate', 'refresh']);

const usingTemplateId = ref(null);
const showNewTpl = ref(false);
const creatingTpl = ref(false);
const newTpl = ref({ title: '', amount: '', categoryId: null });
const expenseCats = computed(() => props.categories.filter((c) => c.typeId === 2 || c.typeId === 3));

async function useTemplate(tpl) {
  if (usingTemplateId.value) return;
  usingTemplateId.value = tpl.id;
  try {
    await api.useQuickTemplate(tpl.id);
    emit('refresh');
  } finally {
    usingTemplateId.value = null;
  }
}

async function createTemplate() {
  if (creatingTpl.value) return;
  creatingTpl.value = true;
  try {
    const catId = newTpl.value.categoryId || expenseCats.value[0]?.id;
    await api.createQuickTemplate({
      title: newTpl.value.title,
      amount: Number(newTpl.value.amount),
      categoryId: catId
    });
    newTpl.value = { title: '', amount: '', categoryId: null };
    showNewTpl.value = false;
    emit('refresh');
  } finally {
    creatingTpl.value = false;
  }
}

async function deleteTemplate(id) {
  await api.deleteQuickTemplate(id);
  emit('refresh');
}

const ratesList = computed(() => props.marketRates?.rates || []);

const s = computed(() => props.data.summary);

const budgetUsagePct = computed(() => {
  if (!s.value.monthlySpendingLimit) return 0;
  return Math.min(100, Math.round((s.value.totalOutflow / s.value.monthlySpendingLimit) * 100));
});

const barData = computed(() => ({
  labels: props.data.monthlyTrend.map((m) => m.label),
  datasets: [
    {
      label: 'Gelir',
      data: props.data.monthlyTrend.map((m) => m.income),
      backgroundColor: '#10b981',
      borderRadius: 6
    },
    {
      label: 'Harcama',
      data: props.data.monthlyTrend.map((m) => m.expense),
      backgroundColor: '#f97316',
      borderRadius: 6
    },
    {
      label: 'Masraf',
      data: props.data.monthlyTrend.map((m) => m.fixedCost),
      backgroundColor: '#6366f1',
      borderRadius: 6
    },
    {
      label: 'Birikim',
      data: props.data.monthlyTrend.map((m) => m.savings),
      backgroundColor: '#0ea5e9',
      borderRadius: 6
    }
  ]
}));

const barOptions = {
  responsive: true,
  maintainAspectRatio: false,
  plugins: {
    legend: { position: 'bottom', labels: { boxWidth: 10, usePointStyle: true } }
  },
  scales: {
    y: {
      beginAtZero: true,
      grid: { color: '#f1f5f9' }
    },
    x: {
      grid: { display: false }
    }
  }
};

const doughnutData = computed(() => ({
  labels: props.data.categoryBreakdown.map((c) => c.name),
  datasets: [
    {
      data: props.data.categoryBreakdown.map((c) => c.amount),
      backgroundColor: props.data.categoryBreakdown.map((c) => c.color),
      borderWidth: 2,
      borderColor: '#ffffff'
    }
  ]
}));

const doughnutOptions = {
  responsive: true,
  maintainAspectRatio: false,
  cutout: '64%',
  plugins: {
    legend: { position: 'bottom', labels: { boxWidth: 10, usePointStyle: true } }
  }
};
</script>

<template>
  <div class="space-y-6">
    <!-- Canlı Döviz & Altın Özeti -->
    <div v-if="ratesList.length > 0" class="bg-white rounded-2xl px-4 py-3 border border-slate-100 shadow-xs flex flex-wrap items-center justify-between gap-3">
      <span class="text-xs font-bold text-slate-700">Canlı Kurlar:</span>
      <div class="flex flex-wrap items-center gap-4 text-xs">
        <div v-for="r in ratesList" :key="r.code" class="flex items-center gap-1.5">
          <span class="text-slate-500 font-medium">{{ r.name }}:</span>
          <strong class="text-slate-900">{{ formatTRY(r.sell) }}</strong>
          <span :class="r.change.includes('-') ? 'text-rose-600' : 'text-emerald-600'" class="text-[11px]">{{ r.change }}</span>
        </div>
      </div>
    </div>

    <!-- Hızlı İşlem Şablonları -->
    <div class="bg-white rounded-2xl p-4 border border-slate-100 shadow-xs space-y-3">
      <div class="flex items-center justify-between gap-2">
        <div class="flex items-center gap-1.5 text-xs font-bold text-slate-800">
          <Zap class="w-4 h-4 text-amber-500" /> Hızlı İşlem Şablonları (Tek Tıkla Ekle)
        </div>
        <button @click="showNewTpl = !showNewTpl" class="text-xs font-semibold text-emerald-600 hover:text-emerald-700 cursor-pointer">
          {{ showNewTpl ? 'Kapat' : '+ Şablon Ekle' }}
        </button>
      </div>

      <form v-if="showNewTpl" @submit.prevent="createTemplate" class="grid grid-cols-1 sm:grid-cols-4 gap-2 pt-1">
        <input v-model="newTpl.title" type="text" required placeholder="Örn: Haftalık Market" class="px-3 py-1.5 rounded-xl border border-slate-200 text-xs" />
        <CurrencyInput v-model="newTpl.amount" required placeholder="Tutar (₺)" class="px-3 py-1.5 rounded-xl border border-slate-200 text-xs" />
        <select v-model="newTpl.categoryId" class="px-3 py-1.5 rounded-xl border border-slate-200 text-xs bg-white">
          <option v-for="c in expenseCats" :key="c.id" :value="c.id">{{ c.name }}</option>
        </select>
        <button :disabled="creatingTpl" type="submit" class="py-1.5 px-3 rounded-xl bg-emerald-600 text-white text-xs font-semibold disabled:opacity-60 cursor-pointer">
          {{ creatingTpl ? 'Kaydediliyor...' : 'Şablon Kaydet' }}
        </button>
      </form>

      <div v-if="quickTemplates.length === 0" class="text-xs text-slate-400">
        Sık yaptığınız harcamalar için "+ Şablon Ekle" ile tek tıkla ekleme kısayolu oluşturabilirsiniz.
      </div>
      <div v-else class="flex flex-wrap gap-2">
        <div v-for="tpl in quickTemplates" :key="tpl.id"
          class="inline-flex items-center rounded-xl border border-slate-200 bg-slate-50 overflow-hidden">
          <button :disabled="usingTemplateId === tpl.id" @click="useTemplate(tpl)"
            class="px-3 py-1.5 text-xs font-semibold text-slate-800 hover:bg-emerald-50 hover:text-emerald-700 disabled:opacity-50 cursor-pointer transition">
            ⚡ {{ usingTemplateId === tpl.id ? 'Ekleniyor...' : `${tpl.title} · ${formatTRY(tpl.amount)}` }}
          </button>
          <button @click="deleteTemplate(tpl.id)" title="Şablonu sil" class="px-2 py-1.5 text-slate-400 hover:text-rose-600 border-l border-slate-200 cursor-pointer">
            <X class="w-3 h-3" />
          </button>
        </div>
      </div>
    </div>

    <!-- Özet Kartlar -->
    <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-4">
      <div class="bg-white rounded-2xl p-4 border border-slate-100 shadow-xs">
        <div class="flex items-center justify-between text-xs font-medium text-slate-500 mb-2">
          <span>Toplam Gelir</span>
          <span class="p-1.5 rounded-lg bg-emerald-50 text-emerald-600"><ArrowUpRight class="w-4 h-4" /></span>
        </div>
        <p class="text-xl font-bold text-slate-900">{{ formatTRY(s.totalIncome) }}</p>
      </div>

      <div class="bg-white rounded-2xl p-4 border border-slate-100 shadow-xs">
        <div class="flex items-center justify-between text-xs font-medium text-slate-500 mb-2">
          <span>Harcamalar</span>
          <span class="p-1.5 rounded-lg bg-orange-50 text-orange-600"><ArrowDownRight class="w-4 h-4" /></span>
        </div>
        <p class="text-xl font-bold text-slate-900">{{ formatTRY(s.totalExpense) }}</p>
      </div>

      <div class="bg-white rounded-2xl p-4 border border-slate-100 shadow-xs">
        <div class="flex items-center justify-between text-xs font-medium text-slate-500 mb-2">
          <span>Sabit Masraflar</span>
          <span class="p-1.5 rounded-lg bg-indigo-50 text-indigo-600"><Receipt class="w-4 h-4" /></span>
        </div>
        <p class="text-xl font-bold text-slate-900">{{ formatTRY(s.totalFixedCost) }}</p>
      </div>

      <div class="bg-white rounded-2xl p-4 border border-slate-100 shadow-xs">
        <div class="flex items-center justify-between text-xs font-medium text-slate-500 mb-2">
          <span>Bu Ay Birikim</span>
          <span class="p-1.5 rounded-lg bg-sky-50 text-sky-600"><PiggyBank class="w-4 h-4" /></span>
        </div>
        <p class="text-xl font-bold text-sky-700">{{ formatTRY(s.totalSavings) }}</p>
      </div>

      <div class="bg-white rounded-2xl p-4 border border-slate-100 shadow-xs">
        <div class="flex items-center justify-between text-xs font-medium text-slate-500 mb-2">
          <span>Kalan Net Bakiye</span>
          <span class="p-1.5 rounded-lg bg-slate-100 text-slate-700"><Wallet class="w-4 h-4" /></span>
        </div>
        <p :class="s.netRemaining >= 0 ? 'text-emerald-700' : 'text-rose-600'" class="text-xl font-bold">
          {{ formatTRY(s.netRemaining) }}
        </p>
      </div>
    </div>

    <!-- Bütçe Limiti, Gelecek Ay Yükü ve Ödenmemiş Faturalar -->
    <div class="grid grid-cols-1 lg:grid-cols-3 gap-4">
      <div class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs">
        <div class="flex items-center justify-between mb-2">
          <div>
            <h3 class="text-sm font-bold text-slate-900">Aylık Harcama + Masraf Limiti</h3>
            <p class="text-xs text-slate-500">
              {{ formatTRY(s.totalOutflow) }} / {{ formatTRY(s.monthlySpendingLimit) }} kullanıldı
            </p>
          </div>
          <span
            :class="budgetUsagePct >= 90 ? 'bg-rose-50 text-rose-700' : 'bg-emerald-50 text-emerald-700'"
            class="px-2.5 py-1 rounded-full text-xs font-bold"
          >
            %{{ budgetUsagePct }}
          </span>
        </div>
        <div class="w-full h-3 bg-slate-100 rounded-full overflow-hidden">
          <div
            class="h-full rounded-full transition-all duration-500"
            :class="budgetUsagePct >= 90 ? 'bg-rose-500' : budgetUsagePct >= 75 ? 'bg-amber-500' : 'bg-emerald-500'"
            :style="{ width: `${budgetUsagePct}%` }"
          ></div>
        </div>
      </div>

      <div class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs">
        <p class="text-xs font-medium text-slate-500 mb-1">Gelecek Ay Sabit + Taksit Yükü</p>
        <p class="text-lg font-bold text-slate-900">{{ formatTRY(data.nextMonthLoad?.combinedTotal || 0) }}</p>
        <p class="text-xs text-slate-500 mt-1">
          Sabit Faturalar: {{ formatTRY(data.nextMonthLoad?.recurringBillsTotal || 0) }} ·
          Taksitler: {{ formatTRY(data.nextMonthLoad?.installmentsTotal || 0) }}
        </p>
      </div>

      <div
        @click="$emit('navigate', 'bills')"
        class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs flex items-center justify-between cursor-pointer hover:border-indigo-200 transition"
      >
        <div>
          <p class="text-xs font-medium text-slate-500 mb-1">Bu Ay Bekleyen Faturalar</p>
          <p class="text-lg font-bold text-slate-900">
            {{ data.billsOverview.unpaidCount }} adet · {{ formatTRY(data.billsOverview.unpaidTotal) }}
          </p>
          <p class="text-xs text-indigo-600 font-medium mt-1">Ödeme yapmak için tıklayın →</p>
        </div>
        <div class="p-3 rounded-2xl bg-indigo-50 text-indigo-600">
          <BellRing class="w-6 h-6" />
        </div>
      </div>
    </div>

    <!-- Kategori Limitleri ve Eşler Arası Ortak Harcama Dengesi -->
    <div v-if="(data.categoryLimits && data.categoryLimits.length > 0) || data.sharedBalance?.totalSharedOutflow > 0"
      class="grid grid-cols-1 lg:grid-cols-2 gap-4">
      <div v-if="data.categoryLimits && data.categoryLimits.length > 0" class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs space-y-3">
        <h3 class="text-sm font-bold text-slate-900">Kategori Bütçe Limitleri</h3>
        <div v-for="cl in data.categoryLimits" :key="cl.categoryId" class="space-y-1">
          <div class="flex items-center justify-between text-xs">
            <span class="font-medium text-slate-700">{{ cl.name }}</span>
            <span :class="cl.percentage >= 100 ? 'text-rose-600 font-bold' : cl.percentage >= 80 ? 'text-amber-600 font-semibold' : 'text-slate-500'">
              {{ formatTRY(cl.spent) }} / {{ formatTRY(cl.limit) }} (%{{ cl.percentage }})
            </span>
          </div>
          <div class="w-full h-2 bg-slate-100 rounded-full overflow-hidden">
            <div class="h-full rounded-full transition-all"
              :class="cl.percentage >= 100 ? 'bg-rose-500' : cl.percentage >= 80 ? 'bg-amber-500' : 'bg-emerald-500'"
              :style="{ width: `${Math.min(100, cl.percentage)}%` }"></div>
          </div>
        </div>
      </div>

      <div v-if="data.sharedBalance?.totalSharedOutflow > 0" class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs space-y-3">
        <div class="flex items-center justify-between">
          <h3 class="text-sm font-bold text-slate-900">Eşler Arası Ortak Gider Dengesi</h3>
          <span class="text-xs text-slate-500">Toplam: {{ formatTRY(data.sharedBalance.totalSharedOutflow) }}</span>
        </div>
        <div class="w-full h-4 rounded-full overflow-hidden flex bg-slate-100">
          <div v-for="m in data.sharedBalance.members" :key="m.userId"
            :style="{ width: `${m.percentage}%`, backgroundColor: m.avatarColor }"
            class="h-full transition-all duration-500"
            :title="`${m.displayName}: %${m.percentage}`"></div>
        </div>
        <div class="flex flex-wrap gap-4 text-xs">
          <div v-for="m in data.sharedBalance.members" :key="m.userId" class="flex items-center gap-2">
            <span class="w-2.5 h-2.5 rounded-full" :style="{ backgroundColor: m.avatarColor }"></span>
            <span class="font-medium text-slate-700">{{ m.displayName }}:</span>
            <strong class="text-slate-900">{{ formatTRY(m.paid) }} (%{{ m.percentage }})</strong>
          </div>
        </div>
      </div>
    </div>

    <!-- Grafikler -->
    <div class="grid grid-cols-1 lg:grid-cols-3 gap-4">
      <div class="lg:col-span-2 bg-white rounded-2xl p-5 border border-slate-100 shadow-xs">
        <h3 class="text-sm font-bold text-slate-900 mb-4">Son 6 Aylık Gelir, Harcama, Masraf & Birikim</h3>
        <div class="h-64">
          <Bar :data="barData" :options="barOptions" />
        </div>
      </div>

      <div class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs">
        <h3 class="text-sm font-bold text-slate-900 mb-4">Harcama & Masraf Dağılımı</h3>
        <div v-if="data.categoryBreakdown.length > 0" class="h-64">
          <Doughnut :data="doughnutData" :options="doughnutOptions" />
        </div>
        <div v-else class="h-64 flex items-center justify-center text-sm text-slate-400">
          Bu ay henüz harcama yok
        </div>
      </div>
    </div>

    <!-- Eşler Katkı Özeti & Son İşlemler -->
    <div class="grid grid-cols-1 lg:grid-cols-3 gap-4">
      <div class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs space-y-4">
        <h3 class="text-sm font-bold text-slate-900">Hane Üyeleri Özeti (Bu Ay)</h3>
        <div v-for="m in data.partnerBreakdown" :key="m.userId" class="p-3.5 rounded-xl bg-slate-50 border border-slate-100 space-y-2">
          <div class="flex items-center gap-2.5">
            <span class="w-7 h-7 rounded-full text-white text-xs font-bold flex items-center justify-center" :style="{ backgroundColor: m.avatarColor }">
              {{ m.displayName.slice(0, 1).toUpperCase() }}
            </span>
            <span class="font-semibold text-sm text-slate-900">{{ m.displayName }}</span>
          </div>
          <div class="grid grid-cols-2 gap-2 text-xs">
            <div><span class="text-slate-500">Gelir:</span> <strong class="text-emerald-600">{{ formatTRY(m.income) }}</strong></div>
            <div><span class="text-slate-500">Harcama:</span> <strong class="text-orange-600">{{ formatTRY(m.expense) }}</strong></div>
            <div><span class="text-slate-500">Masraf:</span> <strong class="text-indigo-600">{{ formatTRY(m.fixedCost) }}</strong></div>
            <div><span class="text-slate-500">Birikim:</span> <strong class="text-sky-600">{{ formatTRY(m.savings) }}</strong></div>
          </div>
        </div>
      </div>

      <div class="lg:col-span-2 bg-white rounded-2xl p-5 border border-slate-100 shadow-xs">
        <div class="flex items-center justify-between mb-4">
          <h3 class="text-sm font-bold text-slate-900">Son İşlemler</h3>
          <div class="flex items-center gap-2">
            <button @click="$emit('navigate', 'transactions')" class="text-xs font-medium text-slate-600 hover:text-slate-900 cursor-pointer">
              Tümünü Gör
            </button>
            <button @click="$emit('openAdd')" class="inline-flex items-center gap-1 px-3 py-1.5 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-semibold cursor-pointer">
              <Plus class="w-3.5 h-3.5" /> İşlem Ekle
            </button>
          </div>
        </div>

        <div v-if="data.recentTransactions.length === 0" class="py-10 text-center text-sm text-slate-400">
          Bu dönem için henüz işlem kaydı yok.
        </div>
        <div v-else class="divide-y divide-slate-100">
          <div v-for="tx in data.recentTransactions" :key="tx.id" class="py-3 flex items-center justify-between gap-3">
            <div class="flex items-center gap-3 min-w-0">
              <span class="w-2.5 h-2.5 rounded-full shrink-0" :style="{ backgroundColor: tx.categoryColor || '#64748b' }"></span>
              <div class="min-w-0">
                <p class="text-sm font-medium text-slate-900 truncate">{{ tx.title }}</p>
                <p class="text-xs text-slate-500">
                  {{ tx.categoryName }} · {{ formatDateTR(tx.transactionDate) }} ·
                  <span class="font-medium" :style="{ color: tx.ownerColor }">{{ tx.ownerName }}</span>
                </p>
              </div>
            </div>
            <div class="text-right shrink-0">
              <p :class="TYPE_META[tx.type]?.text" class="text-sm font-bold">
                {{ TYPE_META[tx.type]?.sign }}{{ formatTRY(tx.amount) }}
              </p>
              <span :class="TYPE_META[tx.type]?.badge" class="inline-block px-2 py-0.5 rounded-md text-[10px] font-semibold ring-1 ring-inset">
                {{ TYPE_META[tx.type]?.label }}
              </span>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
