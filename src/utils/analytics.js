// Nebim V3 ürün satırlarını zenginleştirilmiş KPI, marka ve transfer analizine dönüştürür

export function enrichProducts(rows, periodDays = 7) {
  return rows.map((row, index) => {
    const [brand, name, cost, price, uSalesRaw, uInvRaw, aSalesRaw, aInvRaw] = row
    const uHas = uSalesRaw !== null || uInvRaw !== null
    const aHas = aSalesRaw !== null || aInvRaw !== null

    const uSales = uSalesRaw ?? 0
    const uInv = uInvRaw ?? 0
    const aSales = aSalesRaw ?? 0
    const aInv = aInvRaw ?? 0

    const totalSales = uSales + aSales
    const totalInv = uInv + aInv

    const unitProfit = price - cost
    const marginPct = price > 0 ? (unitProfit / price) * 100 : 0
    const markupPct = cost > 0 ? (unitProfit / cost) * 100 : 0

    const uRevenue = uSales * price
    const aRevenue = aSales * price
    const totalRevenue = totalSales * price

    const uProfit = uSales * unitProfit
    const aProfit = aSales * unitProfit
    const totalProfit = totalSales * unitProfit

    const uStockCost = uInv > 0 ? uInv * cost : 0
    const aStockCost = aInv > 0 ? aInv * cost : 0
    const totalStockCost = uStockCost + aStockCost

    const uStockRetail = uInv > 0 ? uInv * price : 0
    const aStockRetail = aInv > 0 ? aInv * price : 0
    const totalStockRetail = uStockRetail + aStockRetail

    // Sell-through = Satış / (Satış + Kalan Pozitif Stok)
    const denom = totalSales + Math.max(0, totalInv)
    const sellThroughPct = denom > 0 ? (totalSales / denom) * 100 : 0

    const uDenom = uSales + Math.max(0, uInv)
    const uSellThroughPct = uDenom > 0 ? (uSales / uDenom) * 100 : 0

    const aDenom = aSales + Math.max(0, aInv)
    const aSellThroughPct = aDenom > 0 ? (aSales / aDenom) * 100 : 0

    // Tahmini stok günü (günlük ortalama satış hızına göre)
    const dailyVelocity = totalSales / periodDays
    const daysOfStock =
      totalInv < 0 ? -1 : dailyVelocity > 0 ? totalInv / dailyVelocity : null

    const uDaily = uSales / periodDays
    const aDaily = aSales / periodDays
    const uDaysOfStock = uInv < 0 ? -1 : uDaily > 0 ? uInv / uDaily : null
    const aDaysOfStock = aInv < 0 ? -1 : aDaily > 0 ? aInv / aDaily : null

    const hasNegativeStock = uInv < 0 || aInv < 0 || totalInv < 0
    const isDeadStock = totalSales === 0 && totalInv > 0
    const isCriticalLow =
      totalSales >= 3 && totalInv > 0 && daysOfStock !== null && daysOfStock <= 21

    // Transfer fırsatı tespiti
    const transfer = computeTransferOpportunity({
      uInv,
      aInv,
      uSales,
      aSales,
      uDaily,
      aDaily,
      uDaysOfStock,
      aDaysOfStock,
      cost,
      price,
    })

    return {
      id: index + 1,
      brand,
      name,
      cost,
      price,
      unitProfit,
      marginPct,
      markupPct,
      uHas,
      aHas,
      uSalesRaw,
      uInvRaw,
      aSalesRaw,
      aInvRaw,
      uSales,
      uInv,
      aSales,
      aInv,
      totalSales,
      totalInv,
      uRevenue,
      aRevenue,
      totalRevenue,
      uProfit,
      aProfit,
      totalProfit,
      uStockCost,
      aStockCost,
      totalStockCost,
      uStockRetail,
      aStockRetail,
      totalStockRetail,
      sellThroughPct,
      uSellThroughPct,
      aSellThroughPct,
      dailyVelocity,
      daysOfStock,
      uDaysOfStock,
      aDaysOfStock,
      hasNegativeStock,
      isDeadStock,
      isCriticalLow,
      transfer,
    }
  })
}

