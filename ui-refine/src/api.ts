import { invoke } from './providers/photinoBridge'

export const TransactionType = { Income: 1, Expense: 2 } as const
export type TransactionTypeValue = 1 | 2

export const TaskPriorityColor: Record<number, string> = {
  1: 'default',
  2: 'blue',
  3: 'orange',
  4: 'red',
}

export const TaskPriorityLabel: Record<number, string> = {
  1: 'Thấp',
  2: 'Trung bình',
  3: 'Cao',
  4: 'Khẩn cấp',
}

export const TaskStatusLabel: Record<number, string> = {
  1: 'Backlog',
  2: 'Đã xếp lịch',
  3: 'Đang làm',
  4: 'Hoàn thành',
  5: 'Quá hạn',
  6: 'Đã hủy',
}

export const TaskStatusColor: Record<number, string> = {
  1: 'default',
  2: 'blue',
  3: 'gold',
  4: 'green',
  5: 'red',
  6: 'default',
}

export const DocumentStatusLabel: Record<number, string> = {
  1: 'Nháp',
  2: 'Đã mã hóa',
  3: 'Lưu trữ',
  4: 'Đã xóa',
}

export const DocumentStatusColor: Record<number, string> = {
  1: 'gold',
  2: 'green',
  3: 'default',
  4: 'red',
}

export interface WalletDto {
  id: string
  name: string
  balance: number
  currency: string
  isArchived: boolean
}

export interface CategoryDto {
  id: string
  name: string
  type: TransactionTypeValue
  monthlyLimit: number | null
  colorHex: string | null
}

export interface TransactionDto {
  id: string
  walletId: string
  categoryId: string
  amount: number
  type: TransactionTypeValue
  transactionDate: string
  note: string | null
  walletName: string
  categoryName: string
  categoryColorHex: string | null
  attachmentDocId: string | null
  documentTitle: string | null
  isRecurring: boolean
  recurrenceUnit: string | null
  recurrenceInterval: number | null
  nextDueDate: string | null
  isAdjustment: boolean
}

export interface CreateTransactionResult {
  id: string
  walletBalance: number
  budgetStatus: number | null
}

export interface BudgetAlertDto {
  categoryId: string
  name: string
  limit: number
  spent: number
  status: number
}

export interface DashboardSummaryDto {
  monthIncome: number
  monthExpense: number
  walletTotal: number
  walletTotalVnd: number
  vaultCount: number
  activeTaskCount: number
  budgetAlerts: BudgetAlertDto[]
}

export interface VaultDocumentDto {
  id: string
  title: string
  originalFileName: string
  originalSizeBytes: number
  encryptedSizeBytes: number
  tags: string | null
  status: number
  createdAt: string
  folder: string | null
  contentType: string | null
  version: number
}

export interface VaultSearchResultDto {
  id: string
  title: string
  folder: string | null
  tags: string | null
  status: number
  snippet: string | null
}

export interface VaultPreviewDto {
  contentType: string
  base64: string
  fileName: string
}

export interface VaultUnlockResult {
  setup: boolean
  ok: boolean
}

export interface VaultIntegrityDto {
  id: string
  title: string
  ok: boolean
  message: string | null
}

export interface GoalDto {
  id: string
  name: string
  targetAmount: number
  currentAmount: number
  deadline: string | null
  createdAt: string
}

export interface UpcomingBillDto {
  transactionId: string
  categoryName: string
  categoryColorHex: string | null
  walletName: string
  amount: number
  type: TransactionTypeValue
  dueDate: string
  note: string | null
}

export interface ExportedDocumentDto {
  fileName: string
  contentBase64: string
}

export interface TaskDto {
  id: string
  title: string
  description: string | null
  priority: number
  estimatedMinutes: number
  scheduledStart: string | null
  scheduledEnd: string | null
  dueDate: string | null
  status: number
  tags: string | null
  parentId: string | null
  documentId: string | null
  documentTitle: string | null
  remindMinutesBefore: number | null
}

