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
    let response: IpcResponse
    try {
      response = JSON.parse(message) as IpcResponse
    } catch {
      return
    }

    if (!response.requestId) return
    const entry = pending.get(response.requestId)
    if (!entry) return

    pending.delete(response.requestId)
    window.clearTimeout(entry.timer)

    if (response.success) {
      entry.resolve(response.data)
    } else {
      entry.reject(new Error(response.errors?.join('; ') ?? 'IPC thất bại.'))
    }
  })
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
  { id: 'c2', name: 'Học tập', type: 2, monthlyLimit: 1_500_000, colorHex: '#6C5CE7' },
  { id: 'c3', name: 'Lương', type: 1, monthlyLimit: null, colorHex: '#12B76A' },
]

const mockTransactions = [
  { id: 'tr1', walletId: 'w2', categoryId: 'c3', amount: 18_000_000, type: 1, transactionDate: at(-6, 9, 0), note: 'Lương tháng', walletName: 'Vietcombank', categoryName: 'Lương', categoryColorHex: '#12B76A' },
  { id: 'tr2', walletId: 'w1', categoryId: 'c1', amount: 85_000, type: 2, transactionDate: at(-4, 12, 15), note: 'Cơm trưa', walletName: 'Tiền mặt', categoryName: 'Ăn uống', categoryColorHex: '#F04438' },
  { id: 'tr3', walletId: 'w2', categoryId: 'c1', amount: 1_250_000, type: 2, transactionDate: at(-3, 19, 30), note: 'Đi siêu thị', walletName: 'Vietcombank', categoryName: 'Ăn uống', categoryColorHex: '#F04438' },
  { id: 'tr4', walletId: 'w2', categoryId: 'c2', amount: 890_000, type: 2, transactionDate: at(-2, 20, 0), note: 'Sách chuyên ngành', walletName: 'Vietcombank', categoryName: 'Học tập', categoryColorHex: '#6C5CE7' },
  { id: 'tr5', walletId: 'w1', categoryId: 'c1', amount: 65_000, type: 2, transactionDate: at(-1, 8, 30), note: 'Cà phê sáng', walletName: 'Tiền mặt', categoryName: 'Ăn uống', categoryColorHex: '#F04438' },
  { id: 'tr6', walletId: 'w2', categoryId: 'c2', amount: 720_000, type: 2, transactionDate: at(0, 10, 0), note: 'Khóa học IoT', walletName: 'Vietcombank', categoryName: 'Học tập', categoryColorHex: '#6C5CE7' },
]

const mockVault = [
  { id: 'd1', title: 'Hợp đồng thực tập', originalFileName: 'hopdong-thuctap.pdf', originalSizeBytes: 2_480_000, encryptedSizeBytes: 1_650_000, tags: 'hop-dong,thuc-tap', status: 2, createdAt: daysAgo(3) },
  { id: 'd2', title: 'Đề cương đồ án', originalFileName: 'decuong.docx', originalSizeBytes: 860_000, encryptedSizeBytes: 540_000, tags: 'do-an,hoc-tap', status: 3, createdAt: daysAgo(8) },
]

const mockTasks = [
  { id: 't1', title: 'Viết chương 3 báo cáo', description: 'Phần kiến trúc + sơ đồ', priority: 4, estimatedMinutes: 90, scheduledStart: at(0, 9, 0), scheduledEnd: at(0, 10, 30), dueDate: at(2, 18, 0), status: 2 },
  { id: 't2', title: 'Ôn tập IoT', description: null, priority: 2, estimatedMinutes: 45, scheduledStart: at(0, 14, 0), scheduledEnd: at(0, 14, 45), dueDate: null, status: 3 },
  { id: 't3', title: 'Chuẩn bị demo tuần sau', description: null, priority: 3, estimatedMinutes: 60, scheduledStart: null, scheduledEnd: null, dueDate: at(4, 17, 0), status: 1 },
  { id: 't4', title: 'Nộp báo cáo tiến độ', description: null, priority: 4, estimatedMinutes: 30, scheduledStart: null, scheduledEnd: null, dueDate: daysAgo(1), status: 5 },
]

function mockResponse(action: string): unknown {
  if (action === 'system.ping') return { pong: true, version: '1.0.0 (mock)' }
  if (action === 'dashboard.summary') {
    return {
      monthIncome: 18_000_000,
      monthExpense: 3_010_000,
      walletTotal: 14_950_000,
      vaultCount: 2,
      activeTaskCount: 2,
      budgetAlerts: [
        { categoryId: 'c2', name: 'Học tập', limit: 1_500_000, spent: 1_610_000, status: 3 },
        { categoryId: 'c1', name: 'Ăn uống', limit: 3_000_000, spent: 1_400_000, status: 1 },
      ],
    }
  }
  if (action === 'wallets.list') return mockWallets
  if (action === 'categories.list') return mockCategories
  if (action === 'transactions.list') return mockTransactions
  if (action === 'vault.list') return mockVault
  if (action === 'tasks.list') return mockTasks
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
      vaultRootPath: 'C:\\Users\\you\\PersonalVault',
    }
  }
  if (action === 'backup.create') {
    return 'C:\\Users\\you\\PersonalWorkspace\\Backups\\workspace-backup-mock.zip'
  }
  if (action === 'vault.export') return { fileName: 'mock.txt', contentBase64: '' }
  if (action.endsWith('.list')) return []
  return { id: crypto.randomUUID() }
}

export function invoke<T>(action: string, payload: unknown = {}): Promise<T> {
  const bridge = getBridge()

  if (!bridge) {
    return Promise.resolve(mockResponse(action) as T)
  }

  ensureBridge(bridge)
  const requestId = crypto.randomUUID()

  return new Promise<T>((resolve, reject) => {
    const timer = window.setTimeout(() => {
      pending.delete(requestId)
      reject(new Error(`IPC timeout cho ${action}.`))
    }, 15_000)

    pending.set(requestId, { resolve: resolve as (value: unknown) => void, reject, timer })
    bridge.sendMessage(JSON.stringify({ requestId, action, payload }))
  })
}
