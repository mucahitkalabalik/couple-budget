async function request(path, options = {}) {
  const res = await fetch(path, {
    credentials: 'include',
    headers: {
      'Content-Type': 'application/json',
      ...(options.headers || {})
    },
    ...options
  });

  if (res.status === 204) return null;

  const text = await res.text();
  const data = text ? JSON.parse(text) : null;

  if (!res.ok) {
    const error = new Error(data?.message || `İstek başarısız (${res.status})`);
    error.status = res.status;
    error.data = data;
    throw error;
  }

  return data;
}

export const api = {
  me: () => request('/api/auth/me'),
  login: (payload) => request('/api/auth/login', { method: 'POST', body: JSON.stringify(payload) }),
  register: (payload) => request('/api/auth/register', { method: 'POST', body: JSON.stringify(payload) }),
  logout: () => request('/api/auth/logout', { method: 'POST' }),
  updateProfile: (payload) => request('/api/auth/profile', { method: 'PUT', body: JSON.stringify(payload) }),
  resetData: () => request('/api/auth/reset-data', { method: 'POST' }),

  getDashboard: (params) => {
    const qs = new URLSearchParams(params).toString();
    return request(`/api/dashboard?${qs}`);
  },
  getAnnual: (year) => request(`/api/dashboard/annual?year=${year}`),

  getTransactions: (params = {}) => {
    const clean = Object.fromEntries(Object.entries(params).filter(([, v]) => v !== '' && v !== null && v !== undefined));
    const qs = new URLSearchParams(clean).toString();
    return request(`/api/transactions${qs ? '?' + qs : ''}`);
  },
  createTransaction: (payload) => request('/api/transactions', { method: 'POST', body: JSON.stringify(payload) }),
  deleteTransaction: (id) => request(`/api/transactions/${id}`, { method: 'DELETE' }),
  importStatement: async (file) => {
    const fd = new FormData();
    fd.append('file', file);
    const res = await fetch('/api/transactions/import', { method: 'POST', body: fd, credentials: 'include' });
    const data = await res.json();
    if (!res.ok) throw new Error(data?.message || 'İçe aktarma başarısız');
    return data;
  },

  getCategories: () => request('/api/categories'),
  createCategory: (payload) => request('/api/categories', { method: 'POST', body: JSON.stringify(payload) }),
  updateCategoryLimit: (id, monthlyLimit) => request(`/api/categories/${id}/limit`, { method: 'PUT', body: JSON.stringify({ monthlyLimit }) }),
  deleteCategory: (id) => request(`/api/categories/${id}`, { method: 'DELETE' }),

  getSavings: () => request('/api/savings'),
  createSavings: (payload) => request('/api/savings', { method: 'POST', body: JSON.stringify(payload) }),
  contributeSavings: (id, payload) => request(`/api/savings/${id}/contribute`, { method: 'POST', body: JSON.stringify(payload) }),
  updateSavingsContribution: (txId, payload) => request(`/api/savings/contributions/${txId}`, { method: 'PUT', body: JSON.stringify(payload) }),
  deleteSavings: (id) => request(`/api/savings/${id}`, { method: 'DELETE' }),

  getBills: () => request('/api/bills'),
  createBill: (payload) => request('/api/bills', { method: 'POST', body: JSON.stringify(payload) }),
  payBill: (id, payload) => request(`/api/bills/${id}/pay`, { method: 'POST', body: JSON.stringify(payload) }),
  deleteBill: (id) => request(`/api/bills/${id}`, { method: 'DELETE' }),

  getRates: (refresh = false) => request(`/api/rates?refresh=${refresh}`),
  getRateAlerts: () => request('/api/rates/alerts'),
  createRateAlert: (payload) => request('/api/rates/alerts', { method: 'POST', body: JSON.stringify(payload) }),
  deleteRateAlert: (id) => request(`/api/rates/alerts/${id}`, { method: 'DELETE' }),
  getInsights: () => request('/api/insights'),

  getShopping: () => request('/api/shopping'),
  createShopping: (payload) => request('/api/shopping', { method: 'POST', body: JSON.stringify(payload) }),
  purchaseShopping: (id, payload) => request(`/api/shopping/${id}/purchase`, { method: 'POST', body: JSON.stringify(payload) }),
  deleteShopping: (id) => request(`/api/shopping/${id}`, { method: 'DELETE' }),

  getQuickTemplates: () => request('/api/quicktemplates'),
  createQuickTemplate: (payload) => request('/api/quicktemplates', { method: 'POST', body: JSON.stringify(payload) }),
  useQuickTemplate: (id) => request(`/api/quicktemplates/${id}/use`, { method: 'POST' }),
  deleteQuickTemplate: (id) => request(`/api/quicktemplates/${id}`, { method: 'DELETE' }),

  getAssistantStatus: () => request('/api/assistant/status'),
  assistantChat: (payload) => request('/api/assistant/chat', { method: 'POST', body: JSON.stringify(payload) }),
  assistantMonthlyReview: (year, month) => request(`/api/assistant/monthly-review?year=${year}&month=${month}`),
  parseReceiptGemini: async (file) => {
    const fd = new FormData();
    fd.append('file', file);
    const res = await fetch('/api/assistant/parse-receipt', { method: 'POST', body: fd, credentials: 'include' });
    const data = await res.json();
    if (!res.ok) {
      const err = new Error(data?.message || 'Fiş okunamadı');
      err.status = res.status;
      throw err;
    }
    return data;
  },
  parseStatementGemini: async (file) => {
    const fd = new FormData();
    fd.append('file', file);
    const res = await fetch('/api/assistant/parse-statement', { method: 'POST', body: fd, credentials: 'include' });
    const data = await res.json();
    if (!res.ok) throw new Error(data?.message || 'Ekstre okunamadı');
    return data;
  },
  importParsedStatement: (items) => request('/api/assistant/import-parsed', { method: 'POST', body: JSON.stringify(items) })
};
