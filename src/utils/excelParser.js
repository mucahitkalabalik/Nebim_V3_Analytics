import * as XLSX from 'xlsx'

// Bilinen çok kelimeli Nebim V3 markaları
const KNOWN_MULTI_WORD_BRANDS = [
  'SILA SELLA',
  'YUNUS EVREN',
  'ECRİN GİYİM',
  'ÖZTÜRK Ç.',
  'GOOD NİGHT',
  'STAR NOTTİ',
  'BİLDEM MODA',
  'MODA TAYT',
  'OUTLET ER',
  'ÇAMAŞIR BAHÇESİ',
  'NİDA COLLECTİON',
  'POLO SPEED',
  'QUICK MEN',
]

function normalizeTr(str) {
  return String(str || '')
    .trim()
    .toLocaleUpperCase('tr-TR')
    .replace(/\s+/g, ' ')
}

function toNumOrNull(val) {
  if (val === null || val === undefined || val === '') return null
  if (typeof val === 'number') return Number.isFinite(val) ? val : null
  const cleaned = String(val)
    .trim()
    .replace(/\s/g, '')
    .replace(/\.(?=\d{3}(\D|$))/g, '')
    .replace(',', '.')
  if (cleaned === '') return null
  const n = Number(cleaned)
  return Number.isFinite(n) ? n : null
}

function detectBrand(productName, knownBrandsSet) {
  const upper = normalizeTr(productName)
  for (const multi of KNOWN_MULTI_WORD_BRANDS) {
    if (upper.startsWith(normalizeTr(multi) + ' ') || upper === normalizeTr(multi)) {
      return multi
    }
  }
  for (const kb of knownBrandsSet) {
    if (upper.startsWith(normalizeTr(kb) + ' ')) {
      return kb
    }
  }
  const firstWord = upper.split(' ')[0] || 'DİĞER'
  return firstWord
}

/**
 * Nebim V3 pivot Excel çıktısını (.xlsx / .xls) tarayıcıda parse eder.
 * Desteklenen format: A=Ürün, B=Alış Fiyatı, C=Satış Fiyatı, D=Mağaza1 Satış, E=Mağaza1 Envanter, F=Mağaza2 Satış, G=Mağaza2 Envanter, H=Toplam Satış, I=Toplam Envanter
 */
