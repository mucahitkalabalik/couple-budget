<script setup>
import { ref, computed } from 'vue';
import { ShoppingBag, Plus, CheckCircle2, Trash2, ShoppingCart } from 'lucide-vue-next';
import { api } from '../utils/api';
import { formatTRY, formatDateTR } from '../utils/format';
import CurrencyInput from './CurrencyInput.vue';

const props = defineProps({
  items: { type: Array, default: () => [] },
  categories: { type: Array, default: () => [] }
});

const emit = defineEmits(['refresh']);

const showNew = ref(false);
const creatingItem = ref(false);
const purchasingBusy = ref(false);
const expenseCategories = computed(() => props.categories.filter((c) => c.typeId === 2 || c.typeId === 3));

const newItem = ref({
  title: '',
  categoryId: null,
  estimatedAmount: '',
  priority: 'Orta',
  notes: ''
});

const purchasingId = ref(null);
const actualAmountInput = ref('');
const paymentMethodInput = ref('Kart');

const pendingItems = computed(() => props.items.filter((i) => !i.isPurchased));
const purchasedItems = computed(() => props.items.filter((i) => i.isPurchased));
const totalEstimated = computed(() => pendingItems.value.reduce((sum, i) => sum + Number(i.estimatedAmount), 0));

const priorityBadge = {
  Yüksek: 'bg-rose-50 text-rose-700 ring-rose-200',
  Orta: 'bg-amber-50 text-amber-700 ring-amber-200',
  Düşük: 'bg-slate-100 text-slate-600 ring-slate-200'
};

async function createItem() {
  if (creatingItem.value) return;
  creatingItem.value = true;
  try {
    const catId = newItem.value.categoryId || expenseCategories.value[0]?.id;
    await api.createShopping({
      title: newItem.value.title,
      categoryId: catId,
      estimatedAmount: Number(newItem.value.estimatedAmount),
      priority: newItem.value.priority,
      notes: newItem.value.notes || null
    });
    newItem.value = { title: '', categoryId: null, estimatedAmount: '', priority: 'Orta', notes: '' };
    showNew.value = false;
    emit('refresh');
  } finally {
    creatingItem.value = false;
  }
}

function startPurchase(item) {
  purchasingId.value = item.id;
  actualAmountInput.value = item.estimatedAmount;
  paymentMethodInput.value = 'Kart';
}

async function confirmPurchase(item) {
  if (purchasingBusy.value) return;
  purchasingBusy.value = true;
  try {
    await api.purchaseShopping(item.id, {
      actualAmount: Number(actualAmountInput.value || item.estimatedAmount),
      paymentMethod: paymentMethodInput.value
    });
    purchasingId.value = null;
    emit('refresh');
  } finally {
    purchasingBusy.value = false;
  }
}

async function removeItem(id) {
  if (!confirm('Bu ürünü listeden silmek istiyor musunuz?')) return;
  await api.deleteShopping(id);
  emit('refresh');
}
</script>

