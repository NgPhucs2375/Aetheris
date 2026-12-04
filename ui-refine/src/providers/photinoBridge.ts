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

function mockResponse(action: string): unknown {
  if (action === 'system.ping') return { pong: true, version: 'browser-dev' }
  if (action === 'dashboard.summary') {
    return {
      monthIncome: 0,
      monthExpense: 0,
      walletTotal: 0,
      vaultCount: 0,
      activeTaskCount: 0,
      budgetAlerts: [],
    }
  }
  if (action === 'schedule.preview') return { assignments: [], unassigned: [] }
  if (action.endsWith('.list')) return []
  if (action === 'vault.export') return { fileName: 'mock.txt', contentBase64: '' }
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
