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

const newGoal = ref({
  title: '',
  targetAmount: '',
  currentAmount: 0,
  quantity: 0,
  assetType: 'Çeyrek Altın',
  color: '#eab308',
  targetDate: ''
});

const activeContributeId = ref(null);
const contributeQty = ref('');
const contributeTry = ref('');
const contributeNote = ref('');

const ratesList = computed(() => props.marketRates?.rates || []);

const assetToRateCode = {
  'Gram Altın': 'GRAM',
  'Çeyrek Altın': 'CEYREK',
  'Yarım Altın': 'YARIM',
  USD: 'USD',
  EUR: 'EUR',
  Altın: 'GRAM'
};

const rateMap = computed(() => {
  const map = {};
  for (const r of ratesList.value) {
    map[r.code] = r;
  }
  return map;
});

function isUnitAsset(assetType) {
  return Boolean(assetToRateCode[assetType]);
}

function getLiveRate(assetType) {
  const code = assetToRateCode[assetType];
  return code ? (rateMap.value[code]?.sell || 0) : 0;
}

function formatAssetQty(qty, assetType) {
  const num = Number(qty || 0);
  const formatted = new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 2 }).format(num);
  if (assetType === 'USD') return `$${formatted}`;
  if (assetType === 'EUR') return `€${formatted}`;
  if (assetType === 'Gram Altın' || assetType === 'Altın') return `${formatted} gr`;
  if (assetType === 'Çeyrek Altın') return `${formatted} Çeyrek`;
  if (assetType === 'Yarım Altın') return `${formatted} Yarım`;
  return formatTRY(num);
}

function getGoalLiveTryValue(goal) {
  if (isUnitAsset(goal.assetType) && Number(goal.quantity) > 0) {
    const rate = getLiveRate(goal.assetType);
    if (rate > 0) return Number(goal.quantity) * rate;
  }
  return Number(goal.currentAmount || 0);
}

// Varlık türüne göre ayrı ayrı adet özetleri (birbirine çevirme yok!)
const assetHoldings = computed(() => {
  const grouped = {};
  for (const g of props.goals) {
    const key = g.assetType || 'TL';
    if (!grouped[key]) {
      grouped[key] = { assetType: key, quantity: 0, tryValue: 0 };
    }
    if (isUnitAsset(key)) {
      grouped[key].quantity += Number(g.quantity || 0);
      grouped[key].tryValue += getGoalLiveTryValue(g);
    } else {
      grouped[key].quantity += Number(g.currentAmount || 0);
      grouped[key].tryValue += Number(g.currentAmount || 0);
    }
  }
  return Object.values(grouped).filter((x) => x.quantity > 0 || x.tryValue > 0);
});

const totalLiveTry = computed(() => props.goals.reduce((sum, g) => sum + getGoalLiveTryValue(g), 0));
const totalTarget = computed(() => props.goals.reduce((sum, g) => sum + Number(g.targetAmount), 0));

async function handleRefreshRates() {
  refreshing.value = true;
  try {
    await emit('refreshRates');
  } finally {
    setTimeout(() => (refreshing.value = false), 400);
  }
}

function onNewGoalQtyChange() {
  const rate = getLiveRate(newGoal.value.assetType);
  if (rate > 0 && Number(newGoal.value.quantity) > 0) {
    newGoal.value.currentAmount = Math.round(Number(newGoal.value.quantity) * rate * 100) / 100;
  }
}

async function createGoal() {
  const qty = Number(newGoal.value.quantity || 0);
  const rate = getLiveRate(newGoal.value.assetType);
  const curAmt = Number(newGoal.value.currentAmount || 0) || (rate > 0 && qty > 0 ? Math.round(qty * rate * 100) / 100 : 0);

  await api.createSavings({
    title: newGoal.value.title,
    targetAmount: Number(newGoal.value.targetAmount),
    currentAmount: curAmt,
    quantity: isUnitAsset(newGoal.value.assetType) ? qty : curAmt,
    assetType: newGoal.value.assetType,
    color: newGoal.value.color,
    targetDate: newGoal.value.targetDate || null
  });
  newGoal.value = { title: '', targetAmount: '', currentAmount: 0, quantity: 0, assetType: 'Çeyrek Altın', color: '#eab308', targetDate: '' };
  showNew.value = false;
  emit('refresh');
}

