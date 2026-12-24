<script setup>
import { ref, computed } from 'vue';
import { PiggyBank, Plus, Trash2, Sparkles, RefreshCw, Coins } from 'lucide-vue-next';
import { api } from '../utils/api';
import { formatTRY, formatDateTR } from '../utils/format';

const props = defineProps({
  goals: { type: Array, default: () => [] },
  marketRates: { type: Object, default: null }
});

const emit = defineEmits(['refresh', 'refreshRates']);

const showNew = ref(false);
const refreshing = ref(false);
const displayUnit = ref('TRY'); // TRY, GRAM, CEYREK, YARIM, USD, EUR

const newGoal = ref({ title: '', targetAmount: '', currentAmount: 0, assetType: 'Gram Altın', color: '#10b981', targetDate: '' });

const activeContributeId = ref(null);
const contributeAmount = ref('');
const contributeUnit = ref('TRY');
const contributeNote = ref('');

const ratesList = computed(() => props.marketRates?.rates || []);

const rateMap = computed(() => {
  const map = {};
  for (const r of ratesList.value) {
    map[r.code] = r;
  }
  return map;
});

const unitLabels = {
  TRY: 'TL (₺)',
  GRAM: 'Gram Altın',
  CEYREK: 'Çeyrek Altın',
  YARIM: 'Yarım Altın',
  USD: 'Dolar ($)',
  EUR: 'Euro (€)'
};

function convertFromTRY(tryAmount, unitCode) {
  const val = Number(tryAmount || 0);
  if (unitCode === 'TRY') return formatTRY(val);
  const rate = rateMap.value[unitCode]?.sell;
  if (!rate || rate <= 0) return '—';
  const converted = val / rate;
  const formatted = new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 2 }).format(converted);
  if (unitCode === 'USD') return `$${formatted}`;
  if (unitCode === 'EUR') return `€${formatted}`;
  if (unitCode === 'GRAM') return `${formatted} gr`;
  if (unitCode === 'CEYREK') return `${formatted} çeyrek`;
  if (unitCode === 'YARIM') return `${formatted} yarım`;
  return formatted;
}

const totalSaved = computed(() => props.goals.reduce((sum, g) => sum + Number(g.currentAmount), 0));
const totalTarget = computed(() => props.goals.reduce((sum, g) => sum + Number(g.targetAmount), 0));

const contributeInTRY = computed(() => {
  const qty = Number(contributeAmount.value || 0);
  if (contributeUnit.value === 'TRY') return qty;
  const rate = rateMap.value[contributeUnit.value]?.sell || 0;
  return Math.round(qty * rate * 100) / 100;
});

async function handleRefreshRates() {
  refreshing.value = true;
  try {
    await emit('refreshRates');
  } finally {
    setTimeout(() => (refreshing.value = false), 400);
  }
}

async function createGoal() {
  await api.createSavings({
    ...newGoal.value,
    targetAmount: Number(newGoal.value.targetAmount),
    currentAmount: Number(newGoal.value.currentAmount || 0),
    targetDate: newGoal.value.targetDate || null
  });
  newGoal.value = { title: '', targetAmount: '', currentAmount: 0, assetType: 'Gram Altın', color: '#10b981', targetDate: '' };
  showNew.value = false;
  emit('refresh');
}

async function submitContribute(goalId) {
  const amountTRY = contributeInTRY.value;
  if (amountTRY <= 0) return;

  const autoNote = contributeUnit.value !== 'TRY'
    ? `${contributeAmount.value} ${unitLabels[contributeUnit.value]} (${contributeNote.value || 'Canlı kurdan'})`
    : contributeNote.value;

  await api.contributeSavings(goalId, {
    amount: amountTRY,
    note: autoNote
  });
  activeContributeId.value = null;
  contributeAmount.value = '';
  contributeUnit.value = 'TRY';
  contributeNote.value = '';
  emit('refresh');
}

async function removeGoal(id) {
  if (!confirm('Bu birikim hedefini silmek istiyor musunuz?')) return;
  await api.deleteSavings(id);
  emit('refresh');
}
</script>