function computeTransferOpportunity({
  uInv,
  aInv,
  uSales,
  aSales,
  uDaily,
  aDaily,
  uDaysOfStock,
  aDaysOfStock,
  cost,
}) {
  // Durum 1: Bir mağazada negatif stok, diğerinde bol pozitif stok
  if (uInv < 0 && aInv >= 20) {
    const coverNeed = Math.abs(uInv) + Math.ceil(uDaily * 7)
    const maxGive = Math.max(0, aInv - Math.max(10, Math.ceil(aDaily * 14)))
    const qty = Math.min(coverNeed, maxGive)
    if (qty >= 5) {
      return {
        from: 'avcilar',
        to: 'umraniye',
        fromLabel: 'Avcılar',
        toLabel: 'Ümraniye',
        qty,
        reason: 'Negatif Stok Dengeleme',
        severity: 'high',
        valueCost: qty * cost,
      }
    }
  }
  if (aInv < 0 && uInv >= 20) {
    const coverNeed = Math.abs(aInv) + Math.ceil(aDaily * 7)
    const maxGive = Math.max(0, uInv - Math.max(10, Math.ceil(uDaily * 14)))
    const qty = Math.min(coverNeed, maxGive)
    if (qty >= 5) {
      return {
        from: 'umraniye',
        to: 'avcilar',
        fromLabel: 'Ümraniye',
        toLabel: 'Avcılar',
        qty,
        reason: 'Negatif Stok Dengeleme',
        severity: 'high',
        valueCost: qty * cost,
      }
    }
  }

  // Durum 2: Bir mağazada satış hızlı & stok düşük (<21 gün), diğerinde stok fazla (>45 gün & >=40 adet)
  if (
    uSales >= 5 &&
    uDaysOfStock !== null &&
    uDaysOfStock >= 0 &&
    uDaysOfStock < 21 &&
    aInv >= 40 &&
    (aDaysOfStock === null || aDaysOfStock > 45)
  ) {
    const targetQty = Math.ceil(uDaily * 28 - uInv)
    const maxGive = Math.floor(aInv * 0.45)
    const qty = Math.min(targetQty, maxGive)
    if (qty >= 10) {
      return {
        from: 'avcilar',
        to: 'umraniye',
        fromLabel: 'Avcılar',
        toLabel: 'Ümraniye',
        qty,
        reason: 'Hızlı Satış Takviyesi',
        severity: 'medium',
        valueCost: qty * cost,
      }
    }
  }

  if (
    aSales >= 5 &&
    aDaysOfStock !== null &&
    aDaysOfStock >= 0 &&
    aDaysOfStock < 21 &&
    uInv >= 40 &&
    (uDaysOfStock === null || uDaysOfStock > 45)
  ) {
    const targetQty = Math.ceil(aDaily * 28 - aInv)
    const maxGive = Math.floor(uInv * 0.45)
    const qty = Math.min(targetQty, maxGive)
    if (qty >= 10) {
      return {
        from: 'umraniye',
        to: 'avcilar',
        fromLabel: 'Ümraniye',
        toLabel: 'Avcılar',
        qty,
        reason: 'Hızlı Satış Takviyesi',
        severity: 'medium',
        valueCost: qty * cost,
      }
    }
  }

  return null
}

export function aggregateBrands(products, periodDays = 7) {
  const map = new Map()
  for (const p of products) {
    if (!map.has(p.brand)) {
      map.set(p.brand, {
        brand: p.brand,
        skuCount: 0,
        activeSkuCount: 0,
        uSales: 0,
        uInv: 0,
        aSales: 0,
        aInv: 0,
        totalSales: 0,
        totalInv: 0,
        uRevenue: 0,
        aRevenue: 0,
        totalRevenue: 0,
        uProfit: 0,
        aProfit: 0,
        totalProfit: 0,
        totalStockCost: 0,
        totalStockRetail: 0,
        negativeSkuCount: 0,
        deadSkuCount: 0,
        transferCount: 0,
        products: [],
      })
    }
    const b = map.get(p.brand)
    b.skuCount += 1
    if (p.totalSales > 0) b.activeSkuCount += 1
    b.uSales += p.uSales
    b.uInv += p.uInv
    b.aSales += p.aSales
    b.aInv += p.aInv
    b.totalSales += p.totalSales
    b.totalInv += p.totalInv
    b.uRevenue += p.uRevenue
    b.aRevenue += p.aRevenue
    b.totalRevenue += p.totalRevenue
    b.uProfit += p.uProfit
    b.aProfit += p.aProfit
    b.totalProfit += p.totalProfit
    b.totalStockCost += p.totalStockCost
    b.totalStockRetail += p.totalStockRetail
    if (p.hasNegativeStock) b.negativeSkuCount += 1
    if (p.isDeadStock) b.deadSkuCount += 1
    if (p.transfer) b.transferCount += 1
    b.products.push(p)
  }

  return Array.from(map.values())
    .map((b) => {
      const marginPct = b.totalRevenue > 0 ? (b.totalProfit / b.totalRevenue) * 100 : 0
      const denom = b.totalSales + Math.max(0, b.totalInv)
      const sellThroughPct = denom > 0 ? (b.totalSales / denom) * 100 : 0
      const dailyVelocity = b.totalSales / periodDays
      const daysOfStock =
        b.totalInv < 0 ? -1 : dailyVelocity > 0 ? b.totalInv / dailyVelocity : null
      const uSharePct = b.totalSales > 0 ? (b.uSales / b.totalSales) * 100 : 0
      return {
        ...b,
        marginPct,
        sellThroughPct,
        dailyVelocity,
        daysOfStock,
        uSharePct,
      }
    })
    .sort((a, b) => b.totalSales - a.totalSales)
}

