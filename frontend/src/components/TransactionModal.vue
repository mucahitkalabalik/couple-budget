<script setup>
import { ref, computed, watch } from 'vue';
import { X, Mic, MicOff, Camera } from 'lucide-vue-next';
import Tesseract from 'tesseract.js';
import { api } from '../utils/api';
import { parseTurkishVoiceCommand } from '../utils/voiceParser';
import CurrencyInput from './CurrencyInput.vue';

const props = defineProps({
  open: Boolean,
  categories: { type: Array, default: () => [] },
  savingsGoals: { type: Array, default: () => [] },
  initialDate: { type: String, default: '' },
  initialType: { type: Number, default: 2 }
});

const emit = defineEmits(['close', 'saved']);

const saving = ref(false);
const error = ref('');
const listening = ref(false);
const voiceTranscript = ref('');
const scanningReceipt = ref(false);
const ocrProgress = ref(0);
const receiptInput = ref(null);
const speechSupported = typeof window !== 'undefined' && ('SpeechRecognition' in window || 'webkitSpeechRecognition' in window);

async function onReceiptSelected(e) {
  const file = e.target.files?.[0];
  if (!file) return;
  scanningReceipt.value = true;
  ocrProgress.value = 0;
  error.value = '';
  try {
    // Önce sunucu üzerinden Gemini Vision ile dene; yapılandırılmamışsa Tesseract.js'e düş
    try {
      const gem = await api.parseReceiptGemini(file);
      form.value.type = 2;
      if (gem.amount > 0) form.value.amount = gem.amount;
      if (gem.title) form.value.title = gem.title.slice(0, 80);
      if (gem.categoryId) form.value.categoryId = gem.categoryId;
      if (gem.transactionDate && /^\d{4}-\d{2}-\d{2}$/.test(gem.transactionDate)) {
        form.value.transactionDate = gem.transactionDate;
      }
      voiceTranscript.value = `Gemini Fiş Okuma: ${gem.title || 'Mağaza'} · ${gem.amount ? gem.amount + ' ₺' : ''}`;
      return;
    } catch (gemErr) {
      if (gemErr.status && gemErr.status !== 503) {
        // 503 dışı hata olsa bile Tesseract ile şansımızı deneyelim
      }
    }

    const { data } = await Tesseract.recognize(file, 'tur+eng', {
      logger: (m) => {
        if (m.status === 'recognizing text' && typeof m.progress === 'number') {
          ocrProgress.value = Math.round(m.progress * 100);
        }
      }
    });
    const text = data?.text || '';
    const lines = text.split('\n').map((l) => l.trim()).filter((l) => l.length > 2);

    // 1. Toplam tutarı bul (TOPLAM satırı öncelikli, yoksa en büyük ondalıklı tutar)
    let detectedAmount = 0;
    const totalLine = lines.find((l) => /(toplam|total|ödenecek|genel)/i.test(l) && /\d+[.,]\d{2}/.test(l));
    const extractNum = (str) => {
      const m = str.match(/(\d{1,3}(?:[.,]\d{3})*[.,]\d{2})/g);
      if (!m) return 0;
      const last = m[m.length - 1];
      // Son ayırıcıyı ondalık kabul et
      const norm = last.replace(/[.,](?=\d{3}[.,])/g, '').replace(',', '.');
      const val = Number(norm);
      return Number.isNaN(val) ? 0 : val;
    };

    if (totalLine) {
      detectedAmount = extractNum(totalLine);
    }
    if (!detectedAmount) {
      for (const l of lines) {
        const val = extractNum(l);
        if (val > detectedAmount && val < 1000000) detectedAmount = val;
      }
    }

    // 2. Mağaza adını ilk anlamlı satırlardan yakala
    const merchantLine = lines.slice(0, 4).find((l) => /[a-zA-ZçğıöşüÇĞİÖŞÜ]{3,}/.test(l) && !/^(fiş|tarih|saat|vergi|vkn)/i.test(l));
    const parsed = parseTurkishVoiceCommand(`${merchantLine || 'Fiş Harcaması'} ${detectedAmount || ''}`, props.categories);

    form.value.type = 2;
    if (detectedAmount > 0) form.value.amount = detectedAmount;
    if (merchantLine) form.value.title = merchantLine.slice(0, 60);
    if (parsed.categoryId) form.value.categoryId = parsed.categoryId;
    voiceTranscript.value = `Fişten okundu: ${merchantLine || 'Mağaza'} · ${detectedAmount ? detectedAmount + ' ₺' : 'Tutar bulunamadı'}`;
  } catch {
    error.value = 'Fiş okunamadı, lütfen daha net bir fotoğraf deneyin.';
  } finally {
    scanningReceipt.value = false;
    if (receiptInput.value) receiptInput.value.value = '';
  }
}