<template>
  <div class="space-y-6">
    <!-- Canlı Kur ve Altın Şeridi -->
    <div v-if="ratesList.length > 0" class="bg-white rounded-2xl p-4 border border-slate-100 shadow-xs">
      <div class="flex flex-wrap items-center justify-between gap-2 mb-3">
        <div class="flex items-center gap-2">
          <Coins class="w-4 h-4 text-amber-500" />
          <h3 class="text-xs font-bold text-slate-800 uppercase tracking-wide">Güncel Döviz & Altın Kurları</h3>
          <span class="text-[11px] text-slate-400">({{ marketRates?.source }})</span>
        </div>
        <button @click="handleRefreshRates"
          class="inline-flex items-center gap-1 text-xs font-medium text-sky-600 hover:text-sky-700 cursor-pointer">
          <RefreshCw :class="{ 'animate-spin': refreshing }" class="w-3.5 h-3.5" /> Kurları Yenile
        </button>
      </div>
      <div class="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-5 gap-2.5">
        <div v-for="r in ratesList" :key="r.code" class="p-2.5 rounded-xl bg-slate-50 border border-slate-100">
          <div class="flex items-center justify-between text-[11px] text-slate-500 mb-0.5">
            <span class="font-semibold text-slate-700">{{ r.name }}</span>
            <span :class="r.change.includes('-') ? 'text-rose-600' : 'text-emerald-600'" class="font-medium">{{ r.change }}</span>
          </div>
          <p class="text-sm font-bold text-slate-900">{{ formatTRY(r.sell) }}</p>
          <p class="text-[10px] text-slate-400">Alış: {{ formatTRY(r.buy) }}</p>
        </div>
      </div>
    </div>

    <!-- Toplam Birikim Banner -->
    <div class="bg-gradient-to-r from-sky-600 to-emerald-600 rounded-2xl p-6 text-white space-y-4 shadow-sm">
      <div class="flex flex-wrap items-center justify-between gap-4">
        <div class="flex items-center gap-4">
          <div class="p-3 rounded-2xl bg-white/15">
            <PiggyBank class="w-8 h-8" />
          </div>
          <div>
            <p class="text-xs text-sky-100 font-medium">Toplam Birikim Portföyü</p>
            <p class="text-2xl font-bold">{{ convertFromTRY(totalSaved, displayUnit) }}</p>
            <p class="text-xs text-sky-100">Hedef Toplam: {{ convertFromTRY(totalTarget, displayUnit) }}</p>
          </div>
        </div>

        <div class="flex flex-wrap items-center gap-2">
          <select v-model="displayUnit"
            class="px-3 py-2 rounded-xl bg-white/15 text-white text-xs font-semibold border border-white/25 focus:outline-none">
            <option value="TRY" class="text-slate-900">Görünüm: TL (₺)</option>
            <option value="GRAM" class="text-slate-900">Görünüm: Gram Altın</option>
            <option value="CEYREK" class="text-slate-900">Görünüm: Çeyrek Altın</option>
            <option value="YARIM" class="text-slate-900">Görünüm: Yarım Altın</option>
            <option value="USD" class="text-slate-900">Görünüm: Dolar ($)</option>
            <option value="EUR" class="text-slate-900">Görünüm: Euro (€)</option>
          </select>

          <button @click="showNew = !showNew"
            class="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-white text-slate-900 text-xs font-semibold hover:bg-sky-50 transition cursor-pointer">
            <Plus class="w-4 h-4" /> Yeni Birikim Hedefi
          </button>
        </div>
      </div>

      <!-- Güncel Kur Bazlı Tüm Birim Karşılıkları -->
      <div v-if="ratesList.length > 0" class="grid grid-cols-2 sm:grid-cols-5 gap-2 pt-3 border-t border-white/20 text-xs">
        <div class="bg-white/10 rounded-xl px-3 py-2">
          <span class="text-sky-100 block text-[10px]">Gram Altın</span>
          <strong class="text-sm">{{ convertFromTRY(totalSaved, 'GRAM') }}</strong>
        </div>
        <div class="bg-white/10 rounded-xl px-3 py-2">
          <span class="text-sky-100 block text-[10px]">Çeyrek Altın</span>
          <strong class="text-sm">{{ convertFromTRY(totalSaved, 'CEYREK') }}</strong>
        </div>
        <div class="bg-white/10 rounded-xl px-3 py-2">
          <span class="text-sky-100 block text-[10px]">Yarım Altın</span>
          <strong class="text-sm">{{ convertFromTRY(totalSaved, 'YARIM') }}</strong>
        </div>
        <div class="bg-white/10 rounded-xl px-3 py-2">
          <span class="text-sky-100 block text-[10px]">Dolar (USD)</span>
          <strong class="text-sm">{{ convertFromTRY(totalSaved, 'USD') }}</strong>
        </div>
        <div class="bg-white/10 rounded-xl px-3 py-2">
          <span class="text-sky-100 block text-[10px]">Euro (EUR)</span>
          <strong class="text-sm">{{ convertFromTRY(totalSaved, 'EUR') }}</strong>
        </div>
      </div>
    </div>

    <form v-if="showNew" @submit.prevent="createGoal" class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3 items-end">
      <div>
        <label class="block text-xs font-medium text-slate-600 mb-1">Hedef Adı</label>
        <input v-model="newGoal.title" type="text" required placeholder="Örn: Ev Peşinatı"
          class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
      </div>
      <div>
        <label class="block text-xs font-medium text-slate-600 mb-1">Hedef Tutar (₺)</label>
        <input v-model="newGoal.targetAmount" type="number" min="1" required placeholder="100000"
          class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
      </div>
      <div>
        <label class="block text-xs font-medium text-slate-600 mb-1">Varlık Türü</label>
        <select v-model="newGoal.assetType" class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm bg-white">
          <option value="Gram Altın">Gram Altın</option>
          <option value="Çeyrek Altın">Çeyrek Altın</option>
          <option value="Yarım Altın">Yarım Altın</option>
          <option value="USD">Dolar (USD)</option>
          <option value="EUR">Euro (EUR)</option>
          <option value="TL">TL / Vadeli</option>
          <option value="Fon">Yatırım Fonu</option>
        </select>
      </div>
      <div>
        <label class="block text-xs font-medium text-slate-600 mb-1">Hedef Tarihi</label>
        <input v-model="newGoal.targetDate" type="date" class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
      </div>
      <button type="submit" class="py-2 px-4 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white text-sm font-semibold cursor-pointer">
        Oluştur
      </button>
    </form>

    <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
      <div v-for="g in goals" :key="g.id" class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs flex flex-col justify-between space-y-4">
        <div>
          <div class="flex items-start justify-between gap-2 mb-3">
            <div>
              <span class="inline-block px-2 py-0.5 rounded-md text-[11px] font-semibold bg-sky-50 text-sky-700 mb-1">
                {{ g.assetType }}
              </span>
              <h4 class="text-base font-bold text-slate-900">{{ g.title }}</h4>
              <p v-if="g.targetDate" class="text-xs text-slate-400">Hedef: {{ formatDateTR(g.targetDate) }}</p>
            </div>
            <button @click="removeGoal(g.id)" class="p-1.5 rounded-lg text-slate-400 hover:text-rose-600 hover:bg-rose-50 cursor-pointer">
              <Trash2 class="w-4 h-4" />
            </button>
          </div>

          <div class="flex items-baseline justify-between text-sm mb-1">
            <span class="font-bold text-slate-900">{{ convertFromTRY(g.currentAmount, displayUnit) }}</span>
            <span class="text-xs text-slate-500">/ {{ convertFromTRY(g.targetAmount, displayUnit) }} (%{{ g.percentage }})</span>
          </div>
          <p v-if="displayUnit !== 'TRY'" class="text-[11px] text-slate-400 mb-2">
            TL Karşılığı: {{ formatTRY(g.currentAmount) }}
          </p>
          <div class="w-full h-2.5 bg-slate-100 rounded-full overflow-hidden">
            <div class="h-full rounded-full transition-all duration-500" :style="{ width: `${Math.min(100, g.percentage)}%`, backgroundColor: g.color }"></div>
          </div>
        </div>

        <div v-if="activeContributeId === g.id" class="pt-3 border-t border-slate-100 space-y-2">
          <div class="grid grid-cols-2 gap-2">
            <input v-model="contributeAmount" type="number" min="0.01" step="0.01" placeholder="Miktar"
              class="w-full px-3 py-1.5 rounded-xl border border-slate-200 text-sm" />
            <select v-model="contributeUnit" class="w-full px-2 py-1.5 rounded-xl border border-slate-200 text-xs bg-white">
              <option value="TRY">TL (₺)</option>
              <option value="GRAM">Gram Altın</option>
              <option value="CEYREK">Çeyrek Altın</option>
              <option value="YARIM">Yarım Altın</option>
              <option value="USD">Dolar (USD)</option>
              <option value="EUR">Euro (EUR)</option>
            </select>
          </div>
          <p v-if="contributeUnit !== 'TRY' && contributeAmount > 0" class="text-[11px] text-sky-700 font-medium">
            Güncel kur karşılığı: {{ formatTRY(contributeInTRY) }}
          </p>
          <input v-model="contributeNote" type="text" placeholder="Not (opsiyonel)"
            class="w-full px-3 py-1.5 rounded-xl border border-slate-200 text-sm" />
          <div class="flex gap-2">
            <button @click="submitContribute(g.id)" class="flex-1 py-1.5 rounded-xl bg-sky-600 text-white text-xs font-semibold cursor-pointer">
              Ekle
            </button>
            <button @click="activeContributeId = null" class="px-3 py-1.5 rounded-xl bg-slate-100 text-slate-600 text-xs font-medium cursor-pointer">
              İptal
            </button>
          </div>
        </div>
        <button v-else @click="activeContributeId = g.id"
          class="w-full py-2 rounded-xl border border-sky-200 bg-sky-50/70 hover:bg-sky-100 text-sky-700 text-xs font-semibold flex items-center justify-center gap-1.5 transition cursor-pointer">
          <Sparkles class="w-3.5 h-3.5" /> Birikim Ekle
        </button>
      </div>
    </div>
  </div>
</template>
