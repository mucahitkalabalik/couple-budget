<script setup>
import { ref } from 'vue';
import { Copy, Check, Plus, Trash2, Users, RotateCcw } from 'lucide-vue-next';
import { api } from '../utils/api';
import CurrencyInput from './CurrencyInput.vue';

const props = defineProps({
  user: { type: Object, required: true },
  household: { type: Object, required: true },
  categories: { type: Array, default: () => [] }
});

const emit = defineEmits(['refresh', 'profileUpdated']);

const profileForm = ref({
  displayName: props.user.displayName,
  avatarColor: props.user.avatarColor,
  householdName: props.household.name,
  monthlySpendingLimit: props.household.monthlySpendingLimit
});

const copied = ref(false);
const savingProfile = ref(false);
const resetting = ref(false);
const addingCat = ref(false);
const newCat = ref({ name: '', type: 2, color: '#f97316' });

async function handleResetData() {
  if (!confirm('Tüm gelir, harcama, sabit masraf, birikim ve alınacaklar verileriniz kalıcı olarak silinecek. Emin misiniz?')) return;
  resetting.value = true;
  try {
    const res = await api.resetData();
    alert(res.message);
    emit('refresh');
  } finally {
    resetting.value = false;
  }
}

function copyInvite() {
  navigator.clipboard.writeText(props.household.inviteCode);
  copied.value = true;
  setTimeout(() => (copied.value = false), 2000);
}

async function saveProfile() {
  savingProfile.value = true;
  try {
    const updated = await api.updateProfile({
      ...profileForm.value,
      monthlySpendingLimit: Number(profileForm.value.monthlySpendingLimit)
    });
    emit('profileUpdated', updated);
  } finally {
    savingProfile.value = false;
  }
}

async function addCategory() {
  if (addingCat.value) return;
  addingCat.value = true;
  try {
    await api.createCategory(newCat.value);
    newCat.value.name = '';
    emit('refresh');
  } finally {
    addingCat.value = false;
  }
}

async function saveCategoryLimit(cat, val) {
  const num = val ? Number(val) : null;
  await api.updateCategoryLimit(cat.id, num);
  emit('refresh');
}

async function removeCategory(id) {
  try {
    await api.deleteCategory(id);
    emit('refresh');
  } catch (err) {
    alert(err.message);
  }
}
</script>

