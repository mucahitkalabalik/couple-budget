<script setup>
import { ref, computed } from 'vue';
import { Calendar as CalendarIcon, CheckCircle2, Clock, CreditCard } from 'lucide-vue-next';
import { api } from '../utils/api';
import { formatTRY, MONTH_NAMES_TR } from '../utils/format';

const props = defineProps({
  year: { type: Number, required: true },
  month: { type: Number, required: true },
  bills: { type: Array, default: () => [] },
  transactions: { type: Array, default: () => [] }
});

const emit = defineEmits(['refresh']);

const selectedDay = ref(new Date().getDate());
const payingId = ref(null);

const weekDays = ['Pzt', 'Sal', 'Çar', 'Per', 'Cum', 'Cmt', 'Paz'];

const daysInMonth = computed(() => new Date(props.year, props.month, 0).getDate());

const firstDayOffset = computed(() => {
  const jsDay = new Date(props.year, props.month - 1, 1).getDay(); // 0=Sun..6=Sat
  return jsDay === 0 ? 6 : jsDay - 1; // 0=Mon..6=Sun
});

const installments = computed(() =>
  props.transactions.filter((t) => t.installmentTotal > 1)
);

function getBillsForDay(day) {
  const maxDay = daysInMonth.value;
  return props.bills.filter((b) => Math.min(b.dueDayOfMonth, maxDay) === day);
}

function getInstallmentsForDay(day) {
  return installments.value.filter((t) => new Date(t.transactionDate).getDate() === day);
}

const selectedDayBills = computed(() => getBillsForDay(selectedDay.value));
const selectedDayInstallments = computed(() => getInstallmentsForDay(selectedDay.value));

const isToday = (day) => {
  const now = new Date();
  return now.getFullYear() === props.year && now.getMonth() + 1 === props.month && now.getDate() === day;
};

async function markBillPaid(bill) {
  if (payingId.value) return;
  payingId.value = bill.id;
  try {
    await api.payBill(bill.id, { actualAmount: bill.expectedAmount, paymentMethod: 'Otomatik Ödeme' });
    emit('refresh');
  } finally {
    payingId.value = null;
  }
}
</script>

