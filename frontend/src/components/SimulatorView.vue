<script setup>
import { ref, computed, watch } from 'vue';
import {
  Chart as ChartJS,
  CategoryScale,
  LinearScale,
  PointElement,
  LineElement,
  Filler,
  Tooltip,
  Legend
} from 'chart.js';
import { Line } from 'vue-chartjs';
import { SlidersHorizontal, Sparkles, CreditCard, TrendingUp } from 'lucide-vue-next';
import { formatTRY } from '../utils/format';
import CurrencyInput from './CurrencyInput.vue';

ChartJS.register(CategoryScale, LinearScale, PointElement, LineElement, Filler, Tooltip, Legend);

const props = defineProps({
  dashboardData: { type: Object, default: null },
  goals: { type: Array, default: () => [] }
});

// 1. Hedefe Ulaşma Simülatörü
const selectedGoalId = ref(null);
const targetAmount = ref(300000);
const currentSaved = ref(50000);
const baseMonthlySavings = ref(15000);
const extraMonthlySavings = ref(5000);

watch(
  () => [props.goals, props.dashboardData],
  () => {
    if (props.goals.length > 0 && selectedGoalId.value === null) {
      const first = props.goals[0];
      selectedGoalId.value = first.id;
      targetAmount.value = Number(first.targetAmount || 300000);
      currentSaved.value = Number(first.currentAmount || 0);
    }
    if (props.dashboardData?.summary?.totalSavings > 0) {
      baseMonthlySavings.value = Number(props.dashboardData.summary.totalSavings);
    }
  },
  { immediate: true }
);

function selectGoal(id) {
  selectedGoalId.value = id;
  if (!id) return;
  const g = props.goals.find((x) => x.id === id);
  if (g) {
    targetAmount.value = Number(g.targetAmount);
    currentSaved.value = Number(g.currentAmount);
  }
}

const remainingToGoal = computed(() => Math.max(0, Number(targetAmount.value || 0) - Number(currentSaved.value || 0)));

const baseMonthsNeeded = computed(() => {
  const m = Number(baseMonthlySavings.value || 0);
  return m > 0 ? Math.ceil(remainingToGoal.value / m) : null;
});

const simMonthsNeeded = computed(() => {
  const m = Number(baseMonthlySavings.value || 0) + Number(extraMonthlySavings.value || 0);
  return m > 0 ? Math.ceil(remainingToGoal.value / m) : null;
});

const monthsSaved = computed(() => {
  if (baseMonthsNeeded.value === null || simMonthsNeeded.value === null) return 0;
  return Math.max(0, baseMonthsNeeded.value - simMonthsNeeded.value);
});

const chartHorizon = computed(() => {
  const maxM = Math.max(baseMonthsNeeded.value || 12, 12);
  return Math.min(36, Math.max(6, maxM));
});

const simChartData = computed(() => {
  const labels = [];
  const baseSeries = [];
  const simSeries = [];
  const cur = Number(currentSaved.value || 0);
  const tgt = Number(targetAmount.value || 0);
  const baseAdd = Number(baseMonthlySavings.value || 0);
  const simAdd = baseAdd + Number(extraMonthlySavings.value || 0);

  for (let i = 0; i <= chartHorizon.value; i++) {
    labels.push(i === 0 ? 'Bugün' : `${i}. Ay`);
    baseSeries.push(Math.min(tgt, cur + baseAdd * i));
    simSeries.push(Math.min(tgt, cur + simAdd * i));
  }

  return {
    labels,
    datasets: [
      {
        label: 'Mevcut Birikim Hızı',
        data: baseSeries,
        borderColor: '#94a3b8',
        borderDash: [5, 5],
        tension: 0.25
      },
      {
        label: 'Simüle Edilen Plan (+Ekstra)',
        data: simSeries,
        borderColor: '#10b981',
        backgroundColor: 'rgba(16, 185, 129, 0.14)',
        fill: true,
        tension: 0.25
      }
    ]
  };
});

const chartOptions = {
  responsive: true,
  maintainAspectRatio: false,
  plugins: { legend: { position: 'bottom', labels: { boxWidth: 10, usePointStyle: true } } },
  scales: { y: { beginAtZero: true } }
};

// 2. Yeni Taksit / Nakit Akışı Simülatörü
const plannedPurchase = ref(60000);
const plannedInstallments = ref(12);
const incomeDelta = ref(0);

const monthlyInstallmentLoad = computed(() => {
  const inst = Math.max(1, Number(plannedInstallments.value || 1));
  return Math.round(Number(plannedPurchase.value || 0) / inst);
});

const currentNetRemaining = computed(() => Number(props.dashboardData?.summary?.netRemaining || 0));

const simulatedNetRemaining = computed(() =>
  currentNetRemaining.value + Number(incomeDelta.value || 0) - monthlyInstallmentLoad.value
);
</script>

