export function formatTRY(value) {
  return new Intl.NumberFormat('tr-TR', {
    style: 'currency',
    currency: 'TRY',
    maximumFractionDigits: 0
  }).format(Number(value || 0));
}

export function formatDateTR(dateStr) {
  if (!dateStr) return '';
  return new Intl.DateTimeFormat('tr-TR', {
    day: '2-digit',
    month: 'short',
    year: 'numeric'
  }).format(new Date(dateStr));
}

export const TYPE_META = {
  Income: { label: 'Gelir', value: 1, badge: 'bg-emerald-50 text-emerald-700 ring-emerald-200', sign: '+', text: 'text-emerald-600' },
  Expense: { label: 'Harcama', value: 2, badge: 'bg-orange-50 text-orange-700 ring-orange-200', sign: '-', text: 'text-orange-600' },
  FixedCost: { label: 'Masraf', value: 3, badge: 'bg-indigo-50 text-indigo-700 ring-indigo-200', sign: '-', text: 'text-indigo-600' },
  Savings: { label: 'Birikim', value: 4, badge: 'bg-sky-50 text-sky-700 ring-sky-200', sign: '↗', text: 'text-sky-600' }
};

export const MONTH_NAMES_TR = [
  'Ocak', 'Şubat', 'Mart', 'Nisan', 'Mayıs', 'Haziran',
  'Temmuz', 'Ağustos', 'Eylül', 'Ekim', 'Kasım', 'Aralık'
];