export interface ScheduleAssignmentDto {
  taskId: string
  blockId: string
  startMs: number
  endMs: number
}

export interface SchedulePreviewDto {
  assignments: ScheduleAssignmentDto[]
  unassigned: string[]
}

export interface WorkPeriod {
  start: string
  end: string
}

export interface ExchangeRateDto {
  currency: string
  rateToVnd: number
}

export interface SettingsDto {
  workHours: WorkPeriod[]
  vaultRootPath: string
  vaultAutoLockMinutes: number
  exchangeRates: ExchangeRateDto[]
}

export interface VaultRootUpdateResult {
  vaultRootPath: string
  migratedFiles: number
}

export interface ExcelFileDto {
  fileName: string
  base64: string
}

export interface CreateTransactionPayload {
  walletId: string
  categoryId: string
  amount: number
  type: TransactionTypeValue
  transactionDate: string
  note?: string
  attachmentDocId?: string
  isRecurring?: boolean
  recurrenceUnit?: string
  recurrenceInterval?: number
  nextDueDate?: string
  isAdjustment?: boolean
}

export interface UpdateTransactionPayload extends CreateTransactionPayload {
  id: string
}

export interface CreateTaskPayload {
  title: string
  description?: string
  priority: number
  estimatedMinutes: number
  dueDate?: string
  tags?: string
  parentId?: string
  documentId?: string
  remindMinutesBefore?: number
  scheduledStart?: string
  scheduledEnd?: string
}

export interface UpdateTaskPayload extends CreateTaskPayload {
  id: string
}

export interface CreateCategoryPayload {
  name: string
  type: TransactionTypeValue
  monthlyLimit?: number
  colorHex?: string
}

export interface UpdateCategoryPayload {
  id: string
  name: string
  monthlyLimit?: number
  colorHex?: string
}

export interface ImportVaultPayload {
  fileName: string
  contentBase64: string
  password: string
  title?: string
  tags?: string
  folder?: string
  contentType?: string
  extractedText?: string
}

export interface GoalPayload {
  name: string
  targetAmount: number
  currentAmount: number
  deadline?: string
}

export interface PingResult {
  pong: boolean
  version: string
}

export interface LedgerTemplateDto {
  id: string
  name: string
  type: TransactionTypeValue
  walletId: string
  walletName: string
  categoryId: string
  categoryName: string
  amount: number
  note: string | null
  dayOfMonth: number
}

export interface LedgerTemplatePayload {
  name: string
  type: TransactionTypeValue
  walletId: string
  categoryId: string
  amount: number
  note?: string
  dayOfMonth: number
}

export interface LedgerLockStateDto {
  lockedMonth: string | null
  lockedUntil: string | null
}

