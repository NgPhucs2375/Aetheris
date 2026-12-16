import type { TransactionDto } from '../api'

interface PhotinoExternal {
  sendMessage: (message: string) => void
  receiveMessage: (callback: (message: string) => void) => void
}

interface IpcResponse {
  requestId?: string
  success: boolean
  data?: unknown
  errors?: string[]
}

interface PendingRequest {
  resolve: (value: unknown) => void
  reject: (error: Error) => void
  timer: number
}

const pending = new Map<string, PendingRequest>()
let bridgeReady = false

function getBridge(): PhotinoExternal | undefined {
  const candidate = (window as unknown as { external?: Partial<PhotinoExternal> }).external
  if (
    candidate &&
    typeof candidate.sendMessage === 'function' &&
    typeof candidate.receiveMessage === 'function'
  ) {
    return candidate as PhotinoExternal
  }
  return undefined
}

function ensureBridge(bridge: PhotinoExternal): void {
  if (bridgeReady) return
  bridgeReady = true

  bridge.receiveMessage((message: string) => {
    let parsed: IpcResponse & {
      action?: string
      payload?: { title?: string; message?: string }
    }
    try {
      parsed = JSON.parse(message) as typeof parsed
    } catch {
      return
    }

    if (parsed.action === 'notification.show' && parsed.payload) {
      showDesktopNotification(
        parsed.payload.title ?? 'Personal Workspace',
        parsed.payload.message ?? '',
      )
      return
    }

    if (!parsed.requestId) return
    const entry = pending.get(parsed.requestId)
    if (!entry) return

    pending.delete(parsed.requestId)
    window.clearTimeout(entry.timer)

    if (parsed.success) {
      entry.resolve(parsed.data)
    } else {
      entry.reject(new Error(parsed.errors?.join('; ') ?? 'IPC thất bại.'))
    }
  })
}

export function showDesktopNotification(title: string, body: string): void {
  try {
    if (typeof Notification === 'undefined') return
    const fire = () => new Notification(title, { body })
    if (Notification.permission === 'granted') {
      fire()
    } else if (Notification.permission === 'default') {
      void Notification.requestPermission().then((permission) => {
        if (permission === 'granted') fire()
      })
    }
  } catch {
    // Môi trường không hỗ trợ Notification.
  }
}

function at(dayOffset: number, hour: number, minute: number): string {
  const date = new Date()
  date.setDate(date.getDate() + dayOffset)
  date.setHours(hour, minute, 0, 0)
  return date.toISOString()
}

function daysAgo(days: number): string {
  return new Date(Date.now() - days * 86_400_000).toISOString()
}

const mockWallets = [
  { id: 'w1', name: 'Tiền mặt', balance: 2_450_000, currency: 'VND', isArchived: false },
  { id: 'w2', name: 'Vietcombank', balance: 12_500_000, currency: 'VND', isArchived: false },
]

const mockCategories = [
  { id: 'c1', name: 'Ăn uống', type: 2, monthlyLimit: 3_000_000, colorHex: '#F04438' },
  { id: 'c2', name: 'Học tập', type: 2, monthlyLimit: 1_500_000, colorHex: '#1D4ED8' },
  { id: 'c3', name: 'Lương', type: 1, monthlyLimit: null, colorHex: '#12B76A' },
]

