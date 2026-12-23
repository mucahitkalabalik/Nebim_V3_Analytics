const numFormatter = new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 0 })
const decFormatter = new Intl.NumberFormat('tr-TR', { minimumFractionDigits: 1, maximumFractionDigits: 1 })
const currencyFormatter = new Intl.NumberFormat('tr-TR', {
  style: 'currency',
  currency: 'TRY',
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
})
const currencyCompactFormatter = new Intl.NumberFormat('tr-TR', {
  style: 'currency',
  currency: 'TRY',
  maximumFractionDigits: 0,
})

export function fmtNum(value) {
  if (value === null || value === undefined || Number.isNaN(Number(value))) return '—'
  return numFormatter.format(Math.round(Number(value)))
}

export function fmtDec(value) {
  if (value === null || value === undefined || Number.isNaN(Number(value))) return '—'
  return decFormatter.format(Number(value))
}

export function fmtCurrency(value) {
  if (value === null || value === undefined || Number.isNaN(Number(value))) return '—'
  return currencyFormatter.format(Number(value))
}

export function fmtCurrencyInt(value) {
  if (value === null || value === undefined || Number.isNaN(Number(value))) return '—'
  return currencyCompactFormatter.format(Math.round(Number(value)))
}

export function fmtShortCurrency(value) {
  const n = Number(value) || 0
  const abs = Math.abs(n)
  if (abs >= 1_000_000) return `₺${decFormatter.format(n / 1_000_000)}M`
  if (abs >= 1_000) return `₺${numFormatter.format(Math.round(n / 1_000))}B`
  return currencyCompactFormatter.format(n)
}

export function fmtPct(value) {
  if (value === null || value === undefined || !Number.isFinite(Number(value))) return '—'
  return `%${decFormatter.format(Number(value))}`
}

export function fmtDays(value) {
  if (value === null || value === undefined || !Number.isFinite(Number(value))) return '∞'
  if (value < 0) return 'Negatif'
  if (value > 999) return '999+ g'
  return `${Math.round(value)} g`
}
