<script setup>
import { ref, computed } from 'vue';
import { PiggyBank, Plus, Trash2, Sparkles, RefreshCw, Coins, Pencil, Check, X, BellRing } from 'lucide-vue-next';
import { api } from '../utils/api';
import { formatTRY, formatDateTR } from '../utils/format';
import CurrencyInput from './CurrencyInput.vue';

const props = defineProps({
  goals: { type: Array, default: () => [] },
  marketRates: { type: Object, default: null },
  rateAlerts: { type: Array, default: () => [] }
});

const emit = defineEmits(['refresh', 'refreshRates']);

const showNewAlert = ref(false);
const creatingAlert = ref(false);
const newAlert = ref({ assetCode: 'GRAM', condition: 'below', targetPrice: '' });

async function createAlert() {
  if (creatingAlert.value || !newAlert.value.targetPrice) return;
  creatingAlert.value = true;
  try {
    await api.createRateAlert({
      assetCode: newAlert.value.assetCode,
      condition: newAlert.value.condition,
      targetPrice: Number(newAlert.value.targetPrice)
    });
    newAlert.value.targetPrice = '';
    showNewAlert.value = false;
    emit('refresh');
  } finally {
    creatingAlert.value = false;
  }
}

async function deleteAlert(id) {
  await api.deleteRateAlert(id);
  emit('refresh');
}

const showNew = ref(false);
const refreshing = ref(false);
const creatingGoal = ref(false);
const contributing = ref(false);
const savingEdit = ref(false);
const busyTxId = ref(null);

const newGoal = ref({
  title: '',
  targetAmount: '',
  currentAmount: 0,
  targetDate: ''
});

const activeContributeId = ref(null);
const contributeAssetType = ref('TL');
const contributeQty = ref('');
const contributeTry = ref('');
const contributeNote = ref('');

const ratesList = computed(() => props.marketRates?.rates || []);

const assetToRateCode = {
  'Gram Altın': 'GRAM',
  'Çeyrek Altın': 'CEYREK',
  'Yarım Altın': 'YARIM',
  USD: 'USD',
  EUR: 'EUR'
};

const rateMap = computed(() => {
  const map = {};
  for (const r of ratesList.value) {
    map[r.code] = r;
  }
  return map;
});

function getLiveRate(assetType) {
  const code = assetToRateCode[assetType];
  return code ? (rateMap.value[code]?.sell || 0) : 0;
}

function formatAssetQty(qty, assetType) {
  const num = Number(qty || 0);
  const formatted = new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 2 }).format(num);
  if (assetType === 'USD') return `$${formatted}`;
  if (assetType === 'EUR') return `€${formatted}`;
  if (assetType === 'Gram Altın') return `${formatted} gr`;
  if (assetType === 'Çeyrek Altın') return `${formatted} Çeyrek`;
  if (assetType === 'Yarım Altın') return `${formatted} Yarım`;
  return formatTRY(num);
}

// Tüm hedeflere eklenen varlıkların ayrı ayrı toplam adetleri (birbirine çevirme yok!)
const allHoldings = computed(() => {
  const grouped = {};
  for (const g of props.goals) {
    for (const h of g.holdings || []) {
      if (!h.quantity || h.quantity <= 0) continue;
      if (!grouped[h.assetType]) {
        grouped[h.assetType] = { assetType: h.assetType, quantity: 0 };
      }
      grouped[h.assetType].quantity += Number(h.quantity);
    }
  }
  return Object.values(grouped);
});

const totalSaved = computed(() => props.goals.reduce((sum, g) => sum + Number(g.currentAmount || 0), 0));
const totalTarget = computed(() => props.goals.reduce((sum, g) => sum + Number(g.targetAmount || 0), 0));

const allContributions = computed(() => {
  const rows = [];
  for (const g of props.goals) {
    for (const c of g.contributions || []) {
      rows.push({ ...c, goalTitle: g.title });
    }
  }
  return rows.sort((a, b) => new Date(b.transactionDate) - new Date(a.transactionDate) || b.id - a.id);
});

const editingTxId = ref(null);
const editForm = ref({ assetType: 'TL', quantity: '', amount: '', note: '', date: '' });

function startEditContribution(c) {
  editingTxId.value = c.id;
  editForm.value = {
    assetType: c.assetType || 'TL',
    quantity: c.assetQuantity || c.amount,
    amount: c.amount,
    note: c.title,
    date: (c.transactionDate || '').slice(0, 10)
  };
}

