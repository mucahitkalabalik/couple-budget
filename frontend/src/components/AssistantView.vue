<script setup>
import { ref, onMounted } from 'vue';
import { Bot, Send, Sparkles, FileText, AlertCircle } from 'lucide-vue-next';
import { api } from '../utils/api';
import { MONTH_NAMES_TR } from '../utils/format';

const props = defineProps({
  year: { type: Number, required: true },
  month: { type: Number, required: true }
});

const configured = ref(true);
const checking = ref(true);

const messages = ref([
  {
    role: 'model',
    text: 'Merhaba! Ben EvBütçesi finans asistanınız. Gelir, harcama, sabit masraf ve birikim verilerinize bakarak sorularınızı yanıtlayabilirim.'
  }
]);
const input = ref('');
const sending = ref(false);
const chatError = ref('');

const reviewLoading = ref(false);
const monthlyReview = ref('');
const reviewError = ref('');

const quickQuestions = [
  'Bu ay en çok neye harcadık?',
  'Geçen aya göre market harcamamız arttı mı?',
  'Birikim hedeflerimize ne kadar kaldı?',
  'Ortak giderlerde kim ne kadar ödedi?'
];

onMounted(async () => {
  try {
    const st = await api.getAssistantStatus();
    configured.value = Boolean(st?.configured);
  } catch {
    configured.value = false;
  } finally {
    checking.value = false;
  }
});

async function sendMessage(textOverride) {
  const text = (textOverride ?? input.value).trim();
  if (!text || sending.value) return;

  chatError.value = '';
  if (!textOverride) input.value = '';

  const historyPayload = messages.value.slice(-8).map((m) => ({ role: m.role, text: m.text }));
  messages.value.push({ role: 'user', text });
  sending.value = true;

  try {
    const res = await api.assistantChat({
      message: text,
      year: props.year,
      month: props.month,
      history: historyPayload
    });
    messages.value.push({ role: 'model', text: res.reply });
  } catch (err) {
    chatError.value = err.message;
  } finally {
    sending.value = false;
  }
}

async function generateReview() {
  if (reviewLoading.value) return;
  reviewLoading.value = true;
  reviewError.value = '';
  try {
    const res = await api.assistantMonthlyReview(props.year, props.month);
    monthlyReview.value = res.summary;
  } catch (err) {
    reviewError.value = err.message;
  } finally {
    reviewLoading.value = false;
  }
}
</script>