<template>
  <div class="space-y-6">
    <div class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs">
      <div class="flex flex-wrap items-center justify-between gap-3 mb-4">
        <div class="flex items-center gap-2.5">
          <CalendarIcon class="w-5 h-5 text-indigo-600" />
          <div>
            <h3 class="text-base font-bold text-slate-900">
              {{ MONTH_NAMES_TR[month - 1] }} {{ year }} · Ödeme & Taksit Takvimi
            </h3>
            <p class="text-xs text-slate-500">Günlere tıklayarak o günkü fatura ve kredi kartı taksitlerini görebilirsiniz.</p>
          </div>
        </div>
        <div class="flex items-center gap-3 text-[11px]">
          <span class="inline-flex items-center gap-1"><span class="w-2.5 h-2.5 rounded-full bg-emerald-500"></span> Ödenmiş Fatura</span>
          <span class="inline-flex items-center gap-1"><span class="w-2.5 h-2.5 rounded-full bg-amber-500"></span> Bekleyen Fatura</span>
          <span class="inline-flex items-center gap-1"><span class="w-2.5 h-2.5 rounded-full bg-indigo-500"></span> Taksit</span>
        </div>
      </div>

      <div class="grid grid-cols-7 gap-1.5 text-center text-xs font-semibold text-slate-500 mb-2">
        <div v-for="w in weekDays" :key="w" class="py-1">{{ w }}</div>
      </div>

      <div class="grid grid-cols-7 gap-1.5">
        <div v-for="n in firstDayOffset" :key="'empty-' + n" class="min-h-[70px] sm:min-h-[84px] rounded-xl bg-slate-50/40"></div>

        <button
          v-for="day in daysInMonth"
          :key="day"
          @click="selectedDay = day"
          :class="[
            selectedDay === day ? 'ring-2 ring-emerald-500 bg-emerald-50/40 dark:bg-emerald-500/10' : 'bg-slate-50/70 hover:bg-slate-100/80',
            isToday(day) ? 'border-emerald-400' : 'border-slate-100'
          ]"
          class="min-h-[70px] sm:min-h-[84px] p-1.5 rounded-xl border text-left flex flex-col justify-between transition cursor-pointer"
        >
          <span :class="isToday(day) ? 'bg-emerald-600 text-white px-1.5 py-0.5 rounded-md' : 'text-slate-700'"
            class="text-xs font-bold self-start">
            {{ day }}
          </span>

          <div class="space-y-1 w-full overflow-hidden">
            <div v-for="b in getBillsForDay(day)" :key="'b-' + b.id"
              :class="b.isPaidThisMonth ? 'bg-emerald-100 text-emerald-800' : 'bg-amber-100 text-amber-800'"
              class="px-1.5 py-0.5 rounded text-[10px] font-semibold truncate">
              {{ b.title }}
            </div>
            <div v-for="t in getInstallmentsForDay(day)" :key="'t-' + t.id"
              class="px-1.5 py-0.5 rounded bg-indigo-100 text-indigo-800 text-[10px] font-semibold truncate">
              {{ t.title }}
            </div>
          </div>
        </button>
      </div>
    </div>

    <!-- Seçili Gün Detayı -->
    <div class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs space-y-3">
      <h4 class="text-sm font-bold text-slate-900">
        {{ selectedDay }} {{ MONTH_NAMES_TR[month - 1] }} {{ year }} Ödemeleri
      </h4>

      <div v-if="selectedDayBills.length === 0 && selectedDayInstallments.length === 0" class="text-xs text-slate-400 py-4">
        Bu gün için planlanmış fatura veya taksit ödemesi yok.
      </div>

      <div v-else class="divide-y divide-slate-100">
        <div v-for="b in selectedDayBills" :key="'det-b-' + b.id" class="py-3 flex flex-wrap items-center justify-between gap-3">
          <div>
            <p class="text-sm font-semibold text-slate-900">{{ b.title }}</p>
            <p class="text-xs text-slate-500">{{ b.categoryName }} · Sabit Fatura</p>
          </div>
          <div class="flex items-center gap-3">
            <span class="text-sm font-bold text-slate-900">{{ formatTRY(b.expectedAmount) }}</span>
            <span v-if="b.isPaidThisMonth" class="inline-flex items-center gap-1 px-2.5 py-1 rounded-lg bg-emerald-50 text-emerald-700 text-xs font-semibold">
              <CheckCircle2 class="w-3.5 h-3.5" /> Ödendi
            </span>
            <button v-else :disabled="payingId === b.id" @click="markBillPaid(b)"
              class="inline-flex items-center gap-1 px-3 py-1.5 rounded-lg bg-indigo-600 text-white text-xs font-semibold disabled:opacity-60 cursor-pointer">
              <Clock class="w-3.5 h-3.5" /> {{ payingId === b.id ? 'İşleniyor...' : 'Ödendi İşaretle' }}
            </button>
          </div>
        </div>

        <div v-for="t in selectedDayInstallments" :key="'det-t-' + t.id" class="py-3 flex flex-wrap items-center justify-between gap-3">
          <div class="flex items-center gap-2.5">
            <CreditCard class="w-4 h-4 text-indigo-600 shrink-0" />
            <div>
              <p class="text-sm font-semibold text-slate-900">{{ t.title }}</p>
              <p class="text-xs text-slate-500">{{ t.categoryName }} · {{ t.installmentIndex }}/{{ t.installmentTotal }} Taksit</p>
            </div>
          </div>
          <span class="text-sm font-bold text-indigo-600">{{ formatTRY(t.amount) }}</span>
        </div>
      </div>
    </div>
  </div>
</template>