function recalcEditTry() {
  if (editForm.value.assetType === 'TL') {
    editForm.value.amount = editForm.value.quantity;
    return;
  }
  const rate = getLiveRate(editForm.value.assetType);
  const qty = Number(editForm.value.quantity || 0);
  if (rate > 0 && qty > 0) {
    editForm.value.amount = Math.round(qty * rate * 100) / 100;
  }
}

async function saveEditContribution(txId) {
  if (savingEdit.value) return;
  const isTL = editForm.value.assetType === 'TL';
  const qty = Number(editForm.value.quantity || 0);
  const amt = isTL ? qty : Number(editForm.value.amount || 0);
  if (amt <= 0 || qty <= 0) return;

  savingEdit.value = true;
  try {
    await api.updateSavingsContribution(txId, {
      amount: amt,
      assetType: editForm.value.assetType,
      quantity: qty,
      note: editForm.value.note,
      date: editForm.value.date || null
    });
    editingTxId.value = null;
    emit('refresh');
  } finally {
    savingEdit.value = false;
  }
}

async function removeContribution(txId) {
  if (busyTxId.value) return;
  if (!confirm('Bu birikim eklemesini silmek istiyor musunuz?')) return;
  busyTxId.value = txId;
  try {
    await api.deleteTransaction(txId);
    emit('refresh');
  } finally {
    busyTxId.value = null;
  }
}

async function handleRefreshRates() {
  refreshing.value = true;
  try {
    await emit('refreshRates');
  } finally {
    setTimeout(() => (refreshing.value = false), 400);
  }
}

async function createGoal() {
  if (creatingGoal.value) return;
  creatingGoal.value = true;
  try {
    await api.createSavings({
      title: newGoal.value.title,
      targetAmount: Number(newGoal.value.targetAmount),
      currentAmount: Number(newGoal.value.currentAmount || 0),
      assetType: 'TL',
      color: '#10b981',
      targetDate: newGoal.value.targetDate || null
    });
    newGoal.value = { title: '', targetAmount: '', currentAmount: 0, targetDate: '' };
    showNew.value = false;
    emit('refresh');
  } finally {
    creatingGoal.value = false;
  }
}

function openContribute(goal) {
  activeContributeId.value = goal.id;
  contributeAssetType.value = 'TL';
  contributeQty.value = '';
  contributeTry.value = '';
  contributeNote.value = '';
}

function recalculateTry() {
  if (contributeAssetType.value === 'TL') {
    contributeTry.value = contributeQty.value;
    return;
  }
  const rate = getLiveRate(contributeAssetType.value);
  const qty = Number(contributeQty.value || 0);
  contributeTry.value = rate > 0 && qty > 0 ? Math.round(qty * rate * 100) / 100 : '';
}

