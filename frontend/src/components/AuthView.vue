<script setup>
import { ref, onMounted } from 'vue';
import { Wallet, Users, LogIn, UserPlus, Smartphone } from 'lucide-vue-next';
import QRCode from 'qrcode';
import { api } from '../utils/api';

const emit = defineEmits(['authenticated']);

const mode = ref('login');
const loading = ref(false);
const error = ref('');
const qrDataUrl = ref('');
const appUrl = ref('');

onMounted(async () => {
  appUrl.value = window.location.origin;
  try {
    qrDataUrl.value = await QRCode.toDataURL(appUrl.value, {
      width: 140,
      margin: 1,
      color: { dark: '#0f172a', light: '#ffffff' }
    });
  } catch {
    qrDataUrl.value = '';
  }
});

const loginForm = ref({
  email: localStorage.getItem('evbutcesi_remembered_email') || '',
  password: '',
  rememberMe: true
});
const regForm = ref({
  displayName: '',
  email: '',
  password: '',
  householdName: 'Bizim Ev Bütçesi',
  inviteCode: '',
  avatarColor: '#0ea5e9'
});

async function handleLogin() {
  error.value = '';
  loading.value = true;
  try {
    if (loginForm.value.rememberMe) {
      localStorage.setItem('evbutcesi_remembered_email', loginForm.value.email);
    } else {
      localStorage.removeItem('evbutcesi_remembered_email');
    }
    const data = await api.login(loginForm.value);
    emit('authenticated', data);
  } catch (err) {
    error.value = err.message;
  } finally {
    loading.value = false;
  }
}

async function quickLogin(email) {
  loginForm.value.email = email;
  loginForm.value.password = 'EvButcesi123!';
  await handleLogin();
}

async function handleRegister() {
  error.value = '';
  loading.value = true;
  try {
    const data = await api.register(regForm.value);
    emit('authenticated', data);
  } catch (err) {
    error.value = err.message;
  } finally {
    loading.value = false;
  }
}
</script>

