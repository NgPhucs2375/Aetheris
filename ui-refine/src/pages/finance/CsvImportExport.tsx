import dayjs from 'dayjs'
import {
  api,
  downloadCsv,
  TransactionType,
  type TransactionDto,
  type TransactionTypeValue,
} from '../../api'

export interface CsvImportResult {
  imported: number
  failed: number
  total: number
}

function neutralizeFormula(value: string): string {
  return /^[=+\-@\t\r]/.test(value) ? `'${value}` : value
}

function escapeCsvCell(value: string): string {
  const safe = neutralizeFormula(value)
  return `"${safe.replace(/"/g, '""')}"`
}

function sanitizeCsvCell(value: string): string {
  const cleaned = value.replace(/[;,]/g, ' ').replace(/\s+/g, ' ').trim()
  return neutralizeFormula(cleaned)
}

function parseCsvLine(line: string): string[] {
  const cells: string[] = []
  let current = ''
  let inQuotes = false
  for (let index = 0; index < line.length; index++) {
    const character = line[index]
    if (inQuotes) {
      if (character === '"') {
        if (line[index + 1] === '"') {
          current += '"'
          index++
        } else {
          inQuotes = false
        }
      } else {
        current += character
      }
    } else if (character === '"') {
      inQuotes = true
    } else if (character === ',') {
      cells.push(current)
      current = ''
    } else {
      current += character
    }
  }
  cells.push(current)
  return cells
}

function mapType(value: string): TransactionTypeValue | undefined {
  const normalized = value.trim().toLowerCase()
  if (normalized === 'thu' || normalized === 'income' || normalized === 'thu nhập') {
    return TransactionType.Income
  }
  if (normalized === 'chi' || normalized === 'expense' || normalized === 'chi tiêu') {
    return TransactionType.Expense
  }
  return undefined
}

function parseCsvDate(value: string): dayjs.Dayjs | null {
  const trimmed = value.trim()
  const dayMonthYear = trimmed.match(/^(\d{1,2})[/-](\d{1,2})[/-](\d{4})$/)
  if (dayMonthYear) {
    const date = dayjs(
      `${dayMonthYear[3]}-${dayMonthYear[2].padStart(2, '0')}-${dayMonthYear[1].padStart(2, '0')}`,
    )
    return date.isValid() ? date : null
  }
  const parsed = dayjs(trimmed)
  return parsed.isValid() ? parsed : null
}

export function exportTransactionsCsv(transactions: TransactionDto[]): void {
  const header = 'Ngày,Ghi chú,Số tiền,Loại,Danh mục,Ví'
  const rows = transactions.map((transaction) => {
    const date = dayjs(transaction.transactionDate).format('DD/MM/YYYY')
    const note = escapeCsvCell(transaction.note ?? '')
    const amount = String(transaction.amount)
    const type = transaction.type === TransactionType.Income ? 'Thu' : 'Chi'
    const category = sanitizeCsvCell(transaction.categoryName)
    const wallet = sanitizeCsvCell(transaction.walletName)
    return [date, note, amount, type, category, wallet].join(',')
  })
  const fileName = `giao-dich-${dayjs().format('MM-YYYY')}.csv`
  downloadCsv([header, ...rows].join('\r\n'), fileName)
}

export async function importTransactionsCsv(file: File): Promise<CsvImportResult> {
  const text = await file.text()
  const lines = text.split(/\r?\n/).filter((line) => line.trim().length > 0)
  if (lines.length === 0) {
    throw new Error('Tệp CSV trống.')
  }

  const headerCells = parseCsvLine(lines[0]).map((cell) => cell.trim().toLowerCase())
  const expectedVietnamese = ['ngày', 'ghi chú', 'số tiền', 'loại', 'danh mục', 'ví']
  const expectedEnglish = ['date', 'note', 'amount', 'type', 'category', 'wallet']
  const headerKey = headerCells.join(',')
  if (headerKey !== expectedVietnamese.join(',') && headerKey !== expectedEnglish.join(',')) {
    throw new Error('Tiêu đề CSV phải là: Ngày,Ghi chú,Số tiền,Loại,Danh mục,Ví.')
  }

  const [categories, wallets] = await Promise.all([api.categories(), api.wallets()])
  const categoryByName = new Map(
    categories.map((category) => [category.name.trim().toLowerCase(), category]),
  )
  const walletByName = new Map(wallets.map((wallet) => [wallet.name.trim().toLowerCase(), wallet]))

  const rows = lines
    .slice(1)
    .map(parseCsvLine)
    .filter((cells) => cells.some((cell) => cell.trim().length > 0))

  let imported = 0
  let failed = 0
  for (const cells of rows) {
    const [dateCell, noteCell, amountCell, typeCell, categoryCell, walletCell] = cells
    const category = categoryByName.get((categoryCell ?? '').trim().toLowerCase())
    const wallet = walletByName.get((walletCell ?? '').trim().toLowerCase())
    const type = mapType(typeCell ?? '')
    const amount = Number(String(amountCell ?? '').replace(/[^\d]/g, ''))
    const parsedDate = parseCsvDate(dateCell ?? '')

    if (
      !category ||
      !wallet ||
      type === undefined ||
      !Number.isFinite(amount) ||
      amount <= 0 ||
      !parsedDate
    ) {
      failed++
      continue
    }
    if (category.type !== type) {
      failed++
      continue
    }

    try {
      await api.createTransaction({
        walletId: wallet.id,
        categoryId: category.id,
        amount,
        type,
        transactionDate: parsedDate.toISOString(),
        note: (noteCell ?? '').trim() || undefined,
      })
      imported++
    } catch {
      failed++
    }
  }

  return { imported, failed, total: rows.length }
}