async function submitContribute(goal) {
  if (contributing.value) return;
  const isTL = contributeAssetType.value === 'TL';
  const qty = Number(contributeQty.value || 0);
  const amountTry = isTL ? qty : Number(contributeTry.value || 0);
  if (amountTry <= 0 || qty <= 0) return;

  contributing.value = true;
  try {
    const autoNote = !isTL
      ? `${formatAssetQty(qty, contributeAssetType.value)}${contributeNote.value ? ' · ' + contributeNote.value : ''}`
      : contributeNote.value;

    await api.contributeSavings(goal.id, {
      amount: amountTry,
      assetType: contributeAssetType.value,
      quantity: qty,
      note: autoNote
    });
    activeContributeId.value = null;
    contributeQty.value = '';
    contributeTry.value = '';
    contributeNote.value = '';
    emit('refresh');
  } finally {
    contributing.value = false;
  }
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

      <!-- Kur & Altın Alarmları -->
      <div class="mt-4 pt-3 border-t border-slate-100 space-y-2.5">
        <div class="flex items-center justify-between gap-2">
          <span class="text-xs font-bold text-slate-700 flex items-center gap-1.5">
            <BellRing class="w-3.5 h-3.5 text-amber-500" /> Kur & Altın Fiyat Alarmlarım
          </span>
          <button @click="showNewAlert = !showNewAlert" class="text-xs font-semibold text-amber-600 hover:text-amber-700 cursor-pointer">
            {{ showNewAlert ? 'Kapat' : '+ Alarm Kur' }}
          </button>
        </div>

        <form v-if="showNewAlert" @submit.prevent="createAlert" class="grid grid-cols-1 sm:grid-cols-4 gap-2">
          <select v-model="newAlert.assetCode" class="px-2.5 py-1.5 rounded-xl border border-slate-200 text-xs bg-white">
            <option value="GRAM">Gram Altın</option>
            <option value="CEYREK">Çeyrek Altın</option>
            <option value="YARIM">Yarım Altın</option>
            <option value="USD">Dolar (USD)</option>
            <option value="EUR">Euro (EUR)</option>
          </select>
          <select v-model="newAlert.condition" class="px-2.5 py-1.5 rounded-xl border border-slate-200 text-xs bg-white">
            <option value="below">Altına Düşerse (≤)</option>
            <option value="above">Üstüne Çıkarsa (≥)</option>
          </select>
          <CurrencyInput v-model="newAlert.targetPrice" required placeholder="Hedef Fiyat (₺)" class="px-2.5 py-1.5 rounded-xl border border-slate-200 text-xs" />
          <button :disabled="creatingAlert" type="submit" class="py-1.5 px-3 rounded-xl bg-amber-500 hover:bg-amber-600 text-white text-xs font-semibold disabled:opacity-60 cursor-pointer">
            {{ creatingAlert ? 'Kuruluyor...' : 'Alarmı Kaydet' }}
          </button>
        </form>

        <div v-if="rateAlerts.length > 0" class="flex flex-wrap gap-2">
          <div v-for="al in rateAlerts" :key="al.id"
            :class="al.triggered ? 'bg-amber-50 border-amber-300 text-amber-900' : 'bg-slate-50 border-slate-200 text-slate-700'"
            class="inline-flex items-center gap-2 px-3 py-1.5 rounded-xl border text-xs">
            <span v-if="al.triggered" class="w-2 h-2 rounded-full bg-amber-500 animate-ping"></span>
            <span class="font-semibold">{{ al.assetName }}</span>
            <span>{{ al.condition === 'below' ? '≤' : '≥' }} {{ formatTRY(al.targetPrice) }}</span>
            <span v-if="al.triggered" class="text-[10px] font-bold text-amber-700">(Şu an: {{ formatTRY(al.currentPrice) }})</span>
            <button @click="deleteAlert(al.id)" class="text-slate-400 hover:text-rose-600 cursor-pointer">
              <X class="w-3.5 h-3.5" />
            </button>
          </div>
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
            <p class="text-2xl font-bold">{{ formatTRY(totalSaved) }}</p>
            <p class="text-xs text-sky-100">Hedef Toplam: {{ formatTRY(totalTarget) }}</p>
          </div>
        </div>

        <button @click="showNew = !showNew"
          class="inline-flex items-center gap-1.5 px-4 py-2.5 rounded-xl bg-white text-slate-900 text-xs font-semibold hover:bg-sky-50 transition cursor-pointer">
          <Plus class="w-4 h-4" /> Yeni Birikim Hedefi
        </button>
      </div>

      <!-- Sadece Eklediğim Adetler -->
      <div v-if="allHoldings.length > 0" class="pt-3 border-t border-white/20">
        <p class="text-[11px] text-sky-100 font-medium mb-2">Eklediğim Birikimler (Ayrı Ayrı):</p>
        <div class="flex flex-wrap gap-2 text-xs">
          <div v-for="h in allHoldings" :key="h.assetType" class="bg-white/15 rounded-xl px-3.5 py-2">
            <span class="text-sky-100 block text-[10px]">{{ h.assetType }}</span>
            <strong class="text-sm">{{ formatAssetQty(h.quantity, h.assetType) }}</strong>
          </div>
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
        <CurrencyInput v-model="newGoal.targetAmount" required placeholder="300.000"
          class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
      </div>
      <div>
        <label class="block text-xs font-medium text-slate-600 mb-1">Başlangıç (₺)</label>
        <CurrencyInput v-model="newGoal.currentAmount" placeholder="0"
          class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
      </div>
      <div>
        <label class="block text-xs font-medium text-slate-600 mb-1">Hedef Tarihi</label>
        <input v-model="newGoal.targetDate" type="date" class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
      </div>
      <button :disabled="creatingGoal" type="submit" class="py-2 px-4 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white text-sm font-semibold disabled:opacity-60 cursor-pointer">
        {{ creatingGoal ? 'Oluşturuluyor...' : 'Oluştur' }}
      </button>
    </form>

    <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
      <div v-for="g in goals" :key="g.id" class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs flex flex-col justify-between space-y-4">
        <div>
          <div class="flex items-start justify-between gap-2 mb-3">
            <div>
              <h4 class="text-base font-bold text-slate-900">{{ g.title }}</h4>
              <p v-if="g.targetDate" class="text-xs text-slate-400">Hedef: {{ formatDateTR(g.targetDate) }}</p>
            </div>
            <button @click="removeGoal(g.id)" class="p-1.5 rounded-lg text-slate-400 hover:text-rose-600 hover:bg-rose-50 cursor-pointer">
              <Trash2 class="w-4 h-4" />
            </button>
          </div>

          <div class="flex items-baseline justify-between text-sm mb-2">
            <span class="font-bold text-slate-900">{{ formatTRY(g.currentAmount) }}</span>
            <span class="text-xs text-slate-500">/ {{ formatTRY(g.targetAmount) }} (%{{ g.percentage }})</span>
          </div>
          <div class="w-full h-2.5 bg-slate-100 rounded-full overflow-hidden mb-3">
            <div class="h-full rounded-full transition-all duration-500"
              :style="{ width: `${Math.min(100, g.percentage)}%`, backgroundColor: g.color }"></div>
          </div>

          <!-- Bu hedefe eklenen varlık adetleri -->
          <div v-if="g.holdings && g.holdings.length > 0" class="flex flex-wrap gap-1.5">
            <span v-for="h in g.holdings" :key="h.assetType"
              class="inline-flex items-center px-2 py-0.5 rounded-lg bg-sky-50 text-sky-700 text-[11px] font-semibold">
              {{ formatAssetQty(h.quantity, h.assetType) }}
            </span>
          </div>
        </div>

        <div v-if="activeContributeId === g.id" class="pt-3 border-t border-slate-100 space-y-2">
          <div>
            <label class="block text-[10px] text-slate-500 mb-0.5">Ne Ekliyorsunuz?</label>
            <select v-model="contributeAssetType" @change="recalculateTry"
              class="w-full px-3 py-1.5 rounded-xl border border-slate-200 text-xs bg-white font-medium">
              <option value="TL">TL (₺)</option>
              <option value="Çeyrek Altın">Çeyrek Altın</option>
              <option value="Gram Altın">Gram Altın</option>
              <option value="Yarım Altın">Yarım Altın</option>
              <option value="USD">Dolar (USD)</option>
              <option value="EUR">Euro (EUR)</option>
            </select>
          </div>

          <div v-if="contributeAssetType === 'TL'">
            <CurrencyInput v-model="contributeQty" @input="recalculateTry" placeholder="Tutar (₺)"
              class="w-full px-3 py-1.5 rounded-xl border border-slate-200 text-sm" />
          </div>
          <div v-else class="grid grid-cols-2 gap-2">
            <div>
              <label class="block text-[10px] text-slate-500 mb-0.5">Adet / Miktar</label>
              <input v-model="contributeQty" @input="recalculateTry" type="number" min="0.01" step="0.01" placeholder="Örn: 1"
                class="w-full px-3 py-1.5 rounded-xl border border-slate-200 text-sm" />
            </div>
            <div>
              <label class="block text-[10px] text-slate-500 mb-0.5">TL Karşılığı (₺)</label>
              <CurrencyInput v-model="contributeTry" placeholder="Otomatik"
                class="w-full px-3 py-1.5 rounded-xl border border-slate-200 text-sm" />
            </div>
          </div>

          <input v-model="contributeNote" type="text" placeholder="Not (opsiyonel)"
            class="w-full px-3 py-1.5 rounded-xl border border-slate-200 text-sm" />
          <div class="flex gap-2">
            <button :disabled="contributing" @click="submitContribute(g)" class="flex-1 py-1.5 rounded-xl bg-sky-600 text-white text-xs font-semibold disabled:opacity-60 cursor-pointer">
              {{ contributing ? 'Ekleniyor...' : 'Ekle' }}
            </button>
            <button :disabled="contributing" @click="activeContributeId = null" class="px-3 py-1.5 rounded-xl bg-slate-100 text-slate-600 text-xs font-medium disabled:opacity-60 cursor-pointer">
              İptal
            </button>
          </div>
        </div>
        <button v-else @click="openContribute(g)"
          class="w-full py-2 rounded-xl border border-sky-200 bg-sky-50/70 hover:bg-sky-100 text-sky-700 text-xs font-semibold flex items-center justify-center gap-1.5 transition cursor-pointer">
          <Sparkles class="w-3.5 h-3.5" /> Birikim Ekle
        </button>
      </div>
    </div>

    <!-- Önceki Birikim Eklemelerim -->
    <div class="bg-white rounded-2xl border border-slate-100 shadow-xs overflow-hidden">
      <div class="px-5 py-4 border-b border-slate-100 flex items-center justify-between">
        <div>
          <h3 class="text-sm font-bold text-slate-900">Önceki Birikim Eklemelerim ({{ allContributions.length }})</h3>
          <p class="text-xs text-slate-500">Eklediğiniz tüm birikim kayıtlarını buradan düzenleyebilir veya silebilirsiniz.</p>
        </div>
      </div>

      <div v-if="allContributions.length === 0" class="py-10 text-center text-sm text-slate-400">
        Henüz eklenmiş bir birikim kaydı yok.
      </div>
      <div v-else class="divide-y divide-slate-100">
        <div v-for="c in allContributions" :key="c.id" class="px-5 py-3.5">
          <div v-if="editingTxId === c.id" class="grid grid-cols-1 sm:grid-cols-6 gap-2 items-end">
            <div>
              <label class="block text-[10px] text-slate-500 mb-0.5">Varlık</label>
              <select v-model="editForm.assetType" @change="recalcEditTry" class="w-full px-2 py-1.5 rounded-lg border border-slate-200 text-xs bg-white">
                <option value="TL">TL (₺)</option>
                <option value="Çeyrek Altın">Çeyrek Altın</option>
                <option value="Gram Altın">Gram Altın</option>
                <option value="Yarım Altın">Yarım Altın</option>
                <option value="USD">Dolar (USD)</option>
                <option value="EUR">Euro (EUR)</option>
              </select>
            </div>
            <div>
              <label class="block text-[10px] text-slate-500 mb-0.5">Adet / Miktar</label>
              <input v-model="editForm.quantity" @input="recalcEditTry" type="number" min="0.01" step="0.01" class="w-full px-2 py-1.5 rounded-lg border border-slate-200 text-xs" />
            </div>
            <div v-if="editForm.assetType !== 'TL'">
              <label class="block text-[10px] text-slate-500 mb-0.5">TL Karşılığı (₺)</label>
              <CurrencyInput v-model="editForm.amount" class="w-full px-2 py-1.5 rounded-lg border border-slate-200 text-xs" />
            </div>
            <div>
              <label class="block text-[10px] text-slate-500 mb-0.5">Açıklama</label>
              <input v-model="editForm.note" type="text" class="w-full px-2 py-1.5 rounded-lg border border-slate-200 text-xs" />
            </div>
            <div>
              <label class="block text-[10px] text-slate-500 mb-0.5">Tarih</label>
              <input v-model="editForm.date" type="date" class="w-full px-2 py-1.5 rounded-lg border border-slate-200 text-xs" />
            </div>
            <div class="flex gap-1.5">
              <button :disabled="savingEdit" @click="saveEditContribution(c.id)" class="flex-1 py-1.5 rounded-lg bg-emerald-600 text-white text-xs font-semibold flex items-center justify-center gap-1 disabled:opacity-60 cursor-pointer">
                <Check class="w-3.5 h-3.5" /> {{ savingEdit ? 'Kaydediliyor...' : 'Kaydet' }}
              </button>
              <button :disabled="savingEdit" @click="editingTxId = null" class="p-1.5 rounded-lg bg-slate-100 text-slate-600 disabled:opacity-60 cursor-pointer">
                <X class="w-3.5 h-3.5" />
              </button>
            </div>
          </div>

          <div v-else class="flex flex-wrap items-center justify-between gap-3">
            <div class="min-w-0">
              <div class="flex items-center gap-2">
                <span class="px-2 py-0.5 rounded-md bg-sky-50 text-sky-700 text-[11px] font-semibold">
                  {{ formatAssetQty(c.assetQuantity, c.assetType) }}
                </span>
                <span class="text-sm font-semibold text-slate-900 truncate">{{ c.title }}</span>
              </div>
              <p class="text-xs text-slate-500 mt-0.5">
                Hedef: <strong>{{ c.goalTitle }}</strong> · {{ formatDateTR(c.transactionDate) }} · {{ c.ownerName }}
              </p>
            </div>

            <div class="flex items-center gap-3">
              <span class="text-sm font-bold text-slate-800">{{ formatTRY(c.amount) }}</span>
              <button @click="startEditContribution(c)" title="Düzenle" class="p-1.5 rounded-lg text-slate-400 hover:text-sky-600 hover:bg-sky-50 cursor-pointer">
                <Pencil class="w-4 h-4" />
              </button>
              <button :disabled="busyTxId === c.id" @click="removeContribution(c.id)" title="Sil" class="p-1.5 rounded-lg text-slate-400 hover:text-rose-600 hover:bg-rose-50 disabled:opacity-50 cursor-pointer">
                <Trash2 class="w-4 h-4" />
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
