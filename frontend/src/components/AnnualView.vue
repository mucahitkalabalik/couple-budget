<script setup>
import { ref, computed, watch } from 'vue';
import {
  Chart as ChartJS,
  CategoryScale,
  LinearScale,
  BarElement,
  PointElement,
  LineElement,
  Filler,
  Tooltip,
  Legend
} from 'chart.js';
import { Bar, Line } from 'vue-chartjs';
import { TrendingUp, PiggyBank, ArrowUpRight, ArrowDownRight } from 'lucide-vue-next';
import { api } from '../utils/api';
import { formatTRY } from '../utils/format';

ChartJS.register(CategoryScale, LinearScale, BarElement, PointElement, LineElement, Filler, Tooltip, Legend);

const props = defineProps({
  year: { type: Number, required: true }
});

const annual = ref(null);
const loading = ref(true);

async function loadAnnual() {
  loading.value = true;
  try {
    annual.value = await api.getAnnual(props.year);
  } finally {
    loading.value = false;
  }
}

watch(() => props.year, loadAnnual, { immediate: true });

const barData = computed(() => ({
  labels: annual.value?.months.map((m) => m.label) || [],
  datasets: [
    {
      label: 'Gelir',
      data: annual.value?.months.map((m) => m.income) || [],
      backgroundColor: '#10b981',
      borderRadius: 5
    },
    {
      label: 'Harcama + Masraf',
      data: annual.value?.months.map((m) => m.outflow) || [],
      backgroundColor: '#f97316',
      borderRadius: 5
    },
    {
      label: 'Aylık Birikim',
      data: annual.value?.months.map((m) => m.savings) || [],
      backgroundColor: '#0ea5e9',
      borderRadius: 5
    }
  ]
}));

const lineData = computed(() => ({
  labels: annual.value?.months.map((m) => m.label) || [],
  datasets: [
    {
      label: 'Kümülatif Birikim (₺)',
      data: annual.value?.months.map((m) => m.cumulativeSavings) || [],
      borderColor: '#0ea5e9',
      backgroundColor: 'rgba(14, 165, 233, 0.15)',
      fill: true,
      tension: 0.35
    }
  ]
}));

const chartOptions = {
  responsive: true,
  maintainAspectRatio: false,
  plugins: { legend: { position: 'bottom', labels: { boxWidth: 10, usePointStyle: true } } },
  scales: { y: { beginAtZero: true } }
};
</script>

<template>
  <div v-if="loading" class="py-12 text-center text-sm text-slate-500">Yıllık veriler yükleniyor...</div>

  <div v-else-if="annual" class="space-y-6">
    <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
      <div class="bg-white rounded-2xl p-4 border border-slate-100 shadow-xs">
        <div class="flex items-center justify-between text-xs text-slate-500 mb-2">
          <span>{{ annual.year }} Toplam Gelir</span>
          <ArrowUpRight class="w-4 h-4 text-emerald-600" />
        </div>
        <p class="text-xl font-bold text-slate-900">{{ formatTRY(annual.totals.totalIncome) }}</p>
      </div>

      <div class="bg-white rounded-2xl p-4 border border-slate-100 shadow-xs">
        <div class="flex items-center justify-between text-xs text-slate-500 mb-2">
          <span>{{ annual.year }} Toplam Gider</span>
          <ArrowDownRight class="w-4 h-4 text-orange-600" />
        </div>
        <p class="text-xl font-bold text-slate-900">{{ formatTRY(annual.totals.totalOutflow) }}</p>
      </div>

      <div class="bg-white rounded-2xl p-4 border border-slate-100 shadow-xs">
        <div class="flex items-center justify-between text-xs text-slate-500 mb-2">
          <span>{{ annual.year }} Yıllık Birikim</span>
          <PiggyBank class="w-4 h-4 text-sky-600" />
        </div>
        <p class="text-xl font-bold text-sky-600">{{ formatTRY(annual.totals.totalSavings) }}</p>
      </div>

      <div class="bg-white rounded-2xl p-4 border border-slate-100 shadow-xs">
        <div class="flex items-center justify-between text-xs text-slate-500 mb-2">
          <span>Tasarruf Oranı</span>
          <TrendingUp class="w-4 h-4 text-emerald-600" />
        </div>
        <p class="text-xl font-bold text-emerald-600">%{{ annual.totals.savingsRate }}</p>
      </div>
    </div>

    <div class="grid grid-cols-1 lg:grid-cols-2 gap-4">
      <div class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs">
        <h3 class="text-sm font-bold text-slate-900 mb-4">{{ annual.year }} Aylık Gelir / Gider / Birikim</h3>
        <div class="h-72">
          <Bar :data="barData" :options="chartOptions" />
        </div>
      </div>

      <div class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs">
        <h3 class="text-sm font-bold text-slate-900 mb-4">{{ annual.year }} Kümülatif Birikim Büyümesi</h3>
        <div class="h-72">
          <Line :data="lineData" :options="chartOptions" />
        </div>
      </div>
    </div>
  </div>
</template>