<template>
  <div class="space-y-6">
    <!-- Üst Bilgi -->
    <div class="bg-gradient-to-r from-emerald-600 to-teal-600 rounded-2xl p-6 text-white shadow-sm flex flex-wrap items-center justify-between gap-4">
      <div class="flex items-center gap-4">
        <div class="p-3 rounded-2xl bg-white/15">
          <Bot class="w-7 h-7" />
        </div>
        <div>
          <h2 class="text-lg font-bold">Gemini Finans Asistanı</h2>
          <p class="text-xs text-emerald-100">
            Kendi verilerinize bakarak harcama analizi, ay sonu yorumu ve akıllı fiş okuma sunar.
          </p>
        </div>
      </div>
    </div>

    <div v-if="!checking && !configured"
      class="bg-amber-50 dark:bg-amber-500/10 border border-amber-200 dark:border-amber-500/30 rounded-2xl p-4 flex items-start gap-3 text-xs text-amber-900 dark:text-amber-200">
      <AlertCircle class="w-5 h-5 text-amber-600 shrink-0 mt-0.5" />
      <div class="space-y-1">
        <p class="font-bold">Sunucuda Gemini API Anahtarı Tanımlı Değil</p>
        <p>
          Asistan sohbeti, ay sonu yorumu ve Gemini fiş okuma için sunucudaki
          <code>appsettings.Production.json</code> (veya lokalde <code>appsettings.json</code>) içine
          <code>"Gemini": { "ApiKey": "AIza..." }</code> eklemeniz yeterlidir.
        </p>
      </div>
    </div>

    <div class="grid grid-cols-1 lg:grid-cols-3 gap-6">
      <!-- Sohbet Alanı -->
      <div class="lg:col-span-2 bg-white rounded-2xl border border-slate-100 shadow-xs flex flex-col h-[520px] overflow-hidden">
        <div class="px-5 py-3.5 border-b border-slate-100 flex items-center justify-between">
          <span class="text-sm font-bold text-slate-900 flex items-center gap-2">
            <Sparkles class="w-4 h-4 text-emerald-600" /> Finans Asistanı ile Sohbet
          </span>
          <span class="text-[11px] text-slate-400">{{ MONTH_NAMES_TR[month - 1] }} {{ year }} verileri dahil</span>
        </div>

        <div class="flex-1 overflow-y-auto p-4 space-y-3">
          <div
            v-for="(m, idx) in messages"
            :key="idx"
            :class="m.role === 'user' ? 'justify-end' : 'justify-start'"
            class="flex"
          >
            <div
              :class="m.role === 'user'
                ? 'bg-emerald-600 text-white rounded-2xl rounded-br-sm'
                : 'bg-slate-100 dark:bg-slate-800 text-slate-800 dark:text-slate-100 rounded-2xl rounded-bl-sm'"
              class="max-w-[85%] px-4 py-2.5 text-xs sm:text-sm whitespace-pre-line leading-relaxed"
            >
              {{ m.text }}
            </div>
          </div>
          <div v-if="sending" class="flex justify-start">
            <div class="bg-slate-100 dark:bg-slate-800 text-slate-500 px-4 py-2.5 rounded-2xl text-xs">
              Verilerinize bakılıyor...
            </div>
          </div>
          <div v-if="chatError" class="p-2.5 rounded-xl bg-rose-50 text-rose-700 text-xs">{{ chatError }}</div>
        </div>

        <div class="px-4 py-2 border-t border-slate-100 flex flex-wrap gap-1.5">
          <button
            v-for="q in quickQuestions"
            :key="q"
            :disabled="sending"
            @click="sendMessage(q)"
            class="px-2.5 py-1 rounded-lg bg-slate-100 hover:bg-emerald-50 text-slate-700 hover:text-emerald-700 text-[11px] font-medium cursor-pointer transition"
          >
            {{ q }}
          </button>
        </div>

        <form @submit.prevent="sendMessage()" class="p-3 border-t border-slate-100 flex gap-2">
          <input
            v-model="input"
            type="text"
            placeholder="Sorunuzu yazın... (Örn: Bu ay en çok neye harcadık?)"
            class="flex-1 px-3.5 py-2 rounded-xl border border-slate-200 text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500/30"
          />
          <button :disabled="sending || !input.trim()" type="submit"
            class="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-semibold disabled:opacity-50 cursor-pointer">
            <Send class="w-4 h-4" /> Gönder
          </button>
        </form>
      </div>

      <!-- Ay Sonu Yorumu -->
      <div class="bg-white rounded-2xl border border-slate-100 shadow-xs p-5 flex flex-col justify-between space-y-4">
        <div class="space-y-3">
          <div class="flex items-center gap-2">
            <FileText class="w-4 h-4 text-indigo-600" />
            <h3 class="text-sm font-bold text-slate-900">
              {{ MONTH_NAMES_TR[month - 1] }} {{ year }} · Ay Sonu Yorumu
            </h3>
          </div>
          <p class="text-xs text-slate-500">
            Seçili ayın gelir-gider özetini ve size özel 2-3 somut tasarruf önerisini tek tıkla oluşturun.
          </p>

          <div v-if="reviewError" class="p-3 rounded-xl bg-rose-50 text-rose-700 text-xs">{{ reviewError }}</div>

          <div v-if="monthlyReview" class="p-4 rounded-xl bg-slate-50 border border-slate-100 text-xs text-slate-800 whitespace-pre-line leading-relaxed max-h-80 overflow-y-auto">
            {{ monthlyReview }}
          </div>
          <div v-else class="p-6 rounded-xl bg-slate-50 border border-dashed border-slate-200 text-center text-xs text-slate-400">
            Henüz yorum oluşturulmadı.
          </div>
        </div>

        <button :disabled="reviewLoading" @click="generateReview"
          class="w-full py-2.5 rounded-xl bg-indigo-600 hover:bg-indigo-700 text-white text-xs font-semibold disabled:opacity-60 cursor-pointer transition">
          {{ reviewLoading ? 'Analiz Ediliyor...' : 'Ay Sonu Yorumu Oluştur' }}
        </button>
      </div>
    </div>
  </div>
</template>