<template>
  <div class="space-y-6">
    <div class="bg-gradient-to-r from-amber-500 to-orange-600 rounded-2xl p-6 text-white flex flex-wrap items-center justify-between gap-4 shadow-sm">
      <div class="flex items-center gap-4">
        <div class="p-3 rounded-2xl bg-white/15">
          <ShoppingBag class="w-8 h-8" />
        </div>
        <div>
          <p class="text-xs text-amber-100 font-medium">Ev İhtiyaçları & Alınacaklar Planı</p>
          <p class="text-2xl font-bold">{{ formatTRY(totalEstimated) }}</p>
          <p class="text-xs text-amber-100">{{ pendingItems.length }} bekleyen ihtiyaç</p>
        </div>
      </div>

      <button @click="showNew = !showNew"
        class="inline-flex items-center gap-1.5 px-4 py-2.5 rounded-xl bg-white text-slate-900 text-xs font-semibold hover:bg-amber-50 transition cursor-pointer">
        <Plus class="w-4 h-4" /> Yeni İhtiyaç Ekle
      </button>
    </div>

    <form v-if="showNew" @submit.prevent="createItem" class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3 items-end">
      <div>
        <label class="block text-xs font-medium text-slate-600 mb-1">Alınacak Ürün / İhtiyaç</label>
        <input v-model="newItem.title" type="text" required placeholder="Örn: Kahve Makinesi, Uçak Bileti"
          class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
      </div>
      <div>
        <label class="block text-xs font-medium text-slate-600 mb-1">Kategori</label>
        <select v-model="newItem.categoryId" class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm bg-white">
          <option v-for="c in expenseCategories" :key="c.id" :value="c.id">{{ c.name }}</option>
        </select>
      </div>
      <div>
        <label class="block text-xs font-medium text-slate-600 mb-1">Tahmini Bütçe (₺)</label>
        <CurrencyInput v-model="newItem.estimatedAmount" required placeholder="5.000"
          class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
      </div>
      <div>
        <label class="block text-xs font-medium text-slate-600 mb-1">Öncelik</label>
        <select v-model="newItem.priority" class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm bg-white">
          <option value="Yüksek">Yüksek</option>
          <option value="Orta">Orta</option>
          <option value="Düşük">Düşük</option>
        </select>
      </div>
      <button :disabled="creatingItem" type="submit" class="py-2 px-4 rounded-xl bg-orange-600 hover:bg-orange-700 text-white text-sm font-semibold disabled:opacity-60 cursor-pointer">
        {{ creatingItem ? 'Ekleniyor...' : 'Listeye Ekle' }}
      </button>
    </form>

    <!-- Bekleyenler -->
    <div class="space-y-3">
      <h3 class="text-sm font-bold text-slate-800">Alınacaklar ({{ pendingItems.length }})</h3>
      <div v-if="pendingItems.length === 0" class="bg-white rounded-2xl p-8 border border-slate-100 text-center text-sm text-slate-400">
        Henüz planlanmış bir ihtiyaç yok. Yukarıdan yeni ihtiyaç ekleyebilirsiniz.
      </div>
      <div v-else class="grid grid-cols-1 md:grid-cols-2 gap-4">
        <div v-for="item in pendingItems" :key="item.id" class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs space-y-3">
          <div class="flex items-start justify-between gap-3">
            <div>
              <div class="flex items-center gap-2 mb-1">
                <span :class="priorityBadge[item.priority] || priorityBadge.Orta" class="px-2 py-0.5 rounded-md text-[10px] font-semibold ring-1 ring-inset">
                  {{ item.priority }} Öncelik
                </span>
                <span class="text-xs text-slate-500">{{ item.categoryName }}</span>
              </div>
              <h4 class="text-base font-bold text-slate-900">{{ item.title }}</h4>
              <p class="text-xs text-slate-400">
                Ekleyen: <span :style="{ color: item.createdByColor }" class="font-medium">{{ item.createdByName }}</span>
              </p>
            </div>
            <div class="text-right">
              <p class="text-xs text-slate-400">Tahmini</p>
              <p class="text-lg font-bold text-orange-600">{{ formatTRY(item.estimatedAmount) }}</p>
            </div>
          </div>

          <div v-if="purchasingId === item.id" class="pt-3 border-t border-slate-100 space-y-2">
            <div class="grid grid-cols-2 gap-2">
              <CurrencyInput v-model="actualAmountInput" placeholder="Gerçek Tutar (₺)"
                class="w-full px-3 py-1.5 rounded-xl border border-slate-200 text-sm" />
              <select v-model="paymentMethodInput" class="w-full px-2 py-1.5 rounded-xl border border-slate-200 text-xs bg-white">
                <option value="Kart">Kart</option>
                <option value="Nakit">Nakit</option>
                <option value="Havale/EFT">Havale / EFT</option>
              </select>
            </div>
            <div class="flex gap-2">
              <button :disabled="purchasingBusy" @click="confirmPurchase(item)"
                class="flex-1 py-1.5 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-semibold disabled:opacity-60 cursor-pointer">
                {{ purchasingBusy ? 'İşleniyor...' : 'Onayla & Harcamaya İşle' }}
              </button>
              <button :disabled="purchasingBusy" @click="purchasingId = null"
                class="px-3 py-1.5 rounded-xl bg-slate-100 text-slate-600 text-xs font-medium disabled:opacity-60 cursor-pointer">
                İptal
              </button>
            </div>
          </div>

          <div v-else class="flex items-center justify-between gap-2 pt-2 border-t border-slate-100">
            <button @click="startPurchase(item)"
              class="flex-1 py-2 rounded-xl bg-emerald-50 hover:bg-emerald-100 text-emerald-700 text-xs font-semibold flex items-center justify-center gap-1.5 transition cursor-pointer">
              <ShoppingCart class="w-3.5 h-3.5" /> Alındı & Harcamaya Dönüştür
            </button>
            <button @click="removeItem(item.id)" class="p-2 rounded-xl text-slate-400 hover:text-rose-600 hover:bg-rose-50 cursor-pointer">
              <Trash2 class="w-4 h-4" />
            </button>
          </div>
        </div>
      </div>
    </div>

    <!-- Alınanlar -->
    <div v-if="purchasedItems.length > 0" class="space-y-3">
      <h3 class="text-sm font-bold text-slate-500">Alınanlar ({{ purchasedItems.length }})</h3>
      <div class="bg-white rounded-2xl border border-slate-100 shadow-xs divide-y divide-slate-100">
        <div v-for="item in purchasedItems" :key="item.id" class="px-5 py-3 flex items-center justify-between gap-3">
          <div class="flex items-center gap-3">
            <CheckCircle2 class="w-4 h-4 text-emerald-600 shrink-0" />
            <div>
              <p class="text-sm font-medium text-slate-700 line-through">{{ item.title }}</p>
              <p class="text-xs text-slate-400">{{ item.categoryName }} · {{ formatDateTR(item.purchasedAtUtc) }}</p>
            </div>
          </div>
          <div class="flex items-center gap-3">
            <span class="text-sm font-bold text-emerald-600">{{ formatTRY(item.actualAmount) }}</span>
            <button @click="removeItem(item.id)" class="p-1 text-slate-400 hover:text-rose-600 cursor-pointer">
              <Trash2 class="w-4 h-4" />
            </button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
