<script setup>
import { ref, onMounted } from 'vue';
import { Lightbulb, Newspaper, ExternalLink, RefreshCw, ShieldAlert, TrendingUp } from 'lucide-vue-next';
import { api } from '../utils/api';
import { formatTRY } from '../utils/format';

const data = ref(null);
const loading = ref(true);

async function loadInsights() {
  loading.value = true;
  try {
    data.value = await api.getInsights();
  } finally {
    loading.value = false;
  }
}

onMounted(loadInsights);

const badgeClasses = {
  amber: 'bg-amber-50 text-amber-700 ring-amber-200',
  emerald: 'bg-emerald-50 text-emerald-700 ring-emerald-200',
  sky: 'bg-sky-50 text-sky-700 ring-sky-200'
};
</script>

<template>
  <div v-if="loading" class="py-12 text-center text-sm text-slate-500">
    Ekonomi verileri, canlı kurlar ve haberler analiz ediliyor...
  </div>

  <div v-else-if="data" class="space-y-6">
    <!-- Üst Makro Özet -->
    <div class="bg-gradient-to-r from-indigo-600 to-sky-600 rounded-2xl p-6 text-white shadow-sm space-y-4">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <div class="flex items-center gap-3">
          <div class="p-2.5 rounded-xl bg-white/15">
            <Lightbulb class="w-7 h-7" />
          </div>
          <div>
            <h2 class="text-lg font-bold">Türkiye Ekonomisi & Birikim Önerileri</h2>
            <p class="text-xs text-indigo-100">Güncel TCMB verileri, canlı kurlar, haber akışı ve sizin portföyünüze göre analiz</p>
          </div>
        </div>
        <button @click="loadInsights"
          class="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-xl bg-white/15 hover:bg-white/25 text-xs font-semibold cursor-pointer">
          <RefreshCw class="w-3.5 h-3.5" /> Yenile
        </button>
      </div>

      <div class="grid grid-cols-2 sm:grid-cols-4 gap-3 pt-2 border-t border-white/20 text-xs">
        <div class="bg-white/10 rounded-xl p-3">
          <span class="text-indigo-100 block text-[11px]">TCMB Politika Faizi</span>
          <strong class="text-base">{{ data.macro.policyRate }}</strong>
        </div>
        <div class="bg-white/10 rounded-xl p-3">
          <span class="text-indigo-100 block text-[11px]">Yıl Sonu Enflasyon Bekl.</span>
          <strong class="text-base">{{ data.macro.inflationExpectation }}</strong>
        </div>
        <div class="bg-white/10 rounded-xl p-3">
          <span class="text-indigo-100 block text-[11px]">12 Ay Sonrası USD Bekl.</span>
          <strong class="text-base">{{ data.macro.usd12MonthExpectation }}</strong>
        </div>
        <div class="bg-white/10 rounded-xl p-3">
          <span class="text-indigo-100 block text-[11px]">Güncel Dolar / Gram</span>
          <strong class="text-sm">{{ formatTRY(data.macro.currentUsd) }} / {{ formatTRY(data.macro.currentGram) }}</strong>
        </div>
      </div>
    </div>

    <!-- Kişisel Portföy Notları -->
    <div class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs space-y-2.5">
      <h3 class="text-sm font-bold text-slate-900 flex items-center gap-2">
        <TrendingUp class="w-4 h-4 text-emerald-600" /> Sizin Portföyünüze Özel Değerlendirme
      </h3>
      <ul class="space-y-1.5">
        <li v-for="(tip, i) in data.personalTips" :key="i" class="text-xs text-slate-700 flex items-start gap-2">
          <span class="w-1.5 h-1.5 rounded-full bg-emerald-500 mt-1.5 shrink-0"></span>
          <span>{{ tip }}</span>
        </li>
      </ul>
    </div>

    <!-- Önerilen Döviz / Altın / TL Dağılımı -->
    <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
      <div v-for="rec in data.recommendations" :key="rec.asset"
        class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs flex flex-col justify-between space-y-3">
        <div class="space-y-2">
          <div class="flex items-center justify-between gap-2">
            <span :class="badgeClasses[rec.badgeColor]" class="px-2.5 py-0.5 rounded-md text-[11px] font-semibold ring-1 ring-inset">
              {{ rec.priority }}
            </span>
            <span class="text-xs font-bold text-slate-500">Öneri: %{{ rec.suggestedShare }}</span>
          </div>
          <h4 class="text-base font-bold text-slate-900">{{ rec.asset }}</h4>
          <p class="text-xs text-slate-600 leading-relaxed">{{ rec.reason }}</p>
        </div>

        <div class="pt-3 border-t border-slate-100 space-y-1">
          <div class="flex justify-between text-[11px] text-slate-500">
            <span>Sizin Mevcut Payınız: <strong>%{{ rec.currentShare }}</strong></span>
            <span>Önerilen: <strong>%{{ rec.suggestedShare }}</strong></span>
          </div>
          <div class="w-full h-2 bg-slate-100 rounded-full overflow-hidden">
            <div class="h-full bg-indigo-500 rounded-full" :style="{ width: `${Math.min(100, rec.currentShare)}%` }"></div>
          </div>
        </div>
      </div>
    </div>

    <!-- Canlı Ekonomi Haberleri ve X Gündemi -->
    <div class="grid grid-cols-1 lg:grid-cols-3 gap-4">
      <div class="lg:col-span-2 bg-white rounded-2xl p-5 border border-slate-100 shadow-xs space-y-3">
        <h3 class="text-sm font-bold text-slate-900 flex items-center gap-2">
          <Newspaper class="w-4 h-4 text-sky-600" /> Güncel Türkiye Ekonomi Haberleri (Canlı Akış)
        </h3>
        <div v-if="data.news.length === 0" class="text-xs text-slate-400 py-6 text-center">
          Haber akışı şu an alınamadı.
        </div>
        <div v-else class="divide-y divide-slate-100">
          <a v-for="(n, idx) in data.news" :key="idx" :href="n.link" target="_blank" rel="noopener noreferrer"
            class="py-2.5 flex items-start justify-between gap-3 hover:bg-slate-50/70 rounded-lg px-2 transition group">
            <div class="min-w-0">
              <p class="text-xs font-semibold text-slate-800 group-hover:text-sky-600 line-clamp-2">{{ n.title }}</p>
              <p class="text-[11px] text-slate-400 mt-0.5">{{ n.source }}</p>
            </div>
            <ExternalLink class="w-3.5 h-3.5 text-slate-400 shrink-0 mt-0.5" />
          </a>
        </div>
      </div>

      <div class="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs space-y-3">
        <h3 class="text-sm font-bold text-slate-900">X (Twitter) Piyasa Nabzı</h3>
        <p class="text-xs text-slate-500">X'teki güncel ekonomist ve piyasa yorumlarını tek tıkla canlı takip edin:</p>
        <div class="space-y-2">
          <a v-for="x in data.xTopics" :key="x.tag" :href="x.url" target="_blank" rel="noopener noreferrer"
            class="block p-3 rounded-xl bg-slate-50 border border-slate-100 hover:border-sky-300 transition">
            <div class="flex items-center justify-between">
              <span class="text-xs font-bold text-slate-900">{{ x.tag }}</span>
              <ExternalLink class="w-3.5 h-3.5 text-slate-400" />
            </div>
            <p class="text-[11px] text-slate-500 mt-0.5">{{ x.desc }}</p>
          </a>
        </div>
      </div>
    </div>

    <!-- Yasal Uyarı -->
    <div class="rounded-xl bg-amber-50/80 dark:bg-amber-500/10 border border-amber-200 dark:border-amber-500/30 p-3.5 flex items-start gap-2.5 text-xs text-amber-800 dark:text-amber-300">
      <ShieldAlert class="w-4 h-4 shrink-0 mt-0.5" />
      <span>{{ data.disclaimer }}</span>
    </div>
  </div>
</template>