function openContribute(goal) {
  activeContributeId.value = goal.id;
  contributeQty.value = '';
  contributeTry.value = '';
  contributeNote.value = '';
}

function onContributeQtyInput(goal) {
  const rate = getLiveRate(goal.assetType);
  const qty = Number(contributeQty.value || 0);
  if (rate > 0 && qty > 0) {
    contributeTry.value = Math.round(qty * rate * 100) / 100;
  } else {
    contributeTry.value = '';
  }
}

async function submitContribute(goal) {
  const unitMode = isUnitAsset(goal.assetType);
  const qty = unitMode ? Number(contributeQty.value || 0) : null;
  const amountTry = unitMode
    ? Number(contributeTry.value || 0)
    : Number(contributeQty.value || 0);

  if (amountTry <= 0) return;

  const autoNote = unitMode && qty > 0
    ? `${formatAssetQty(qty, goal.assetType)}${contributeNote.value ? ' · ' + contributeNote.value : ''}`
    : contributeNote.value;

  await api.contributeSavings(goal.id, {
    amount: amountTry,
    quantity: qty,
    note: autoNote
  });
  activeContributeId.value = null;
  contributeQty.value = '';
  contributeTry.value = '';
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

    <!-- Toplam Birikim & Ayrı Ayrı Aldığım Adetler -->
    <div class="bg-gradient-to-r from-sky-600 to-emerald-600 rounded-2xl p-6 text-white space-y-4 shadow-sm">
      <div class="flex flex-wrap items-center justify-between gap-4">
        <div class="flex items-center gap-4">
          <div class="p-3 rounded-2xl bg-white/15">
            <PiggyBank class="w-8 h-8" />
          </div>
          <div>
            <p class="text-xs text-sky-100 font-medium">Toplam Birikim Değeri (Güncel Kurla)</p>
            <p class="text-2xl font-bold">{{ formatTRY(totalLiveTry) }}</p>
            <p class="text-xs text-sky-100">Hedef Toplam: {{ formatTRY(totalTarget) }}</p>
          </div>
        </div>

        <button @click="showNew = !showNew"
          class="inline-flex items-center gap-1.5 px-4 py-2.5 rounded-xl bg-white text-slate-900 text-xs font-semibold hover:bg-sky-50 transition cursor-pointer">
          <Plus class="w-4 h-4" /> Yeni Varlık / Hedef Ekle
        </button>
      </div>

      <!-- Ayrı Ayrı Aldığım Adetler -->
      <div v-if="assetHoldings.length > 0" class="pt-3 border-t border-white/20">
        <p class="text-[11px] text-sky-100 font-medium mb-2">Elimdeki Varlıklar (Ayrı Ayrı):</p>
        <div class="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-6 gap-2 text-xs">
          <div v-for="h in assetHoldings" :key="h.assetType" class="bg-white/15 rounded-xl px-3 py-2">
            <span class="text-sky-100 block text-[10px]">{{ h.assetType }}</span>
            <strong class="text-sm block">{{ formatAssetQty(h.quantity, h.assetType) }}</strong>
            <span v-if="isUnitAsset(h.assetType)" class="text-[10px] text-sky-100">≈ {{ formatTRY(h.tryValue) }}</span>
          </div>
        </div>
      </div>
    </div>

    <form v-if="showNew" @submit.prevent="createGoal" class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-6 gap-3 items-end">
      <div>
        <label class="block text-xs font-medium text-slate-600 mb-1">Varlık / Hedef Adı</label>
        <input v-model="newGoal.title" type="text" required placeholder="Örn: Çeyrek Altınlarım"
          class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
      </div>
      <div>
        <label class="block text-xs font-medium text-slate-600 mb-1">Varlık Türü</label>
        <select v-model="newGoal.assetType" class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm bg-white">
          <option value="Çeyrek Altın">Çeyrek Altın</option>
          <option value="Gram Altın">Gram Altın</option>
          <option value="Yarım Altın">Yarım Altın</option>
          <option value="USD">Dolar (USD)</option>
          <option value="EUR">Euro (EUR)</option>
          <option value="TL">TL / Vadeli</option>
          <option value="Fon">Yatırım Fonu</option>
        </select>
      </div>
      <div v-if="isUnitAsset(newGoal.assetType)">
        <label class="block text-xs font-medium text-slate-600 mb-1">Başlangıç Adet/Miktar</label>
        <input v-model="newGoal.quantity" @input="onNewGoalQtyChange" type="number" min="0" step="0.01" placeholder="0"
          class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
      </div>
      <div v-else>
        <label class="block text-xs font-medium text-slate-600 mb-1">Başlangıç Tutar (₺)</label>
        <input v-model="newGoal.currentAmount" type="number" min="0" step="0.01" placeholder="0"
          class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
      </div>
      <div>
        <label class="block text-xs font-medium text-slate-600 mb-1">Hedef Tutar (₺)</label>
        <input v-model="newGoal.targetAmount" type="number" min="1" required placeholder="100000"
          class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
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

          <div v-if="isUnitAsset(g.assetType)" class="mb-2">
            <p class="text-xl font-bold text-slate-900">
              {{ formatAssetQty(g.quantity, g.assetType) }}
            </p>
            <p class="text-xs text-slate-500">
              Güncel Değer: <strong>{{ formatTRY(getGoalLiveTryValue(g)) }}</strong> / {{ formatTRY(g.targetAmount) }}
            </p>
          </div>
          <div v-else class="flex items-baseline justify-between text-sm mb-2">
            <span class="font-bold text-slate-900">{{ formatTRY(g.currentAmount) }}</span>
            <span class="text-xs text-slate-500">/ {{ formatTRY(g.targetAmount) }} (%{{ g.percentage }})</span>
          </div>

          <div class="w-full h-2.5 bg-slate-100 rounded-full overflow-hidden">
            <div class="h-full rounded-full transition-all duration-500"
              :style="{ width: `${Math.min(100, g.targetAmount > 0 ? (getGoalLiveTryValue(g) / g.targetAmount * 100) : 0)}%`, backgroundColor: g.color }"></div>
          </div>
        </div>

        <div v-if="activeContributeId === g.id" class="pt-3 border-t border-slate-100 space-y-2">
          <div v-if="isUnitAsset(g.assetType)" class="grid grid-cols-2 gap-2">
            <div>
              <label class="block text-[10px] text-slate-500 mb-0.5">Aldığınız ({{ g.assetType }})</label>
              <input v-model="contributeQty" @input="onContributeQtyInput(g)" type="number" min="0.01" step="0.01" placeholder="Örn: 1"
                class="w-full px-3 py-1.5 rounded-xl border border-slate-200 text-sm" />
            </div>
            <div>
              <label class="block text-[10px] text-slate-500 mb-0.5">Ödenen TL (₺)</label>
              <input v-model="contributeTry" type="number" min="0.01" step="0.01" placeholder="Otomatik"
                class="w-full px-3 py-1.5 rounded-xl border border-slate-200 text-sm" />
            </div>
          </div>
          <div v-else>
            <input v-model="contributeQty" type="number" min="1" step="0.01" placeholder="Eklenecek Tutar (₺)"
              class="w-full px-3 py-1.5 rounded-xl border border-slate-200 text-sm" />
          </div>
          <input v-model="contributeNote" type="text" placeholder="Not (opsiyonel)"
            class="w-full px-3 py-1.5 rounded-xl border border-slate-200 text-sm" />
          <div class="flex gap-2">
            <button @click="submitContribute(g)" class="flex-1 py-1.5 rounded-xl bg-sky-600 text-white text-xs font-semibold cursor-pointer">
              Ekle
            </button>
            <button @click="activeContributeId = null" class="px-3 py-1.5 rounded-xl bg-slate-100 text-slate-600 text-xs font-medium cursor-pointer">
              İptal
            </button>
          </div>
        </div>
        <button v-else @click="openContribute(g)"
          class="w-full py-2 rounded-xl border border-sky-200 bg-sky-50/70 hover:bg-sky-100 text-sky-700 text-xs font-semibold flex items-center justify-center gap-1.5 transition cursor-pointer">
          <Sparkles class="w-3.5 h-3.5" /> {{ isUnitAsset(g.assetType) ? `${g.assetType} Ekle` : 'Birikim Ekle' }}
        </button>
      </div>
    </div>
  </div>
</template>
