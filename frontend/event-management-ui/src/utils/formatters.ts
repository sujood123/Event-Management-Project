export function formatDate(dateIso: string): string {
  if (!dateIso) return '—';
  const d = new Date(dateIso);
  if (Number.isNaN(d.getTime())) return dateIso;
  return d.toLocaleDateString('en-IN', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
  });
}

export function formatDateTime(dateIso: string): string {
  if (!dateIso) return '—';
  const d = new Date(dateIso);
  if (Number.isNaN(d.getTime())) return dateIso;
  return d.toLocaleString('en-IN', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  });
}

export function formatTimeSpan(ts: string): string {
  if (!ts) return '';
  const parts = ts.split(':');
  if (parts.length < 2) return ts;
  const h = Number(parts[0]);
  const m = Number(parts[1]);
  const period = h >= 12 ? 'PM' : 'AM';
  const hour12 = h % 12 || 12;
  return `${hour12}:${String(m).padStart(2, '0')} ${period}`;
}

export function toDateInputValue(dateIso: string): string {
  if (!dateIso) return '';
  return dateIso.slice(0, 10);
}

export function toDateTimeLocalValue(dateIso: string): string {
  if (!dateIso) return '';
  const d = new Date(dateIso);
  if (Number.isNaN(d.getTime())) return '';
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

export function formatPrice(price: number): string {
  if (!price || price <= 0) return 'Free';
  return `₹${price.toLocaleString('en-IN', { maximumFractionDigits: 2 })}`;
}