export const api = {
  ping: () => invoke<PingResult>('system.ping'),
  dashboard: () => invoke<DashboardSummaryDto>('dashboard.summary'),

  wallets: () => invoke<WalletDto[]>('wallets.list'),
  createWallet: (name: string, balance: number, currency = 'VND') =>
    invoke<string>('wallets.create', { name, balance, currency }),
  updateWallet: (id: string, name: string, currency: string) =>
    invoke<null>('wallets.update', { id, name, currency }),
  archiveWallet: (id: string, archived: boolean) =>
    invoke<null>('wallets.archive', { id, archived }),
  deleteWallet: (id: string) => invoke<null>('wallets.delete', { id }),

  categories: () => invoke<CategoryDto[]>('categories.list'),
  createCategory: (payload: CreateCategoryPayload) =>
    invoke<string>('categories.create', payload),
  updateCategory: (payload: UpdateCategoryPayload) => invoke<null>('categories.update', payload),

  transactions: (year: number, month: number) =>
    invoke<TransactionDto[]>('transactions.list', { year, month }),
  createTransaction: (payload: CreateTransactionPayload) =>
    invoke<CreateTransactionResult>('transactions.create', payload),
  updateTransaction: (payload: UpdateTransactionPayload) =>
    invoke<null>('transactions.update', payload),
  deleteTransaction: (id: string) => invoke<null>('transactions.delete', { id }),
  upcomingBills: (days: number) => invoke<UpcomingBillDto[]>('transactions.upcoming', { days }),

  goals: () => invoke<GoalDto[]>('goals.list'),
  createGoal: (payload: GoalPayload) => invoke<string>('goals.create', payload),
  updateGoal: (id: string, payload: GoalPayload) =>
    invoke<null>('goals.update', { id, ...payload }),
  deleteGoal: (id: string) => invoke<null>('goals.delete', { id }),

  vault: () => invoke<VaultDocumentDto[]>('vault.list'),
  importVault: (payload: ImportVaultPayload) => invoke<string>('vault.import', payload),
  exportVault: (id: string, password: string) =>
    invoke<ExportedDocumentDto>('vault.export', { id, password }),
  updateVault: (id: string, title: string, tags?: string, folder?: string) =>
    invoke<null>('vault.update', { id, title, tags, folder }),
  archiveVault: (id: string) => invoke<null>('vault.archive', { id }),
  purgeVault: (id: string) => invoke<null>('vault.purge', { id }),
  unlockVault: (password: string) => invoke<VaultUnlockResult>('vault.unlock', { password }),
  checkVaultIntegrity: (password: string) =>
    invoke<VaultIntegrityDto[]>('vault.integrity', { password }),
  previewVault: (id: string, password: string) =>
    invoke<VaultPreviewDto>('vault.preview', { id, password }),
  searchVault: (query: string) => invoke<VaultSearchResultDto[]>('vault.search', { query }),

  tasks: () => invoke<TaskDto[]>('tasks.list'),
  createTask: (payload: CreateTaskPayload) => invoke<string>('tasks.create', payload),
  updateTask: (payload: UpdateTaskPayload) => invoke<null>('tasks.update', payload),
  deleteTask: (id: string) => invoke<null>('tasks.delete', { id }),
  transitionTask: (id: string, action: string) =>
    invoke<number>('tasks.transition', { id, action }),

  previewSchedule: () => invoke<SchedulePreviewDto>('schedule.preview'),
  applySchedule: (assignments: ScheduleAssignmentDto[]) =>
    invoke<number>('schedule.apply', { assignments }),

  getSettings: () => invoke<SettingsDto>('settings.get'),
  updateWorkHours: (periods: WorkPeriod[]) =>
    invoke<null>('settings.workhours.update', { periods }),
  updateExchangeRates: (rates: ExchangeRateDto[]) =>
    invoke<null>('settings.exchangerates.update', { rates }),
  updateVaultRoot: (path: string, migrateExisting: boolean) =>
    invoke<VaultRootUpdateResult>('settings.vaultroot.update', { path, migrateExisting }),
  updateVaultAutoLock: (minutes: number) =>
    invoke<null>('settings.vaultautolock.update', { minutes }),
  pickFolder: async () => {
    const result = await invoke<{ path: string | null }>('dialog.pickfolder')
    return result?.path ?? null
  },
  exportTransactionsExcel: (year: number, month: number) =>
    invoke<ExcelFileDto>('transactions.exportxlsx', { year, month }),
  openVaultExternal: (id: string, password: string) =>
    invoke<{ path: string }>('vault.openexternal', { id, password }),
  createBackup: () => invoke<string>('backup.create'),

  templates: () => invoke<LedgerTemplateDto[]>('templates.list'),
  createTemplate: (payload: LedgerTemplatePayload) =>
    invoke<string>('templates.create', payload),
  updateTemplate: (id: string, payload: LedgerTemplatePayload) =>
    invoke<null>('templates.update', { id, ...payload }),
  deleteTemplate: (id: string) => invoke<null>('templates.delete', { id }),
  applyTemplate: (id: string) => invoke<CreateTransactionResult>('templates.apply', { id }),

  ledgerLockState: () => invoke<LedgerLockStateDto>('ledger.lockstate'),
  setLedgerLock: (lockedMonth: string | null) =>
    invoke<string | null>('ledger.setlock', { lockedMonth }),
}

