<script setup>
import { ref, watch } from 'vue';

const props = defineProps({
  modelValue: { type: [Number, String], default: '' },
  placeholder: { type: String, default: '0' },
  required: { type: Boolean, default: false }
});

const emit = defineEmits(['update:modelValue', 'input', 'change']);

const displayValue = ref('');

function formatTurkishNumber(num) {
  if (num === '' || num === null || num === undefined || Number.isNaN(Number(num))) return '';
  const n = Number(num);
  const parts = String(n).split('.');
  const intFormatted = parts[0].replace(/\B(?=(\d{3})+(?!\d))/g, '.');
  return parts.length > 1 ? `${intFormatted},${parts[1]}` : intFormatted;
}

watch(
  () => props.modelValue,
  (val) => {
    const formatted = formatTurkishNumber(val);
    // Ondalık yazarken sondaki virgülü korumak için sadece değer dışarıdan değiştiğinde güncelle
    const currentParsed = parseDisplay(displayValue.value);
    if (Number(val || 0) !== Number(currentParsed || 0) || (val === '' && displayValue.value !== '')) {
      displayValue.value = formatted;
    }
  },
  { immediate: true }
);

function parseDisplay(str) {
  if (!str) return '';
  const clean = str.replace(/\./g, '').replace(',', '.');
  const num = Number(clean);
  return Number.isNaN(num) ? '' : num;
}

function onInput(e) {
  let raw = e.target.value;
  // Sadece rakam ve virgül bırak
  raw = raw.replace(/[^\d,]/g, '');
  const parts = raw.split(',');
  let intPart = parts[0].replace(/^0+(?=\d)/, '');
  intPart = intPart.replace(/\B(?=(\d{3})+(?!\d))/g, '.');

  if (parts.length > 1) {
    const decPart = parts[1].slice(0, 2);
    displayValue.value = `${intPart},${decPart}`;
  } else {
    displayValue.value = intPart;
  }

  const numeric = parseDisplay(displayValue.value);
  emit('update:modelValue', numeric);
  emit('input', numeric);
}

function onBlur() {
  const numeric = parseDisplay(displayValue.value);
  displayValue.value = formatTurkishNumber(numeric);
  emit('change', numeric);
}
</script>

<template>
  <input
    type="text"
    inputmode="decimal"
    :value="displayValue"
    :placeholder="placeholder"
    :required="required"
    @input="onInput"
    @blur="onBlur"
  />
</template>