export function computeSummary(products, periodDays = 7) {
  let uSales = 0
  let uInv = 0
  let aSales = 0
  let aInv = 0
  let uRevenue = 0
  let aRevenue = 0
  let uProfit = 0
  let aProfit = 0
  let uStockCost = 0
  let aStockCost = 0
  let uStockRetail = 0
  let aStockRetail = 0
  let negativeCount = 0
  let uNegativeCount = 0
  let aNegativeCount = 0
  let deadStockCount = 0
  let deadStockCost = 0
  let criticalLowCount = 0
  let transferCount = 0
  let activeSkuCount = 0

  for (const p of products) {
    uSales += p.uSales
    uInv += p.uInv
    aSales += p.aSales
    aInv += p.aInv
    uRevenue += p.uRevenue
    aRevenue += p.aRevenue
    uProfit += p.uProfit
    aProfit += p.aProfit
    uStockCost += p.uStockCost
    aStockCost += p.aStockCost
    uStockRetail += p.uStockRetail
    aStockRetail += p.aStockRetail
    if (p.hasNegativeStock) negativeCount += 1
    if (p.uInv < 0) uNegativeCount += 1
    if (p.aInv < 0) aNegativeCount += 1
    if (p.isDeadStock) {
      deadStockCount += 1
      deadStockCost += p.totalStockCost
    }
    if (p.isCriticalLow) criticalLowCount += 1
    if (p.transfer) transferCount += 1
    if (p.totalSales > 0) activeSkuCount += 1
  }

  const totalSales = uSales + aSales
  const totalInv = uInv + aInv
  const totalRevenue = uRevenue + aRevenue
  const totalProfit = uProfit + aProfit
  const totalStockCost = uStockCost + aStockCost
  const totalStockRetail = uStockRetail + aStockRetail
  const marginPct = totalRevenue > 0 ? (totalProfit / totalRevenue) * 100 : 0
  const sellThroughPct =
    totalSales + Math.max(0, totalInv) > 0
      ? (totalSales / (totalSales + Math.max(0, totalInv))) * 100
      : 0
  const uSellThroughPct =
    uSales + Math.max(0, uInv) > 0 ? (uSales / (uSales + Math.max(0, uInv))) * 100 : 0
  const aSellThroughPct =
    aSales + Math.max(0, aInv) > 0 ? (aSales / (aSales + Math.max(0, aInv))) * 100 : 0

  const dailySales = totalSales / periodDays
  const avgBasketPrice = totalSales > 0 ? totalRevenue / totalSales : 0

  return {
    skuCount: products.length,
    activeSkuCount,
    uSales,
    uInv,
    aSales,
    aInv,
    totalSales,
    totalInv,
    uRevenue,
    aRevenue,
    totalRevenue,
    uProfit,
    aProfit,
    totalProfit,
    uStockCost,
    aStockCost,
    totalStockCost,
    uStockRetail,
    aStockRetail,
    totalStockRetail,
    marginPct,
    sellThroughPct,
    uSellThroughPct,
    aSellThroughPct,
    uSalesSharePct: totalSales > 0 ? (uSales / totalSales) * 100 : 0,
    aSalesSharePct: totalSales > 0 ? (aSales / totalSales) * 100 : 0,
    uInvSharePct: totalInv > 0 ? (uInv / totalInv) * 100 : 0,
    aInvSharePct: totalInv > 0 ? (aInv / totalInv) * 100 : 0,
    uRevSharePct: totalRevenue > 0 ? (uRevenue / totalRevenue) * 100 : 0,
    aRevSharePct: totalRevenue > 0 ? (aRevenue / totalRevenue) * 100 : 0,
    negativeCount,
    uNegativeCount,
    aNegativeCount,
    deadStockCount,
    deadStockCost,
    criticalLowCount,
    transferCount,
    dailySales,
    dailyRevenue: totalRevenue / periodDays,
    avgBasketPrice,
    daysOfStock: dailySales > 0 ? totalInv / dailySales : null,
  }
}
