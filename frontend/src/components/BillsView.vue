<script setup>
import { ref, computed } from 'vue';
import { CheckCircle2, Clock, Plus, Trash2 } from 'lucide-vue-next';
import { api } from '../utils/api';
import { formatTRY } from '../utils/format';
import CurrencyInput from './CurrencyInput.vue';

const props = defineProps({
  bills: { type: Array, default: () => [] },
  categories: { type: Array, default: () => [] }
});

const emit = defineEmits(['refresh']);

const showNew = ref(false);
const creatingBill = ref(false);
const payingId = ref(null);
const fixedCategories = computed(() => props.categories.filter((c) => c.typeId === 3));
const newBill = ref({ title: '', categoryId: null, expectedAmount: '', dueDayOfMonth: 15 });

async function createBill() {
  if (creatingBill.value) return;
  creatingBill.value = true;
  try {
    const catId = newBill.value.categoryId || fixedCategories.value[0]?.id;
    await api.createBill({
      title: newBill.value.title,
      categoryId: catId,
      expectedAmount: Number(newBill.value.expectedAmount),
      dueDayOfMonth: Number(newBill.value.dueDayOfMonth)
    });
    newBill.value = { title: '', categoryId: null, expectedAmount: '', dueDayOfMonth: 15 };
    showNew.value = false;
    emit('refresh');
  } finally {
    creatingBill.value = false;
  }
}

async function markPaid(bill) {
  if (payingId.value) return;
  payingId.value = bill.id;
  try {
    await api.payBill(bill.id, { actualAmount: bill.expectedAmount, paymentMethod: 'Otomatik Ödeme' });
    emit('refresh');
  } finally {
    payingId.value = null;
  }
}

async function removeBill(id) {
  if (!confirm('Bu sabit masrafı silmek istiyor musunuz?')) return;
  await api.deleteBill(id);
  emit('refresh');
}
</script>

<template>
  <div class="space-y-5">
    <div class="flex flex-wrap items-center justify-between gap-3 bg-white rounded-2xl p-5 border border-slate-100 shadow-xs">
      <div>
        <h3 class="text-base font-bold text-slate-900">Aylık Sabit Masraflar & Faturalar</h3>
        <p class="text-xs text-slate-500">Ödediğiniz faturaları tek tıkla "Ödendi" işaretleyip masraflarınıza otomatik işleyin.</p>
      </div>
      <button @click="showNew = !showNew"
        class="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-indigo-600 hover:bg-indigo-700 text-white text-sm font-semibold cursor-pointer">
        <Plus class="w-4 h-4" /> Yeni Sabit Masraf
      </button>
    </div>

    <form v-if="showNew" @submit.prevent="createBill" class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3 items-end">
      <div>
        <label class="block text-xs font-medium text-slate-600 mb-1">Masraf / Fatura Adı</label>
        <input v-model="newBill.title" type="text" required placeholder="Örn: Su Faturası"
          class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
      </div>
      <div>
        <label class="block text-xs font-medium text-slate-600 mb-1">Kategori</label>
        <select v-model="newBill.categoryId" class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm bg-white">
          <option v-for="c in fixedCategories" :key="c.id" :value="c.id">{{ c.name }}</option>
        </select>
      </div>
      <div>
        <label class="block text-xs font-medium text-slate-600 mb-1">Beklenen Tutar (₺)</label>
        <CurrencyInput v-model="newBill.expectedAmount" required placeholder="1.500"
          class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
      </div>
      <div>
        <label class="block text-xs font-medium text-slate-600 mb-1">Ayın Günü (1-31)</label>
        <input v-model="newBill.dueDayOfMonth" type="number" min="1" max="31" required
          class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
      </div>
      <button :disabled="creatingBill" type="submit" class="py-2 px-4 rounded-xl bg-indigo-600 hover:bg-indigo-700 text-white text-sm font-semibold disabled:opacity-60 cursor-pointer">
        {{ creatingBill ? 'Kaydediliyor...' : 'Kaydet' }}
      </button>
    </form>

    <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
      <div v-for="bill in bills" :key="bill.id"
        class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs flex items-center justify-between gap-4">
        <div class="space-y-1">
          <div class="flex items-center gap-2">
            <span class="w-2.5 h-2.5 rounded-full" :style="{ backgroundColor: bill.categoryColor }"></span>
            <h4 class="font-bold text-slate-900">{{ bill.title }}</h4>
          </div>
          <p class="text-xs text-slate-500">
            {{ bill.categoryName }} · Her ayın {{ bill.dueDayOfMonth }}. günü
          </p>
          <p class="text-lg font-bold text-slate-900">{{ formatTRY(bill.expectedAmount) }}</p>
        </div>

        <div class="flex items-center gap-2">
          <span v-if="bill.isPaidThisMonth"
            class="inline-flex items-center gap-1 px-3 py-1.5 rounded-xl bg-emerald-50 text-emerald-700 text-xs font-semibold">
            <CheckCircle2 class="w-4 h-4" /> Bu Ay Ödendi
          </span>
          <button v-else :disabled="payingId === bill.id" @click="markPaid(bill)"
            class="inline-flex items-center gap-1 px-3.5 py-2 rounded-xl bg-indigo-600 hover:bg-indigo-700 text-white text-xs font-semibold disabled:opacity-60 cursor-pointer">
            <Clock class="w-3.5 h-3.5" /> {{ payingId === bill.id ? 'İşleniyor...' : 'Ödendi İşaretle' }}
          </button>
          <button @click="removeBill(bill.id)" class="p-2 rounded-lg text-slate-400 hover:text-rose-600 hover:bg-rose-50 cursor-pointer">
            <Trash2 class="w-4 h-4" />
          </button>
        </div>
      </div>
    </div>
  </div>
</template>
