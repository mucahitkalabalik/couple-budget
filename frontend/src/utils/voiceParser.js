export function parseTurkishVoiceCommand(transcript, categories = []) {
  const raw = (transcript || '').trim();
  const lower = raw.toLocaleLowerCase('tr-TR');

  // 1. Tutarı yakala (ör: "18.500", "18500", "1.250,50", "850 lira")
  let amount = '';
  const numMatches = raw.match(/(\d{1,3}(?:\.\d{3})+|\d+)(?:,\d{1,2})?/g);
  if (numMatches && numMatches.length > 0) {
    const picked = numMatches[0].replace(/\./g, '').replace(',', '.');
    const parsed = Number(picked);
    if (!Number.isNaN(parsed) && parsed > 0) amount = parsed;
  }

  // 2. İşlem türünü tahmin et
  let type = 2; // Varsayılan: Harcama
  if (/(maaş|prim|ek gelir|kira geliri|gelir|kazandım|yattı)/.test(lower)) {
    type = 1; // Gelir
  } else if (/(kira|aidat|elektrik|doğalgaz|su faturası|fatura|internet|telefon|abonelik|taksit)/.test(lower)) {
    type = 3; // Sabit Masraf
  } else if (/(birikim|altın|çeyrek|gram|dolar|euro|fon|vadeli)/.test(lower)) {
    type = 4; // Birikim
  }

  // 3. Kategori eşleştir
  const typeCats = categories.filter((c) => c.typeId === type);
  let matchedCat = typeCats[0] || categories[0] || null;

  const keywordRules = [
    { keys: ['market', 'migros', 'bim', 'a101', 'şok', 'carrefour', 'bakkal', 'manav', 'kasap'], catMatch: 'Market' },
    { keys: ['yemek', 'restoran', 'kahve', 'cafe', 'kafe', 'döner', 'pizza', 'burger', 'lokanta'], catMatch: 'Yeme' },
    { keys: ['yakıt', 'akaryakıt', 'benzin', 'mazot', 'otobüs', 'metro', 'taksi', 'uber', 'ulaşım'], catMatch: 'Ulaşım' },
    { keys: ['giyim', 'kıyafet', 'ayakkabı', 'mont', 'tişört', 'pantolon', 'kuaför'], catMatch: 'Giyim' },
    { keys: ['eczane', 'ilaç', 'doktor', 'hastane', 'sağlık'], catMatch: 'Sağlık' },
    { keys: ['sinema', 'konser', 'tatil', 'eğlence', 'oyun'], catMatch: 'Sosyal' },
    { keys: ['kira', 'aidat'], catMatch: 'Kira' },
    { keys: ['elektrik', 'su', 'doğalgaz'], catMatch: 'Elektrik' },
    { keys: ['internet', 'telefon', 'turkcell', 'vodafone', 'türk telekom'], catMatch: 'İnternet' },
    { keys: ['maaş'], catMatch: 'Maaş' },
    { keys: ['altın', 'döviz', 'dolar', 'euro', 'çeyrek', 'gram'], catMatch: 'Altın' }
  ];

  for (const rule of keywordRules) {
    if (rule.keys.some((k) => lower.includes(k))) {
      const found = typeCats.find((c) => c.name.toLocaleLowerCase('tr-TR').includes(rule.catMatch.toLocaleLowerCase('tr-TR')));
      if (found) {
        matchedCat = found;
        break;
      }
    }
  }

  // 4. Temiz başlık üret
  let title = raw
    .replace(/(\d{1,3}(?:\.\d{3})+|\d+)(?:,\d{1,2})?/g, '')
    .replace(/\b(lira|tl|türk lirası|harcadım|ödedim|ödendi|aldım|ekledim|bugün|dün)\b/gi, '')
    .replace(/\s+/g, ' ')
    .trim();

  if (title.length > 0) {
    title = title.charAt(0).toLocaleUpperCase('tr-TR') + title.slice(1);
  } else if (matchedCat) {
    title = matchedCat.name;
  }

  return {
    type,
    categoryId: matchedCat?.id || null,
    amount,
    title
  };
}
