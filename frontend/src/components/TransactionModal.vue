<script setup>
import { ref, computed, watch } from 'vue';
import { X } from 'lucide-vue-next';
import { api } from '../utils/api';
import CurrencyInput from './CurrencyInput.vue';

const props = defineProps({
  open: Boolean,
  categories: { type: Array, default: () => [] },
  savingsGoals: { type: Array, default: () => [] }
});

const emit = defineEmits(['close', 'saved']);

const saving = ref(false);
const error = ref('');

const todayStr = new Date().toISOString().slice(0, 10);

const form = ref({
  type: 2, // 1: Gelir, 2: Harcama, 3: Masraf, 4: Birikim
  scope: 1, // 1: Ortak, 2: Kişisel
  categoryId: null,
  savingsGoalId: null,
  title: '',
  amount: '',
  transactionDate: todayStr,
  paymentMethod: 'Kart',
  installmentCount: 1,
  notes: ''
});

const filteredCategories = computed(() =>
  props.categories.filter((c) => c.typeId === form.value.type)
);

watch(
  () => [props.open, form.value.type, props.categories],
  () => {
    const list = filteredCategories.value;
    if (list.length > 0 && !list.some((c) => c.id === form.value.categoryId)) {
      form.value.categoryId = list[0].id;
    }
  },
  { immediate: true }
);

const typeOptions = [
  { id: 1, label: 'Gelir', activeClass: 'bg-emerald-600 text-white' },
  { id: 2, label: 'Harcama', activeClass: 'bg-orange-500 text-white' },
  { id: 3, label: 'Masraf', activeClass: 'bg-indigo-600 text-white' },
  { id: 4, label: 'Birikim', activeClass: 'bg-sky-600 text-white' }
];

async function submit() {
  error.value = '';
  saving.value = true;
  try {
    await api.createTransaction({
      ...form.value,
      amount: Number(form.value.amount),
      installmentCount: form.value.type === 2 || form.value.type === 3 ? Number(form.value.installmentCount || 1) : 1,
      savingsGoalId: form.value.type === 4 ? form.value.savingsGoalId : null
    });
    form.value.title = '';
    form.value.amount = '';
    form.value.installmentCount = 1;
    form.value.notes = '';
    emit('saved');
    emit('close');
  } catch (err) {
    error.value = err.message;
  } finally {
    saving.value = false;
  }
}
</script>

<template>
  <div v-if="open" class="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 backdrop-blur-xs p-4">
    <div class="w-full max-w-lg bg-white rounded-2xl shadow-2xl border border-slate-100 overflow-hidden">
      <div class="flex items-center justify-between px-6 py-4 border-b border-slate-100">
        <h3 class="text-base font-bold text-slate-900">Yeni İşlem Ekle</h3>
        <button @click="$emit('close')" class="p-1.5 rounded-lg text-slate-400 hover:text-slate-700 hover:bg-slate-100">
          <X class="w-5 h-5" />
        </button>
      </div>

      <form @submit.prevent="submit" class="p-6 space-y-4">
        <div v-if="error" class="p-3 rounded-xl bg-rose-50 text-rose-700 text-xs">{{ error }}</div>

        <div class="grid grid-cols-4 gap-2">
          <button
            v-for="opt in typeOptions"
            :key="opt.id"
            type="button"
            @click="form.type = opt.id"
            :class="form.type === opt.id ? opt.activeClass : 'bg-slate-100 text-slate-600 hover:bg-slate-200'"
            class="py-2 rounded-xl text-xs font-semibold transition cursor-pointer"
          >
            {{ opt.label }}
          </button>
        </div>

        <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Açıklama / Başlık</label>
            <input v-model="form.title" type="text" required placeholder="Örn: Market, Kira, Altın..."
              class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500/30" />
          </div>
          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Tutar (₺)</label>
            <CurrencyInput v-model="form.amount" required placeholder="0"
              class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500/30" />
          </div>
        </div>

        <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Kategori</label>
            <select v-model="form.categoryId" required
              class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-emerald-500/30">
              <option v-for="cat in filteredCategories" :key="cat.id" :value="cat.id">
                {{ cat.name }}
              </option>
            </select>
          </div>
          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Tarih</label>
            <input v-model="form.transactionDate" type="date" required
              class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500/30" />
          </div>
        </div>

        <div v-if="form.type === 4 && savingsGoals.length > 0">
          <label class="block text-xs font-medium text-slate-600 mb-1">Birikim Hedefine Bağla (Opsiyonel)</label>
          <select v-model="form.savingsGoalId"
            class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-sky-500/30">
            <option :value="null">Hedefe bağlı değil</option>
            <option v-for="g in savingsGoals" :key="g.id" :value="g.id">
              {{ g.title }} ({{ g.assetType }})
            </option>
          </select>
        </div>

        <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Kapsam</label>
            <select v-model="form.scope"
              class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-emerald-500/30">
              <option :value="1">Ortak (Eşimle Paylaşılan)</option>
              <option :value="2">Kişisel</option>
            </select>
          </div>
          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Ödeme Yöntemi</label>
            <select v-model="form.paymentMethod"
              class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-emerald-500/30">
              <option value="Kart">Kredi / Banka Kartı</option>
              <option value="Nakit">Nakit</option>
              <option value="Havale/EFT">Havale / EFT</option>
              <option value="Otomatik Ödeme">Otomatik Ödeme</option>
            </select>
          </div>
        </div>

        <div v-if="form.type === 2 || form.type === 3" class="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Taksit Sayısı</label>
            <select v-model="form.installmentCount"
              class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-emerald-500/30">
              <option :value="1">Peşin (Tek Çekim)</option>
              <option :value="2">2 Taksit</option>
              <option :value="3">3 Taksit</option>
              <option :value="4">4 Taksit</option>
              <option :value="6">6 Taksit</option>
              <option :value="9">9 Taksit</option>
              <option :value="12">12 Taksit</option>
            </select>
          </div>
          <div v-if="form.installmentCount > 1 && form.amount > 0" class="flex items-end">
            <p class="text-xs text-indigo-600 dark:text-indigo-400 font-medium pb-2">
              Aylık ≈ {{ Math.round(Number(form.amount) / form.installmentCount).toLocaleString('tr-TR') }} ₺ × {{ form.installmentCount }} ay
            </p>
          </div>
        </div>

        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">Not (Opsiyonel)</label>
          <input v-model="form.notes" type="text" placeholder="Kısa not..."
            class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500/30" />
        </div>

        <div class="flex justify-end gap-2 pt-2">
          <button type="button" @click="$emit('close')"
            class="px-4 py-2 rounded-xl text-sm font-medium text-slate-600 hover:bg-slate-100 cursor-pointer">
            Vazgeç
          </button>
          <button :disabled="saving" type="submit"
            class="px-5 py-2 rounded-xl text-sm font-semibold bg-emerald-600 hover:bg-emerald-700 text-white transition disabled:opacity-60 cursor-pointer">
            {{ saving ? 'Kaydediliyor...' : 'Kaydet' }}
          </button>
        </div>
      </form>
    </div>
  </div>
</template>