function startVoiceInput() {
  if (!speechSupported) {
    error.value = 'Tarayıcınız sesle girişi desteklemiyor (Chrome / Safari önerilir).';
    return;
  }
  if (listening.value) return;

  const SpeechRec = window.SpeechRecognition || window.webkitSpeechRecognition;
  const recognition = new SpeechRec();
  recognition.lang = 'tr-TR';
  recognition.interimResults = false;
  recognition.maxAlternatives = 1;

  listening.value = true;
  error.value = '';
  voiceTranscript.value = '';

  recognition.onresult = (event) => {
    const text = event.results?.[0]?.[0]?.transcript || '';
    voiceTranscript.value = text;
    const parsed = parseTurkishVoiceCommand(text, props.categories);
    form.value.type = parsed.type;
    if (parsed.categoryId) form.value.categoryId = parsed.categoryId;
    if (parsed.amount) form.value.amount = parsed.amount;
    if (parsed.title) form.value.title = parsed.title;
  };

  recognition.onerror = () => {
    error.value = 'Ses algılanamadı, lütfen tekrar deneyin.';
    listening.value = false;
  };

  recognition.onend = () => {
    listening.value = false;
  };

  recognition.start();
}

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
  () => props.open,
  (isOpen) => {
    if (isOpen) {
      form.value.transactionDate = props.initialDate || todayStr;
      form.value.type = props.initialType || 2;
    }
  }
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
        <div class="flex items-center gap-2">
          <input ref="receiptInput" type="file" accept="image/*" capture="environment" class="hidden" @change="onReceiptSelected" />
          <button
            type="button"
            :disabled="scanningReceipt"
            @click="receiptInput?.click()"
            class="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-xl bg-sky-50 text-sky-700 hover:bg-sky-100 text-xs font-semibold disabled:opacity-60 transition cursor-pointer"
          >
            <Camera class="w-3.5 h-3.5" />
            {{ scanningReceipt ? `Okunuyor %${ocrProgress}` : 'Fiş Tara' }}
          </button>
          <button
            v-if="speechSupported"
            type="button"
            @click="startVoiceInput"
            :class="listening ? 'bg-rose-600 text-white animate-pulse' : 'bg-emerald-50 text-emerald-700 hover:bg-emerald-100'"
            class="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-xl text-xs font-semibold transition cursor-pointer"
          >
            <MicOff v-if="listening" class="w-3.5 h-3.5" />
            <Mic v-else class="w-3.5 h-3.5" />
            {{ listening ? 'Dinleniyor...' : 'Sesle Ekle' }}
          </button>
          <button @click="$emit('close')" class="p-1.5 rounded-lg text-slate-400 hover:text-slate-700 hover:bg-slate-100">
            <X class="w-5 h-5" />
          </button>
        </div>
      </div>

      <form @submit.prevent="submit" class="p-6 space-y-4">
        <div v-if="voiceTranscript" class="p-2.5 rounded-xl bg-sky-50 border border-sky-200 text-sky-800 text-xs">
          Algılanan ses: <strong>"{{ voiceTranscript }}"</strong>
        </div>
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
