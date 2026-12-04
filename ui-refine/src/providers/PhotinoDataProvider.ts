import type {
  BaseRecord,
  CreateParams,
  DataProvider,
  GetListParams,
  GetOneParams,
} from '@refinedev/core'
import { invoke } from './photinoBridge'

export const photinoDataProvider: DataProvider = {
  getList: async <TData extends BaseRecord = BaseRecord>({ resource }: GetListParams) => {
    const data = await invoke<TData[]>(`${resource}.list`)
    return { data, total: data.length }
  },

  getOne: async <TData extends BaseRecord = BaseRecord>({ resource, id }: GetOneParams) => {
    const data = await invoke<TData>(`${resource}.get`, { id })
    return { data }
  },

  create: async <TData extends BaseRecord = BaseRecord, TVariables = {}>(
    { resource, variables }: CreateParams<TVariables>,
  ) => {
    const data = await invoke<TData>(`${resource}.create`, variables ?? {})
    return { data }
  },

  update: async () => {
    throw new Error('update chưa được hỗ trợ trong skeleton.')
  },

  deleteOne: async () => {
    throw new Error('deleteOne chưa được hỗ trợ trong skeleton.')
  },

  getApiUrl: () => 'photino://ipc',
}