const mockTransactions: TransactionDto[] = [
  { id: 'tr1', walletId: 'w2', categoryId: 'c3', amount: 18_000_000, type: 1, transactionDate: at(-6, 9, 0), note: 'Lương tháng', walletName: 'Vietcombank', categoryName: 'Lương', categoryColorHex: '#12B76A', attachmentDocId: null, documentTitle: null, isRecurring: false, recurrenceUnit: null, recurrenceInterval: null, nextDueDate: null, isAdjustment: false },
  { id: 'tr2', walletId: 'w1', categoryId: 'c1', amount: 85_000, type: 2, transactionDate: at(-4, 12, 15), note: 'Cơm trưa', walletName: 'Tiền mặt', categoryName: 'Ăn uống', categoryColorHex: '#F04438', attachmentDocId: null, documentTitle: null, isRecurring: false, recurrenceUnit: null, recurrenceInterval: null, nextDueDate: null, isAdjustment: false },
  { id: 'tr3', walletId: 'w2', categoryId: 'c1', amount: 1_250_000, type: 2, transactionDate: at(-3, 19, 30), note: 'Đi siêu thị', walletName: 'Vietcombank', categoryName: 'Ăn uống', categoryColorHex: '#F04438', attachmentDocId: null, documentTitle: null, isRecurring: false, recurrenceUnit: null, recurrenceInterval: null, nextDueDate: null, isAdjustment: false },
  { id: 'tr4', walletId: 'w2', categoryId: 'c2', amount: 890_000, type: 2, transactionDate: at(-2, 20, 0), note: 'Sách chuyên ngành', walletName: 'Vietcombank', categoryName: 'Học tập', categoryColorHex: '#1D4ED8', attachmentDocId: 'd1', documentTitle: 'Hợp đồng thực tập', isRecurring: false, recurrenceUnit: null, recurrenceInterval: null, nextDueDate: null, isAdjustment: false },
  { id: 'tr5', walletId: 'w1', categoryId: 'c1', amount: 65_000, type: 2, transactionDate: at(-1, 8, 30), note: 'Cà phê sáng', walletName: 'Tiền mặt', categoryName: 'Ăn uống', categoryColorHex: '#F04438', attachmentDocId: null, documentTitle: null, isRecurring: false, recurrenceUnit: null, recurrenceInterval: null, nextDueDate: null, isAdjustment: false },
  { id: 'tr6', walletId: 'w2', categoryId: 'c2', amount: 720_000, type: 2, transactionDate: at(0, 10, 0), note: 'Khóa học IoT', walletName: 'Vietcombank', categoryName: 'Học tập', categoryColorHex: '#1D4ED8', attachmentDocId: null, documentTitle: null, isRecurring: false, recurrenceUnit: null, recurrenceInterval: null, nextDueDate: null, isAdjustment: false },
  { id: 'tr7', walletId: 'w2', categoryId: 'c1', amount: 3_500_000, type: 2, transactionDate: at(-20, 9, 0), note: 'Tiền nhà', walletName: 'Vietcombank', categoryName: 'Ăn uống', categoryColorHex: '#F04438', attachmentDocId: null, documentTitle: null, isRecurring: true, recurrenceUnit: 'monthly', recurrenceInterval: 1, nextDueDate: at(3, 9, 0), isAdjustment: false },
]

const mockVault = [
  { id: 'd1', title: 'Hợp đồng thực tập', originalFileName: 'hopdong-thuctap.pdf', originalSizeBytes: 2_480_000, encryptedSizeBytes: 1_650_000, tags: 'hop-dong,thuc-tap', status: 2, createdAt: daysAgo(3), folder: 'Hợp đồng', contentType: 'application/pdf', version: 1 },
  { id: 'd2', title: 'Đề cương đồ án', originalFileName: 'decuong.docx', originalSizeBytes: 860_000, encryptedSizeBytes: 540_000, tags: 'do-an,hoc-tap', status: 3, createdAt: daysAgo(8), folder: 'Học tập', contentType: 'application/vnd.openxmlformats-officedocument.wordprocessingml.document', version: 1 },
]

const mockTasks = [
  { id: 't1', title: 'Viết chương 3 báo cáo', description: 'Phần kiến trúc + sơ đồ', priority: 4, estimatedMinutes: 90, scheduledStart: at(0, 9, 0), scheduledEnd: at(0, 10, 30), dueDate: at(2, 18, 0), status: 2, tags: 'bao-cao,do-an', parentId: null, documentId: 'd2', documentTitle: 'Đề cương đồ án', remindMinutesBefore: 30 },
  { id: 't2', title: 'Ôn tập IoT', description: null, priority: 2, estimatedMinutes: 45, scheduledStart: at(0, 14, 0), scheduledEnd: at(0, 14, 45), dueDate: null, status: 3, tags: 'hoc-tap', parentId: null, documentId: null, documentTitle: null, remindMinutesBefore: null },
  { id: 't3', title: 'Chuẩn bị demo tuần sau', description: null, priority: 3, estimatedMinutes: 60, scheduledStart: null, scheduledEnd: null, dueDate: at(4, 17, 0), status: 1, tags: null, parentId: null, documentId: null, documentTitle: null, remindMinutesBefore: null },
  { id: 't4', title: 'Nộp báo cáo tiến độ', description: null, priority: 4, estimatedMinutes: 30, scheduledStart: null, scheduledEnd: null, dueDate: daysAgo(1), status: 5, tags: 'bao-cao', parentId: null, documentId: null, documentTitle: null, remindMinutesBefore: 15 },
  { id: 't5', title: 'Đọc chương 1 đề cương', description: 'Việc con của t3', priority: 1, estimatedMinutes: 20, scheduledStart: null, scheduledEnd: null, dueDate: at(3, 17, 0), status: 1, tags: 'hoc-tap', parentId: 't3', documentId: null, documentTitle: null, remindMinutesBefore: null },
]

