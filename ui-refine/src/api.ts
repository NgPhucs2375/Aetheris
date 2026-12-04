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

export interface SettingsDto {
  workHours: WorkPeriod[]
  vaultRootPath: string
}

export interface CreateTransactionPayload {
  walletId: string
  categoryId: string
  amount: number
  type: TransactionTypeValue
  transactionDate: string
  note?: string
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
}

export interface PingResult {
  pong: boolean
  version: string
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

  vault: () => invoke<VaultDocumentDto[]>('vault.list'),
  importVault: (payload: ImportVaultPayload) => invoke<string>('vault.import', payload),
  exportVault: (id: string, password: string) =>
    invoke<ExportedDocumentDto>('vault.export', { id, password }),
  updateVault: (id: string, title: string, tags?: string) =>
    invoke<null>('vault.update', { id, title, tags }),
  archiveVault: (id: string) => invoke<null>('vault.archive', { id }),
  purgeVault: (id: string) => invoke<null>('vault.purge', { id }),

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
  createBackup: () => invoke<string>('backup.create'),
}

export function formatMoney(value: number): string {
  return `${new Intl.NumberFormat('vi-VN').format(value)} ₫`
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
