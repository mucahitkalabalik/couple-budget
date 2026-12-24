<script setup>
import { ref, computed } from 'vue';
import { Plus, Trash2, Search, Download, Upload, Sparkles, X } from 'lucide-vue-next';
import { api } from '../utils/api';
import { formatTRY, formatDateTR, TYPE_META } from '../utils/format';

const props = defineProps({
  transactions: { type: Array, default: () => [] },
  categories: { type: Array, default: () => [] },
  members: { type: Array, default: () => [] },
  year: { type: Number, required: true },
  month: { type: Number, required: true }
});

const emit = defineEmits(['openAdd', 'refresh']);

const search = ref('');
const typeFilter = ref('');
const scopeFilter = ref('');
const memberFilter = ref('');
const importing = ref(false);
const fileInput = ref(null);
const smartInput = ref(null);
const scanningSmart = ref(false);
const parsedPreview = ref([]);
const importingParsed = ref(false);

async function onSmartFileSelected(e) {
  const file = e.target.files?.[0];
  if (!file) return;
  scanningSmart.value = true;
  try {
    const res = await api.parseStatementGemini(file);
    parsedPreview.value = (res.items || []).map((x) => ({ ...x, selected: true }));
    if (parsedPreview.value.length === 0) {
      alert('Ekstreden harcama satırı okunamadı.');
    }
  } catch (err) {
    alert(err.message);
  } finally {
    scanningSmart.value = false;
    if (smartInput.value) smartInput.value.value = '';
  }
}

async function confirmImportParsed() {
  if (importingParsed.value) return;
  const chosen = parsedPreview.value.filter((x) => x.selected);
  if (chosen.length === 0) return;
  importingParsed.value = true;
  try {
    const res = await api.importParsedStatement(chosen);
    parsedPreview.value = [];
    alert(res.message);
    emit('refresh');
  } catch (err) {
    alert(err.message);
  } finally {
    importingParsed.value = false;
  }
}

function exportExcel() {
  window.location.href = `/api/transactions/export?year=${props.year}&month=${props.month}`;
}

async function onFileSelected(e) {
  const file = e.target.files?.[0];
  if (!file) return;
  importing.value = true;
  try {
    const res = await api.importStatement(file);
    alert(res.message);
    emit('refresh');
  } catch (err) {
    alert(err.message);
  } finally {
    importing.value = false;
    if (fileInput.value) fileInput.value.value = '';
  }
}

const filtered = computed(() => {
  return props.transactions.filter((t) => {
    if (typeFilter.value && t.type !== typeFilter.value) return false;
    if (scopeFilter.value && t.scope !== scopeFilter.value) return false;
    if (memberFilter.value && t.userId !== memberFilter.value) return false;
    if (search.value) {
      const q = search.value.toLowerCase();
      if (!t.title.toLowerCase().includes(q) && !(t.notes || '').toLowerCase().includes(q) && !t.categoryName.toLowerCase().includes(q)) {
        return false;
      }
    }
    return true;
  });
});

async function removeTx(id) {
  if (!confirm('Bu işlemi silmek istediğinize emin misiniz?')) return;
  await api.deleteTransaction(id);
  emit('refresh');
}
</script>