const mockGoals = [
  { id: 'g1', name: 'Mua laptop mới', targetAmount: 25_000_000, currentAmount: 14_500_000, deadline: at(45, 23, 59), createdAt: daysAgo(20) },
  { id: 'g2', name: 'Quỹ khẩn cấp', targetAmount: 10_000_000, currentAmount: 4_000_000, deadline: null, createdAt: daysAgo(10) },
]

let mockLockedMonth: string | null = null
let mockVaultRoot = 'C:\\Users\\you\\PersonalVault'
let mockVaultAutoLock = 10
let mockVaultConfigured = false
const mockAppliedTemplateIds = new Set<string>()

const mockTemplates = [
  { id: 'tp1', name: 'Tiền nhà', type: 2, walletId: 'w2', walletName: 'Vietcombank', categoryId: 'c1', categoryName: 'Ăn uống', amount: 3_500_000, note: 'Chuyển khoản chủ nhà', dayOfMonth: 5 },
  { id: 'tp2', name: 'Lương tháng', type: 1, walletId: 'w2', walletName: 'Vietcombank', categoryId: 'c3', categoryName: 'Lương', amount: 18_000_000, note: null, dayOfMonth: 1 },
]

function mockResponse(action: string, payload: unknown = {}): unknown {
  if (action === 'system.ping') return { pong: true, version: '1.0.0 (mock)' }
  if (action === 'dashboard.summary') {
    return {
      monthIncome: 18_000_000,
      monthExpense: 3_010_000,
      walletTotal: 14_950_000,
      walletTotalVnd: 14_950_000,
      vaultCount: 2,
      activeTaskCount: 2,
      budgetAlerts: [
        { categoryId: 'c2', name: 'Học tập', limit: 1_500_000, spent: 1_610_000, status: 3 },
        { categoryId: 'c1', name: 'Ăn uống', limit: 3_000_000, spent: 1_400_000, status: 1 },
      ],
    }
  }
  if (action === 'dashboard.focus') {
    return {
      todaySchedule: mockTasks.filter((task) => task.scheduledStart && (task.status === 2 || task.status === 3)),
      upcomingRecurring: [],
      nearCompletedGoals: mockGoals.filter((goal) => goal.currentAmount / goal.targetAmount >= 0.8),
    }
  }
  if (action === 'dashboard.pulse') return { status: 'healthy', alerts: [] }
  if (action === 'wallets.list') return [...mockWallets]
  if (action === 'wallets.overview') {
    const balancesByCurrency = [...new Set(mockWallets.filter((wallet) => !wallet.isArchived).map((wallet) => wallet.currency))]
      .map((currency) => ({
        currency,
        totalBalance: mockWallets
          .filter((wallet) => !wallet.isArchived && wallet.currency === currency)
          .reduce((sum, wallet) => sum + wallet.balance, 0),
        activeWalletCount: mockWallets.filter((wallet) => !wallet.isArchived && wallet.currency === currency).length,
      }))
    return { year: new Date().getFullYear(), month: new Date().getMonth() + 1, balancesByCurrency, wallets: [] }
  }
  if (action === 'wallets.transfer') {
    const p = payload as { sourceWalletId: string; destinationWalletId: string; amount: number; exchangeRate?: number }
    const source = mockWallets.find((wallet) => wallet.id === p.sourceWalletId)
    const destination = mockWallets.find((wallet) => wallet.id === p.destinationWalletId)
    if (!source || !destination || source.id === destination.id) throw new Error('Chọn hai ví khác nhau.')
    if (source.balance < p.amount) throw new Error('Số dư ví nguồn không đủ.')
    if (source.currency !== destination.currency && (!p.exchangeRate || p.exchangeRate <= 0)) {
      throw new Error('Nhập tỷ giá quy đổi hợp lệ.')
    }
    source.balance -= p.amount
    destination.balance += source.currency === destination.currency ? p.amount : p.amount * (p.exchangeRate ?? 1)
    return null
  }
  if (action === 'wallets.adjust') {
    const p = payload as { walletId: string; actualBalance: number }
    const wallet = mockWallets.find((item) => item.id === p.walletId)
    if (!wallet) throw new Error('Ví không tồn tại.')
    wallet.balance = p.actualBalance
    return null
  }
  if (action === 'categories.list') return [...mockCategories]
  if (action === 'categories.spending') {
    const p = payload as { year: number; month: number }
    return mockCategories
      .filter((category) => category.type === 2)
      .map((category) => {
        const actualSpent = mockTransactions
          .filter((transaction) => {
            const date = new Date(transaction.transactionDate)
            return transaction.type === 2
              && transaction.categoryId === category.id
              && date.getFullYear() === p.year
              && date.getMonth() + 1 === p.month
          })
          .reduce((sum, transaction) => sum + transaction.amount, 0)
        const limit = category.monthlyLimit
        const usagePercent = limit && limit > 0 ? actualSpent / limit * 100 : null
        return {
          categoryId: category.id,
          categoryName: category.name,
          colorHex: category.colorHex,
          monthlyLimit: limit,
          actualSpent,
          remaining: limit === null ? null : limit - actualSpent,
          usagePercent,
          status: usagePercent !== null && usagePercent >= 100 ? 3 : usagePercent !== null && usagePercent >= 75 ? 2 : 1,
          shouldEscalateAlert: usagePercent !== null && usagePercent >= 100,
        }
      })
  }
  if (action === 'transactions.list') {
    const p = payload as { year: number; month: number }
    return mockTransactions
      .filter((t) => {
        const d = new Date(t.transactionDate)
        return d.getFullYear() === p.year && d.getMonth() + 1 === p.month
      })
      .map((t) => ({ ...t }))
  }
  if (action === 'ledger.monthlysummary') {
    const p = payload as { year: number; month: number }
    const monthly = mockTransactions.filter((transaction) => {
      const date = new Date(transaction.transactionDate)
      return date.getFullYear() === p.year && date.getMonth() + 1 === p.month
    })
    const totalIncomeVnd = monthly.filter((transaction) => transaction.type === 1).reduce((sum, transaction) => sum + transaction.amount, 0)
    const totalExpenseVnd = monthly.filter((transaction) => transaction.type === 2).reduce((sum, transaction) => sum + transaction.amount, 0)
    return {
      year: p.year,
      month: p.month,
      isLocked: false,
      totalTransactions: monthly.length,
      adjustmentCount: monthly.filter((transaction) => transaction.isAdjustment).length,
      totalIncomeVnd,
      totalExpenseVnd,
      netCashflowVnd: totalIncomeVnd - totalExpenseVnd,
    }
  }
  if (action === 'transactions.create') {
    const p = payload as {
      walletId: string
      categoryId: string
      amount: number
      type: number
      transactionDate: string
      note?: string
      isAdjustment?: boolean
    }
    const wallet = mockWallets.find((w) => w.id === p.walletId)
    const category = mockCategories.find((c) => c.id === p.categoryId)
    const tx = {
      id: 'tr-new-' + Date.now(),
      walletId: p.walletId,
      categoryId: p.categoryId,
      amount: p.amount,
      type: p.type as TransactionDto['type'],
      transactionDate: p.transactionDate,
      note: p.note ?? null,
      walletName: wallet?.name ?? '',
      categoryName: category?.name ?? '',
      categoryColorHex: category?.colorHex ?? null,
      attachmentDocId: null,
      documentTitle: null,
      isRecurring: false,
      recurrenceUnit: null,
      recurrenceInterval: null,
      nextDueDate: null,
      isAdjustment: p.isAdjustment ?? false,
    }
    mockTransactions.unshift(tx)
    if (wallet) wallet.balance += p.type === 1 ? p.amount : -p.amount
    return { id: tx.id, walletBalance: wallet?.balance ?? 0, budgetStatus: null }
  }
  if (action === 'vault.list') return mockVault
  if (action === 'vault.summary') {
    const active = mockVault.filter((document) => document.status !== 4)
    return {
      isMasterPasswordConfigured: mockVaultConfigured,
      totalActiveDocuments: active.length,
      securedCount: active.filter((document) => document.status === 2).length,
      archivedCount: active.filter((document) => document.status === 3).length,
      purgedCount: mockVault.filter((document) => document.status === 4).length,
      totalOriginalSizeBytes: active.reduce((sum, document) => sum + document.originalSizeBytes, 0),
      totalEncryptedSizeBytes: active.reduce((sum, document) => sum + document.encryptedSizeBytes, 0),
      folders: [],
    }
  }
  if (action === 'tasks.list') return mockTasks
  if (action === 'tasks.tags') {
    const tagCounts = new Map<string, { taskCount: number; activeCount: number }>()
    mockTasks.forEach((task) => {
      ;(task.tags ?? '').split(',').map((tag) => tag.trim()).filter(Boolean).forEach((tag) => {
        const stats = tagCounts.get(tag) ?? { taskCount: 0, activeCount: 0 }
        stats.taskCount += 1
        if (task.status === 1 || task.status === 2 || task.status === 3 || task.status === 5) stats.activeCount += 1
        tagCounts.set(tag, stats)
      })
    })
    return [...tagCounts].map(([tag, stats]) => ({ tag, ...stats }))
  }
  if (action === 'tasks.detail') {
    const p = payload as { id: string }
    const task = mockTasks.find((item) => item.id === p.id)
    if (!task) throw new Error('Công việc không tồn tại.')
    return { task, subtasks: mockTasks.filter((item) => item.parentId === p.id) }
  }
  if (action === 'schedule.overview') {
    return {
      backlogCount: mockTasks.filter((task) => task.status === 1).length,
      scheduledCount: mockTasks.filter((task) => task.status === 2).length,
      inProgressCount: mockTasks.filter((task) => task.status === 3).length,
      completedCount: mockTasks.filter((task) => task.status === 4).length,
      overdueCount: mockTasks.filter((task) => task.status === 5).length,
      dueTodayCount: mockTasks.filter((task) => task.dueDate && new Date(task.dueDate).toDateString() === new Date().toDateString()).length,
      totalEstimatedMinutesRemaining: mockTasks.filter((task) => task.status !== 4 && task.status !== 6).reduce((sum, task) => sum + task.estimatedMinutes, 0),
      todayTasks: mockTasks.filter((task) => task.scheduledStart && new Date(task.scheduledStart).toDateString() === new Date().toDateString()),
    }
  }
  if (action === 'schedule.daily') {
    const scheduledMinutes = mockTasks.filter((task) => task.scheduledStart && new Date(task.scheduledStart).toDateString() === new Date().toDateString()).reduce((sum, task) => sum + task.estimatedMinutes, 0)
    return {
      date: new Date().toISOString(),
      totalWorkMinutes: 480,
      scheduledMinutes,
      completedMinutes: 0,
      freeMinutes: Math.max(0, 480 - scheduledMinutes),
      utilizationPercent: Math.min(100, scheduledMinutes / 480 * 100),
      tasks: mockTasks.filter((task) => task.scheduledStart && new Date(task.scheduledStart).toDateString() === new Date().toDateString()),
    }
  }
  if (action === 'schedule.reminders') return []
  if (action === 'schedule.preview') {
    return {
      assignments: [
        { taskId: 't3', blockId: 'd1-b0', startMs: Date.now() + 86_400_000, endMs: Date.now() + 86_400_000 + 3_600_000 },
        { taskId: 't4', blockId: 'd1-b1', startMs: Date.now() + 86_400_000 + 3_600_000, endMs: Date.now() + 86_400_000 + 5_400_000 },
      ],
      unassigned: [],
    }
  }
  if (action === 'settings.get') {
    return {
      workHours: [
        { start: '08:00', end: '11:30' },
        { start: '13:30', end: '17:30' },
        { start: '19:30', end: '22:00' },
      ],
      vaultRootPath: mockVaultRoot,
      vaultAutoLockMinutes: mockVaultAutoLock,
      exchangeRates: [
        { currency: 'USD', rateToVnd: 25450 },
        { currency: 'EUR', rateToVnd: 27400 },
        { currency: 'GBP', rateToVnd: 32000 },
        { currency: 'JPY', rateToVnd: 168 },
        { currency: 'CNY', rateToVnd: 3450 },
      ],
    }
  }
  if (action === 'dialog.pickfolder') {
    return { path: 'D:\\AetherisVault' }
  }
  if (action === 'settings.vaultroot.update') {
    const p = payload as { path?: string; migrateExisting?: boolean }
    if (!p.path || !/^[a-zA-Z]:[\\/]/.test(p.path)) {
      throw new Error('Đường dẫn phải tuyệt đối, ví dụ D:\\AetherisVault.')
    }
    mockVaultRoot = p.path
    return { vaultRootPath: p.path, migratedFiles: p.migrateExisting ? mockVault.length : 0 }
  }
  if (action === 'settings.vaultautolock.update') {
    const p = payload as { minutes?: number }
    if (!p.minutes || p.minutes < 1 || p.minutes > 120) {
      throw new Error('Thời gian tự khóa phải từ 1 đến 120 phút.')
    }
    mockVaultAutoLock = p.minutes
    return null
  }
  if (action === 'transactions.exportxlsx') {
    return { fileName: 'giao-dich-mock.xlsx', base64: btoa('PK-mock-workbook') }
  }
  if (action === 'vault.openexternal') {
    return { path: 'C:\\Users\\you\\AppData\\Local\\Temp\\PersonalWorkspace\\open\\mock.txt' }
  }
  if (action === 'backup.create') {
    return 'C:\\Users\\you\\PersonalWorkspace\\Backups\\workspace-backup-mock.zip'
  }
  if (action === 'dialog.pickbackup') {
    return { path: 'C:\\Users\\you\\PersonalWorkspace\\Backups\\workspace-backup-mock.zip' }
  }
  if (action === 'backup.inspect') {
    return {
      schemaVersion: '1',
      createdAtUtc: new Date().toISOString(),
      walletCount: mockWallets.length,
      transactionCount: mockTransactions.length,
      documentCount: mockVault.length,
      taskCount: mockTasks.length,
      totalSizeBytes: 4_800_000,
    }
  }
  if (action === 'backup.restore') return { restored: true }
  if (action === 'settings.diagnostics') {
    return {
      vaultRootPath: mockVaultRoot,
      vaultDirectoryExists: true,
      availableDiskFreeBytes: 20_000_000_000,
      activeDocumentsInDb: mockVault.filter((document) => document.status !== 4).length,
      physicalVaultFilesOnDisk: mockVault.length,
      missingPhysicalFilesCount: 0,
      orphanPhysicalFilesCount: 0,
      ledgerLockedMonth: mockLockedMonth,
    }
  }
  if (action === 'settings.reset') return null
  if (action === 'goals.list') return mockGoals
  if (action === 'goals.contribute') {
    const p = payload as { id: string; amountDelta: number }
    const goal = mockGoals.find((candidate) => candidate.id === p.id)
    if (!goal) throw new Error('Mục tiêu không tồn tại.')
    goal.currentAmount = Math.max(0, Math.min(goal.targetAmount, goal.currentAmount + p.amountDelta))
    return { ...goal, remainingAmount: goal.targetAmount - goal.currentAmount, progressPercent: goal.currentAmount / goal.targetAmount * 100, isCompleted: goal.currentAmount >= goal.targetAmount }
  }
  if (action === 'goals.summary') {
    const totalTargetAmount = mockGoals.reduce((sum, goal) => sum + goal.targetAmount, 0)
    const totalSavedAmount = mockGoals.reduce((sum, goal) => sum + goal.currentAmount, 0)
    const completedGoals = mockGoals.filter((goal) => goal.currentAmount >= goal.targetAmount).length
    return {
      totalGoals: mockGoals.length,
      activeGoals: mockGoals.length - completedGoals,
      completedGoals,
      totalTargetAmount,
      totalSavedAmount,
      overallProgressPercent: totalTargetAmount ? totalSavedAmount / totalTargetAmount * 100 : 0,
    }
  }
  if (action === 'transactions.upcoming') {
    return [
      { transactionId: 'tr7', categoryName: 'Ăn uống', categoryColorHex: '#F04438', walletName: 'Vietcombank', amount: 3_500_000, type: 2, dueDate: at(3, 9, 0), note: 'Tiền nhà' },
    ]
  }
  if (action === 'vault.setuppassword') {
    const p = payload as { password?: string }
    if (!p.password || p.password.length < 8) throw new Error('Mật khẩu cần ít nhất 8 ký tự.')
    mockVaultConfigured = true
    return null
  }
  if (action === 'vault.unlock') {
    if (!mockVaultConfigured) throw new Error('Kho chưa được thiết lập mật khẩu chính.')
    return { setup: false, ok: true }
  }
  if (action === 'vault.integrity') {
    return mockVault.map((document) => ({ id: document.id, title: document.title, ok: true, message: null }))
  }
  if (action === 'vault.preview') {
    return { contentType: 'text/plain', base64: btoa('Noi dung mock cua tai lieu da giai ma.'), fileName: 'mock.txt' }
  }
  if (action === 'vault.search') return []
  if (action === 'vault.export') return { fileName: 'mock.txt', contentBase64: '' }

  if (action === 'templates.list') return [...mockTemplates]
  if (action === 'templates.pending') return [...mockTemplates].map((template) => ({
    ...template,
    categoryColorHex: mockCategories.find((category) => category.id === template.categoryId)?.colorHex ?? null,
    expectedDate: at(0, 9, 0),
  })).filter((template) => !mockAppliedTemplateIds.has(template.id))
  if (action === 'templates.applyBatch') {
    const p = payload as { templateIds?: string[] }
    p.templateIds?.forEach((id) => mockAppliedTemplateIds.add(id))
    return p.templateIds?.length ?? 0
  }
  if (action === 'templates.create') {
    const p = payload as { name: string }
    mockTemplates.push({
      id: 'tp-' + Date.now(),
      name: p.name,
      type: 2,
      walletId: 'w1',
      walletName: 'Tiền mặt',
      categoryId: 'c1',
      categoryName: 'Ăn uống',
      amount: 100_000,
      note: null,
      dayOfMonth: 5,
    })
    return mockTemplates[mockTemplates.length - 1].id
  }
  if (action === 'templates.delete') {
    const p = payload as { id: string }
    const index = mockTemplates.findIndex((t) => t.id === p.id)
    if (index >= 0) mockTemplates.splice(index, 1)
    return null
  }
  if (action === 'templates.apply') {
    mockAppliedTemplateIds.add((payload as { id: string }).id)
    return { id: 'tr-tpl-' + Date.now(), walletBalance: 12_500_000, budgetStatus: null }
  }
  if (action === 'ledger.lockstate') {
    let lockedUntil: string | null = null
    if (mockLockedMonth) {
      const [year, month] = mockLockedMonth.split('-').map(Number)
      const end = new Date(year, month, 1)
      end.setMilliseconds(-1)
      lockedUntil = end.toISOString()
    }
    return { lockedMonth: mockLockedMonth, lockedUntil }
  }
  if (action === 'ledger.setlock') {
    mockLockedMonth = (payload as { lockedMonth?: string | null }).lockedMonth ?? null
    return mockLockedMonth
  }

  if (action.endsWith('.list')) return []
  return { id: crypto.randomUUID() }
}

const LONG_RUNNING_ACTIONS = new Set([
  'dialog.pickfolder',
  'vault.import',
  'vault.export',
  'vault.integrity',
  'backup.create',
  'backup.inspect',
  'backup.restore',
  'dialog.pickbackup',
  'ledger.exportexcel',
])

export function invoke<T>(action: string, payload: unknown = {}): Promise<T> {
  const bridge = getBridge()

  if (!bridge) {
    return Promise.resolve().then(() => mockResponse(action, payload) as T)
  }

  ensureBridge(bridge)
  const requestId = crypto.randomUUID()
  const timeoutMs = LONG_RUNNING_ACTIONS.has(action) ? 120_000 : 15_000

  return new Promise<T>((resolve, reject) => {
    const timer = window.setTimeout(() => {
      pending.delete(requestId)
      reject(new Error(`IPC timeout cho ${action}.`))
    }, timeoutMs)

    pending.set(requestId, { resolve: resolve as (value: unknown) => void, reject, timer })
    try {
      bridge.sendMessage(JSON.stringify({ requestId, action, payload }))
    } catch (error) {
      window.clearTimeout(timer)
      pending.delete(requestId)
      reject(error instanceof Error ? error : new Error('Không gửi được thông điệp IPC.'))
    }
  })
}