<template>
  <div class="min-h-screen bg-gradient-to-br from-slate-50 via-sky-50/40 to-emerald-50/40 flex items-center justify-center p-4">
    <div class="w-full max-w-md bg-white rounded-2xl shadow-xl shadow-slate-200/60 border border-slate-100 p-6 sm:p-8">
      <div class="flex items-center gap-3 mb-6">
        <div class="w-11 h-11 rounded-xl bg-emerald-600 text-white flex items-center justify-center shadow-sm">
          <Wallet class="w-6 h-6" />
        </div>
        <div>
          <h1 class="text-xl font-bold text-slate-900">EvBütçesi</h1>
          <p class="text-xs text-slate-500">Kişisel & Eşinizle Ortak Gelir-Gider Takibi</p>
        </div>
      </div>

      <div class="grid grid-cols-2 gap-1 p-1 bg-slate-100 rounded-xl mb-6">
        <button
          @click="mode = 'login'; error = ''"
          :class="mode === 'login' ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-600 hover:text-slate-900'"
          class="py-2 text-sm font-medium rounded-lg transition flex items-center justify-center gap-1.5"
        >
          <LogIn class="w-4 h-4" /> Giriş Yap
        </button>
        <button
          @click="mode = 'register'; error = ''"
          :class="mode === 'register' ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-600 hover:text-slate-900'"
          class="py-2 text-sm font-medium rounded-lg transition flex items-center justify-center gap-1.5"
        >
          <UserPlus class="w-4 h-4" /> Kayıt Ol
        </button>
      </div>

      <div v-if="error" class="mb-4 p-3 rounded-xl bg-rose-50 border border-rose-200 text-rose-700 text-sm">
        {{ error }}
      </div>

      <form v-if="mode === 'login'" @submit.prevent="handleLogin" class="space-y-4">
        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">E-posta</label>
          <input v-model="loginForm.email" type="email" required placeholder="ornek@mail.com"
            class="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500/30 focus:border-emerald-500" />
        </div>
        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">Şifre</label>
          <input v-model="loginForm.password" type="password" required placeholder="••••••"
            class="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500/30 focus:border-emerald-500" />
        </div>
        <label class="flex items-center gap-2 text-xs text-slate-600 cursor-pointer select-none">
          <input v-model="loginForm.rememberMe" type="checkbox"
            class="w-4 h-4 rounded border-slate-300 text-emerald-600 focus:ring-emerald-500" />
          <span>Beni Hatırla (30 gün oturum açık kalsın)</span>
        </label>
        <button :disabled="loading" type="submit"
          class="w-full py-2.5 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white font-medium text-sm transition disabled:opacity-60 cursor-pointer">
          {{ loading ? 'Giriş yapılıyor...' : 'Giriş Yap' }}
        </button>

        <div class="pt-4 border-t border-slate-100">
          <p class="text-xs text-slate-500 mb-2 flex items-center gap-1.5">
            <Users class="w-3.5 h-3.5" /> Hazır Demo Hesaplarla Hızlı Giriş:
          </p>
          <div class="grid grid-cols-2 gap-2">
            <button type="button" @click="quickLogin('ben@evbutcesi.local')"
              class="px-3 py-2 rounded-xl border border-sky-200 bg-sky-50/70 hover:bg-sky-100 text-sky-800 text-xs font-medium transition cursor-pointer">
              Ben (Demo)
            </button>
            <button type="button" @click="quickLogin('esim@evbutcesi.local')"
              class="px-3 py-2 rounded-xl border border-pink-200 bg-pink-50/70 hover:bg-pink-100 text-pink-800 text-xs font-medium transition cursor-pointer">
              Eşim (Demo)
            </button>
          </div>
        </div>
      </form>

      <form v-else @submit.prevent="handleRegister" class="space-y-3.5">
        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">Adınız (Örn: Ahmet, Zeynep)</label>
          <input v-model="regForm.displayName" type="text" required
            class="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500/30 focus:border-emerald-500" />
        </div>
        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">E-posta</label>
          <input v-model="regForm.email" type="email" required
            class="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500/30 focus:border-emerald-500" />
        </div>
        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">Şifre (En az 6 karakter, rakam içermeli)</label>
          <input v-model="regForm.password" type="password" required minlength="6"
            class="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500/30 focus:border-emerald-500" />
        </div>
        <div>
          <label class="block text-xs font-medium text-slate-600 mb-1">Eşinizin Davet Kodu (Varsa)</label>
          <input v-model="regForm.inviteCode" type="text" placeholder="Örn: EVIMIZ2026 (Yoksa boş bırakın)"
            class="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500/30 focus:border-emerald-500" />
        </div>
        <div v-if="!regForm.inviteCode">
          <label class="block text-xs font-medium text-slate-600 mb-1">Hane / Bütçe Adı</label>
          <input v-model="regForm.householdName" type="text"
            class="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500/30 focus:border-emerald-500" />
        </div>
        <button :disabled="loading" type="submit"
          class="w-full py-2.5 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white font-medium text-sm transition disabled:opacity-60 cursor-pointer">
          {{ loading ? 'Hesap oluşturuluyor...' : 'Hesap Oluştur' }}
        </button>
      </form>

      <div v-if="qrDataUrl" class="mt-6 pt-5 border-t border-slate-100 flex items-center gap-4">
        <img :src="qrDataUrl" alt="Mobil Giriş QR Kodu" class="w-24 h-24 rounded-xl border border-slate-200 p-1 bg-white shrink-0" />
        <div class="text-xs text-slate-500 space-y-1">
          <p class="font-semibold text-slate-800 flex items-center gap-1.5">
            <Smartphone class="w-4 h-4 text-emerald-600" /> Telefondan Hızlı Aç
          </p>
          <p>Telefon kamerasıyla QR kodu okutarak uygulamayı mobil cihazınızda hemen açabilirsiniz.</p>
          <p class="font-mono text-[11px] text-slate-400 break-all">{{ appUrl }}</p>
        </div>
      </div>
    </div>
  </div>
</template>