<template>
  <div class="space-y-6">
    <!-- Başlık -->
    <div class="bg-gradient-to-r from-violet-600 to-indigo-600 rounded-2xl p-6 text-white shadow-sm flex items-center gap-4">
      <div class="p-3 rounded-2xl bg-white/15">
        <SlidersHorizontal class="w-7 h-7" />
      </div>
      <div>
        <h2 class="text-lg font-bold">What-If? Finansal Simülatör</h2>
        <p class="text-xs text-violet-100">
          "Ayda biraz daha biriktirirsek hedefe ne zaman ulaşırız?" veya "Yeni taksit alırsak bütçemiz nasıl etkilenir?" sorularını anlık test edin.
        </p>
      </div>
    </div>

    <!-- 1. Hedef Simülatörü -->
    <div class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs space-y-5">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <h3 class="text-sm font-bold text-slate-900 flex items-center gap-2">
          <Sparkles class="w-4 h-4 text-emerald-600" /> Hedefe Ulaşma Simülasyonu
        </h3>
        <select v-if="goals.length > 0" :value="selectedGoalId" @change="selectGoal(Number($event.target.value))"
          class="px-3 py-1.5 rounded-xl border border-slate-200 text-xs bg-white">
          <option v-for="g in goals" :key="g.id" :value="g.id">Hedef: {{ g.title }}</option>
        </select>
      </div>

      <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">Hedef Tutar (₺)</label>
          <CurrencyInput v-model="targetAmount" class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
        </div>
        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">Mevcut Birikim (₺)</label>
          <CurrencyInput v-model="currentSaved" class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
        </div>
        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">Aylık Düzenli Birikim (₺)</label>
          <CurrencyInput v-model="baseMonthlySavings" class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
        </div>
        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">
            Ekstra Aylık Birikim: <strong class="text-emerald-600">+{{ formatTRY(extraMonthlySavings) }}</strong>
          </label>
          <input v-model.number="extraMonthlySavings" type="range" min="0" max="50000" step="500"
            class="w-full accent-emerald-600 mt-2 cursor-pointer" />
        </div>
      </div>

      <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
        <div class="p-3.5 rounded-xl bg-slate-50 border border-slate-100">
          <p class="text-[11px] text-slate-500">Mevcut Hızla Hedefe Kalan</p>
          <p class="text-lg font-bold text-slate-800">
            {{ baseMonthsNeeded === null ? '—' : baseMonthsNeeded === 0 ? 'Hedefe Ulaşıldı!' : `${baseMonthsNeeded} Ay` }}
          </p>
        </div>
        <div class="p-3.5 rounded-xl bg-emerald-50 border border-emerald-200">
          <p class="text-[11px] text-emerald-700">Ekstra Birikimle Hedefe Kalan</p>
          <p class="text-lg font-bold text-emerald-700">
            {{ simMonthsNeeded === null ? '—' : simMonthsNeeded === 0 ? 'Hedefe Ulaşıldı!' : `${simMonthsNeeded} Ay` }}
          </p>
        </div>
        <div class="p-3.5 rounded-xl bg-indigo-50 border border-indigo-200">
          <p class="text-[11px] text-indigo-700">Kazanılan Zaman</p>
          <p class="text-lg font-bold text-indigo-700">
            {{ monthsSaved > 0 ? `${monthsSaved} Ay Daha Erken!` : 'Aynı Süre' }}
          </p>
        </div>
      </div>

      <div class="h-64">
        <Line :data="simChartData" :options="chartOptions" />
      </div>
    </div>

    <!-- 2. Taksit & Nakit Akışı Simülatörü -->
    <div class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs space-y-4">
      <h3 class="text-sm font-bold text-slate-900 flex items-center gap-2">
        <CreditCard class="w-4 h-4 text-indigo-600" /> Yeni Harcama / Taksit Etkisi Simülatörü
      </h3>

      <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">Almayı Düşündüğünüz Tutar (₺)</label>
          <CurrencyInput v-model="plannedPurchase" class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
        </div>
        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">
            Taksit Sayısı: <strong>{{ plannedInstallments }} Ay</strong>
          </label>
          <input v-model.number="plannedInstallments" type="range" min="1" max="24" step="1"
            class="w-full accent-indigo-600 mt-2 cursor-pointer" />
        </div>
        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">Ek Aylık Gelir Artışı (₺)</label>
          <CurrencyInput v-model="incomeDelta" class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
        </div>
      </div>

      <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
        <div class="p-3.5 rounded-xl bg-slate-50 border border-slate-100">
          <p class="text-[11px] text-slate-500">Bu Ayki Net Kalan Bakiye</p>
          <p class="text-lg font-bold text-slate-900">{{ formatTRY(currentNetRemaining) }}</p>
        </div>
        <div class="p-3.5 rounded-xl bg-indigo-50 border border-indigo-200">
          <p class="text-[11px] text-indigo-700">Aylık Yeni Taksit Yükü</p>
          <p class="text-lg font-bold text-indigo-700">-{{ formatTRY(monthlyInstallmentLoad) }} / ay</p>
        </div>
        <div :class="simulatedNetRemaining >= 0 ? 'bg-emerald-50 border-emerald-200' : 'bg-rose-50 border-rose-200'"
          class="p-3.5 rounded-xl border">
          <p class="text-[11px]" :class="simulatedNetRemaining >= 0 ? 'text-emerald-700' : 'text-rose-700'">
            Simülasyon Sonrası Aylık Kalan
          </p>
          <p class="text-lg font-bold flex items-center gap-1.5" :class="simulatedNetRemaining >= 0 ? 'text-emerald-700' : 'text-rose-700'">
            <TrendingUp class="w-4 h-4" /> {{ formatTRY(simulatedNetRemaining) }}
          </p>
        </div>
      </div>
    </div>
  </div>
</template>