export function formatMoney(value: number): string {
  return `${new Intl.NumberFormat('vi-VN').format(value)} ₫`
}

export const CURRENCY_OPTIONS = [
  { value: 'VND', label: 'VND — Việt Nam Đồng' },
  { value: 'USD', label: 'USD — Đô la Mỹ' },
  { value: 'EUR', label: 'EUR — Euro' },
  { value: 'JPY', label: 'JPY — Yên Nhật' },
  { value: 'GBP', label: 'GBP — Bảng Anh' },
  { value: 'CNY', label: 'CNY — Nhân dân tệ' },
]

export function formatMoneyByCurrency(value: number, currency: string): string {
  if (currency === 'VND') return formatMoney(value)
  return `${new Intl.NumberFormat('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(value)} ${currency}`
}

export function formatBytes(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
}

export async function fileToBase64(file: File): Promise<string> {
  const buffer = new Uint8Array(await file.arrayBuffer())
  let binary = ''
  const chunkSize = 0x8000
  for (let offset = 0; offset < buffer.length; offset += chunkSize) {
    binary += String.fromCharCode(...buffer.subarray(offset, offset + chunkSize))
  }
  return btoa(binary)
}

const TEXT_EXTENSIONS = new Set([
  'txt', 'md', 'csv', 'json', 'log', 'xml', 'html', 'css',
  'cs', 'ts', 'tsx', 'js', 'jsx', 'py', 'rs', 'java', 'c', 'cpp', 'h', 'go',
  'sql', 'sh', 'yml', 'yaml', 'toml', 'ini', 'conf',
])

export function isTextLikeFile(fileName: string): boolean {
  const extension = fileName.split('.').pop()?.toLowerCase() ?? ''
  return TEXT_EXTENSIONS.has(extension)
}

export async function extractTextFromFile(file: File): Promise<string | undefined> {
  if (!isTextLikeFile(file.name)) return undefined
  try {
    return (await file.text()).slice(0, 200_000)
  } catch {
    return undefined
  }
}

export function guessContentType(fileName: string): string | undefined {
  const extension = fileName.split('.').pop()?.toLowerCase() ?? ''
  const map: Record<string, string> = {
    pdf: 'application/pdf',
    png: 'image/png',
    jpg: 'image/jpeg',
    jpeg: 'image/jpeg',
    gif: 'image/gif',
    webp: 'image/webp',
    svg: 'image/svg+xml',
    txt: 'text/plain',
    md: 'text/plain',
    csv: 'text/plain',
    json: 'text/plain',
    html: 'text/html',
    doc: 'application/msword',
    docx: 'application/vnd.openxmlformats-officedocument.wordprocessingml.document',
    xls: 'application/vnd.ms-excel',
    xlsx: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
    mp4: 'video/mp4',
    mov: 'video/quicktime',
  }
  return map[extension]
}

export function downloadCsv(content: string, fileName: string): void {
  const blob = new Blob(['\uFEFF' + content], { type: 'text/csv;charset=utf-8;' })
  const url = URL.createObjectURL(blob)
  const anchor = document.createElement('a')
  anchor.href = url
  anchor.download = fileName
  anchor.click()
  URL.revokeObjectURL(url)
}

export function downloadBase64(contentBase64: string, fileName: string): void {
  const raw = atob(contentBase64)
  const bytes = new Uint8Array(raw.length)
  for (let index = 0; index < raw.length; index++) {
    bytes[index] = raw.charCodeAt(index)
  }
  const blob = new Blob([bytes])
  const url = URL.createObjectURL(blob)
  const anchor = document.createElement('a')
  anchor.href = url
  anchor.download = fileName
  anchor.click()
  URL.revokeObjectURL(url)
}