<template>
  <div class="space-y-4">
    <div class="bg-white rounded-2xl p-4 border border-slate-100 shadow-xs flex flex-wrap items-center justify-between gap-3">
      <div class="flex flex-wrap items-center gap-2.5 flex-1">
        <div class="relative min-w-[200px] flex-1 max-w-xs">
          <Search class="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
          <input v-model="search" type="text" placeholder="İşlem veya kategori ara..."
            class="w-full pl-9 pr-3 py-2 rounded-xl border border-slate-200 text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500/30" />
        </div>

        <select v-model="typeFilter" class="px-3 py-2 rounded-xl border border-slate-200 text-sm bg-white">
          <option value="">Tüm Türler</option>
          <option value="Income">Gelir</option>
          <option value="Expense">Harcama</option>
          <option value="FixedCost">Sabit Masraf</option>
          <option value="Savings">Birikim</option>
        </select>

        <select v-model="scopeFilter" class="px-3 py-2 rounded-xl border border-slate-200 text-sm bg-white">
          <option value="">Ortak + Kişisel</option>
          <option value="Shared">Sadece Ortak</option>
          <option value="Personal">Sadece Kişisel</option>
        </select>

        <select v-model="memberFilter" class="px-3 py-2 rounded-xl border border-slate-200 text-sm bg-white">
          <option value="">Tüm Üyeler</option>
          <option v-for="m in members" :key="m.id" :value="m.id">{{ m.displayName }}</option>
        </select>
      </div>

      <div class="flex flex-wrap items-center gap-2">
        <input ref="smartInput" type="file" accept=".pdf,image/*" class="hidden" @change="onSmartFileSelected" />
        <button @click="smartInput?.click()" :disabled="scanningSmart"
          class="inline-flex items-center gap-1.5 px-3 py-2 rounded-xl bg-indigo-50 text-indigo-700 hover:bg-indigo-100 text-xs font-semibold disabled:opacity-60 cursor-pointer">
          <Sparkles class="w-4 h-4" /> {{ scanningSmart ? 'Gemini Okuyor...' : 'Ekstre PDF / Görsel Oku' }}
        </button>
        <input ref="fileInput" type="file" accept=".xlsx,.csv" class="hidden" @change="onFileSelected" />
        <button @click="fileInput?.click()" :disabled="importing"
          class="inline-flex items-center gap-1.5 px-3 py-2 rounded-xl border border-slate-200 text-slate-700 hover:bg-slate-100 text-xs font-semibold cursor-pointer">
          <Upload class="w-4 h-4" /> {{ importing ? 'Yükleniyor...' : 'Excel / CSV' }}
        </button>
        <button @click="exportExcel"
          class="inline-flex items-center gap-1.5 px-3 py-2 rounded-xl border border-slate-200 text-slate-700 hover:bg-slate-100 text-xs font-semibold cursor-pointer">
          <Download class="w-4 h-4" /> Excel İndir
        </button>
        <button @click="$emit('openAdd')"
          class="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white text-sm font-semibold cursor-pointer">
          <Plus class="w-4 h-4" /> Yeni İşlem
        </button>
      </div>
    </div>

    <!-- Gemini Ekstre Önizleme -->
    <div v-if="parsedPreview.length > 0" class="bg-white rounded-2xl p-5 border border-indigo-200 shadow-xs space-y-4">
      <div class="flex flex-wrap items-center justify-between gap-2">
        <div>
          <h4 class="text-sm font-bold text-slate-900">Gemini Tarafından Okunan Ekstre Satırları ({{ parsedPreview.length }})</h4>
          <p class="text-xs text-slate-500">İçe aktarmak istediğiniz satırları kontrol edip onaylayın.</p>
        </div>
        <div class="flex items-center gap-2">
          <button :disabled="importingParsed" @click="confirmImportParsed"
            class="px-4 py-2 rounded-xl bg-indigo-600 hover:bg-indigo-700 text-white text-xs font-semibold disabled:opacity-60 cursor-pointer">
            {{ importingParsed ? 'Aktarılıyor...' : 'Seçilenleri İçe Aktar' }}
          </button>
          <button @click="parsedPreview = []" class="p-2 rounded-xl text-slate-400 hover:text-slate-700 cursor-pointer">
            <X class="w-4 h-4" />
          </button>
        </div>
      </div>

      <div class="max-h-72 overflow-y-auto divide-y divide-slate-100">
        <label v-for="(item, idx) in parsedPreview" :key="idx" class="py-2 flex items-center justify-between gap-3 text-xs cursor-pointer">
          <div class="flex items-center gap-2.5 min-w-0">
            <input type="checkbox" v-model="item.selected" class="w-4 h-4 rounded text-indigo-600" />
            <span class="text-slate-400 shrink-0">{{ item.transactionDate }}</span>
            <span class="font-medium text-slate-800 truncate">{{ item.title }}</span>
            <span v-if="item.installmentTotal > 1" class="px-1.5 py-0.5 rounded bg-indigo-50 text-indigo-700 text-[10px]">
              {{ item.installmentTotal }} Taksit
            </span>
          </div>
          <strong class="text-slate-900 shrink-0">{{ formatTRY(item.amount) }}</strong>
        </label>
      </div>
    </div>

    <div class="bg-white rounded-2xl border border-slate-100 shadow-xs overflow-hidden">
      <div v-if="filtered.length === 0" class="py-12 text-center text-sm text-slate-400">
        Filtreye uygun işlem bulunamadı.
      </div>
      <div v-else class="overflow-x-auto">
        <table class="w-full text-sm text-left">
          <thead class="bg-slate-50 text-xs text-slate-500 uppercase border-b border-slate-100">
            <tr>
              <th class="px-4 py-3">Tarih</th>
              <th class="px-4 py-3">Açıklama</th>
              <th class="px-4 py-3">Kategori</th>
              <th class="px-4 py-3">Kişi / Kapsam</th>
              <th class="px-4 py-3">Tür</th>
              <th class="px-4 py-3 text-right">Tutar</th>
              <th class="px-4 py-3 text-right"></th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100">
            <tr v-for="tx in filtered" :key="tx.id" class="hover:bg-slate-50/70 transition">
              <td class="px-4 py-3 text-slate-500 whitespace-nowrap">{{ formatDateTR(tx.transactionDate) }}</td>
              <td class="px-4 py-3">
                <p class="font-medium text-slate-900">{{ tx.title }}</p>
                <p v-if="tx.notes" class="text-xs text-slate-400">{{ tx.notes }}</p>
              </td>
              <td class="px-4 py-3">
                <span class="inline-flex items-center gap-1.5 text-xs font-medium text-slate-700">
                  <span class="w-2 h-2 rounded-full" :style="{ backgroundColor: tx.categoryColor }"></span>
                  {{ tx.categoryName }}
                </span>
              </td>
              <td class="px-4 py-3">
                <div class="flex items-center gap-2">
                  <span class="text-xs font-semibold" :style="{ color: tx.ownerColor }">{{ tx.ownerName }}</span>
                  <span class="text-[11px] px-2 py-0.5 rounded-md bg-slate-100 text-slate-600">
                    {{ tx.scope === 'Shared' ? 'Ortak' : 'Kişisel' }}
                  </span>
                </div>
              </td>
              <td class="px-4 py-3">
                <span :class="TYPE_META[tx.type]?.badge" class="px-2 py-0.5 rounded-md text-xs font-semibold ring-1 ring-inset">
                  {{ TYPE_META[tx.type]?.label }}
                </span>
              </td>
              <td class="px-4 py-3 text-right font-bold whitespace-nowrap" :class="TYPE_META[tx.type]?.text">
                {{ TYPE_META[tx.type]?.sign }}{{ formatTRY(tx.amount) }}
              </td>
              <td class="px-4 py-3 text-right">
                <button @click="removeTx(tx.id)" title="Sil" class="p-1.5 rounded-lg text-slate-400 hover:text-rose-600 hover:bg-rose-50 cursor-pointer">
                  <Trash2 class="w-4 h-4" />
                </button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  </div>
</template>