export async function parseNebimExcel(file, existingBrands = []) {
  const buffer = await file.arrayBuffer()
  const workbook = XLSX.read(buffer, { type: 'array' })
  const sheetName = workbook.SheetNames[0]
  if (!sheetName) {
    throw new Error('Excel dosyasında okunabilir bir sayfa bulunamadı.')
  }
  const sheet = workbook.Sheets[sheetName]
  const matrix = XLSX.utils.sheet_to_json(sheet, { header: 1, defval: null, raw: true })

  // Başlık satırını bul ("Satış Miktarı" veya "Envanter" geçen satır)
  let headerRowIdx = -1
  for (let i = 0; i < Math.min(25, matrix.length); i++) {
    const row = matrix[i] || []
    const text = row.map((c) => normalizeTr(c)).join(' ')
    if (text.includes('SATIŞ') && text.includes('ENVANTER')) {
      headerRowIdx = i
      break
    }
  }

  if (headerRowIdx === -1) {
    // Varsayılan Nebim düzeni: veri genelde 10. satırdan (index 9) başlar
    headerRowIdx = 8
  }

  const storeCodeRow = matrix[headerRowIdx - 2] || []
  const storeNameRow = matrix[headerRowIdx - 1] || []

  const store1Code = String(storeCodeRow[3] ?? '3401').trim()
  const store2Code = String(storeCodeRow[5] ?? '3402').trim()
  const store1Name = String(storeNameRow[3] ?? 'Ümraniye Mağazası').trim()
  const store2Name = String(storeNameRow[5] ?? 'Avcılar Mağazası').trim()

  const knownBrandsSet = new Set([...KNOWN_MULTI_WORD_BRANDS, ...existingBrands])

  // Birinci geçiş: veri satırlarını topla
  const rawEntries = []
  for (let r = headerRowIdx + 1; r < matrix.length; r++) {
    const row = matrix[r]
    if (!row) continue
    const nameCell = row[0]
    const cost = toNumOrNull(row[1])
    const price = toNumOrNull(row[2])

    // Boş A hücresi → Ara toplam veya Genel Toplam satırı (atla)
    if (!nameCell || String(nameCell).trim() === '') continue
    const name = String(nameCell).trim().replace(/\s+/g, ' ')
    const upperName = normalizeTr(name)
    if (upperName.includes('GENEL TOPLAM') || upperName === 'TOPLAM') continue
    // Fiyatları olmayan satırları atla
    if (cost === null && price === null) continue

    const uSales = toNumOrNull(row[3])
    const uInv = toNumOrNull(row[4])
    const aSales = toNumOrNull(row[5])
    const aInv = toNumOrNull(row[6])

    rawEntries.push({
      name,
      cost: cost ?? 0,
      price: price ?? 0,
      uSales,
      uInv,
      aSales,
      aInv,
    })
  }

  if (rawEntries.length === 0) {
    throw new Error(
      'Geçerli ürün satırı bulunamadı. Dosyanın Nebim V3 satış/envanter raporu formatında olduğundan emin olun.'
    )
  }

  // Marka gruplama: eğer ardışık satırlar aynı 2 kelimeyle başlıyorsa veya bilinen listedeyse onu kullan
  const rows = rawEntries.map((entry) => {
    const brand = detectBrand(entry.name, knownBrandsSet)
    return [brand, entry.name, entry.cost, entry.price, entry.uSales, entry.uInv, entry.aSales, entry.aInv]
  })

  return {
    rows,
    meta: {
      fileName: file.name,
      periodDays: guessPeriodDays(file.name),
      source: 'Yüklenen Excel',
      stores: [
        {
          id: 'umraniye',
          code: store1Code || '3401',
          name: store1Name || 'Mağaza 1',
          shortName: store1Name.replace(/mağazası|magazasi/gi, '').trim() || 'Mağaza 1',
          color: '#4F46E5',
        },
        {
          id: 'avcilar',
          code: store2Code || '3402',
          name: store2Name || 'Mağaza 2',
          shortName: store2Name.replace(/mağazası|magazasi/gi, '').trim() || 'Mağaza 2',
          color: '#0D9488',
        },
      ],
    },
  }
}

function guessPeriodDays(fileName) {
  const match = String(fileName).match(/(\d+)\s*g[uü]n/i)
  if (match) {
    const n = Number(match[1])
    if (n > 0 && n <= 365) return n
  }
  return 7
}

export function exportProductsToExcel(products, storeNames, filename = 'nebim-filtrelenmis-rapor.xlsx') {
  const s1 = storeNames[0]?.shortName || 'Ümraniye'
  const s2 = storeNames[1]?.shortName || 'Avcılar'
  const data = products.map((p) => ({
    Marka: p.brand,
    'Ürün Adı': p.name,
    'Alış Fiyatı (₺)': p.cost,
    'Satış Fiyatı (₺)': p.price,
    'Kâr Marjı (%)': Number(p.marginPct.toFixed(1)),
    [`${s1} Satış`]: p.uSalesRaw ?? '',
    [`${s1} Envanter`]: p.uInvRaw ?? '',
    [`${s2} Satış`]: p.aSalesRaw ?? '',
    [`${s2} Envanter`]: p.aInvRaw ?? '',
    'Toplam Satış': p.totalSales,
    'Toplam Envanter': p.totalInv,
    'Tahmini Ciro (₺)': Number(p.totalRevenue.toFixed(2)),
    'Brüt Kâr (₺)': Number(p.totalProfit.toFixed(2)),
    'Sell-Through (%)': Number(p.sellThroughPct.toFixed(1)),
    'Stok Günü': p.daysOfStock === null ? '∞' : p.daysOfStock < 0 ? 'Negatif' : Math.round(p.daysOfStock),
  }))

  const ws = XLSX.utils.json_to_sheet(data)
  const wb = XLSX.utils.book_new()
  XLSX.utils.book_append_sheet(wb, ws, 'Rapor')
  XLSX.writeFile(wb, filename)
}