<template>
  <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
    <!-- Hane ve Eş Daveti -->
    <div class="bg-white rounded-2xl p-6 border border-slate-100 shadow-xs space-y-5">
      <div>
        <h3 class="text-base font-bold text-slate-900">Hane & Profil Ayarları</h3>
        <p class="text-xs text-slate-500">Eşiniz kayıt olurken aşağıdaki davet kodunu girerek aynı bütçeye katılabilir.</p>
      </div>

      <div class="p-4 rounded-xl bg-emerald-50 border border-emerald-200 flex items-center justify-between gap-3">
        <div>
          <p class="text-xs font-medium text-emerald-800">Eşiniz İçin Hane Davet Kodu</p>
          <p class="text-lg font-mono font-bold text-emerald-900 tracking-wider">{{ household.inviteCode }}</p>
        </div>
        <button @click="copyInvite"
          class="inline-flex items-center gap-1.5 px-3 py-2 rounded-xl bg-white text-emerald-700 text-xs font-semibold border border-emerald-200 cursor-pointer">
          <Check v-if="copied" class="w-4 h-4" />
          <Copy v-else class="w-4 h-4" />
          {{ copied ? 'Kopyalandı' : 'Kopyala' }}
        </button>
      </div>

      <div>
        <p class="text-xs font-semibold text-slate-600 mb-2 flex items-center gap-1.5">
          <Users class="w-4 h-4" /> Hane Üyeleri ({{ household.members.length }})
        </p>
        <div class="flex flex-wrap gap-2">
          <div v-for="m in household.members" :key="m.id"
            class="inline-flex items-center gap-2 px-3 py-1.5 rounded-xl bg-slate-50 border border-slate-200 text-xs font-medium">
            <span class="w-3 h-3 rounded-full" :style="{ backgroundColor: m.avatarColor }"></span>
            {{ m.displayName }} <span class="text-slate-400">({{ m.email }})</span>
          </div>
        </div>
      </div>

      <form @submit.prevent="saveProfile" class="space-y-3 pt-2 border-t border-slate-100">
        <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Görünen Adınız</label>
            <input v-model="profileForm.displayName" type="text" required class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
          </div>
          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Profil Renginiz</label>
            <input v-model="profileForm.avatarColor" type="color" class="w-full h-9 px-1 py-1 rounded-xl border border-slate-200" />
          </div>
        </div>
        <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Hane Adı</label>
            <input v-model="profileForm.householdName" type="text" required class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
          </div>
          <div>
            <label class="block text-xs font-medium text-slate-600 mb-1">Aylık Harcama Limiti (₺)</label>
            <CurrencyInput v-model="profileForm.monthlySpendingLimit" required class="w-full px-3 py-2 rounded-xl border border-slate-200 text-sm" />
          </div>
        </div>
        <button :disabled="savingProfile" type="submit"
          class="px-5 py-2 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white text-sm font-semibold cursor-pointer">
          {{ savingProfile ? 'Kaydediliyor...' : 'Ayarları Kaydet' }}
        </button>
      </form>

      <div class="pt-4 border-t border-slate-100 flex flex-wrap items-center justify-between gap-3">
        <div>
          <p class="text-xs font-bold text-rose-600">Veri Sıfırlama</p>
          <p class="text-[11px] text-slate-500">Tüm gelir, harcama, fatura, birikim ve alınacaklar kayıtlarını siler.</p>
        </div>
        <button @click="handleResetData" :disabled="resetting" type="button"
          class="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-rose-600 hover:bg-rose-700 text-white text-xs font-semibold disabled:opacity-60 cursor-pointer">
          <RotateCcw class="w-3.5 h-3.5" /> {{ resetting ? 'Sıfırlanıyor...' : 'Tüm Verileri Sıfırla' }}
        </button>
      </div>
    </div>

    <!-- Kategoriler -->
    <div class="bg-white rounded-2xl p-6 border border-slate-100 shadow-xs space-y-4">
      <div>
        <h3 class="text-base font-bold text-slate-900">Kategoriler</h3>
        <p class="text-xs text-slate-500">Kendi gelir, harcama, masraf ve birikim kategorilerinizi ekleyin.</p>
      </div>

      <form @submit.prevent="addCategory" class="flex flex-wrap gap-2">
        <input v-model="newCat.name" type="text" required placeholder="Yeni kategori adı..."
          class="flex-1 min-w-[150px] px-3 py-2 rounded-xl border border-slate-200 text-sm" />
        <select v-model="newCat.type" class="px-3 py-2 rounded-xl border border-slate-200 text-sm bg-white">
          <option :value="1">Gelir</option>
          <option :value="2">Harcama</option>
          <option :value="3">Masraf</option>
          <option :value="4">Birikim</option>
        </select>
        <input v-model="newCat.color" type="color" class="w-10 h-9 p-1 rounded-xl border border-slate-200" />
        <button :disabled="addingCat" type="submit" class="inline-flex items-center gap-1 px-3.5 py-2 rounded-xl bg-slate-900 text-white text-sm font-semibold disabled:opacity-60 cursor-pointer">
          <Plus class="w-4 h-4" /> {{ addingCat ? 'Ekleniyor...' : 'Ekle' }}
        </button>
      </form>

      <div class="max-h-80 overflow-y-auto divide-y divide-slate-100 pr-1">
        <div v-for="c in categories" :key="c.id" class="py-2.5 flex items-center justify-between gap-2">
          <div class="flex items-center gap-2.5 min-w-0">
            <span class="w-3 h-3 rounded-full shrink-0" :style="{ backgroundColor: c.color }"></span>
            <span class="text-sm font-medium text-slate-800 truncate">{{ c.name }}</span>
            <span class="text-[11px] px-2 py-0.5 rounded-md bg-slate-100 text-slate-500 shrink-0">
              {{ c.type === 'Income' ? 'Gelir' : c.type === 'Expense' ? 'Harcama' : c.type === 'FixedCost' ? 'Masraf' : 'Birikim' }}
            </span>
          </div>
          <div class="flex items-center gap-2 shrink-0">
            <input
              v-if="c.typeId === 2 || c.typeId === 3"
              :value="c.monthlyLimit || ''"
              @change="saveCategoryLimit(c, $event.target.value)"
              type="number"
              min="0"
              placeholder="Aylık Limit ₺"
              class="w-28 px-2 py-1 rounded-lg border border-slate-200 text-xs"
            />
            <button v-if="!c.isDefault" @click="removeCategory(c.id)" class="p-1 text-slate-400 hover:text-rose-600 cursor-pointer">
              <Trash2 class="w-4 h-4" />
            </button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
