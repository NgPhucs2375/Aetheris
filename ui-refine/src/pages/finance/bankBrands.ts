export interface BankBrand {
  keywords: string[]
  short: string
  color: string
  background: string
}

export const BANK_BRANDS: BankBrand[] = [
  { keywords: ['vietcombank', 'vcbl'], short: 'VCB', color: '#007345', background: '#E4F4EC' },
  { keywords: ['acb', 'asia commercial'], short: 'ACB', color: '#009F4D', background: '#E6F7EE' },
  { keywords: ['bidv'], short: 'BIDV', color: '#005BAA', background: '#E5F0F9' },
  { keywords: ['techcombank', 'tcb'], short: 'TCB', color: '#D80000', background: '#FCEBEB' },
  { keywords: ['mb bank', 'mbbank', 'quân đội', 'mb'], short: 'MB', color: '#6D2077', background: '#F0E7F5' },
  { keywords: ['tpbank'], short: 'TPB', color: '#7A1FA2', background: '#EFE7F6' },
  { keywords: ['vietinbank', 'ctg'], short: 'CTG', color: '#004C8C', background: '#E4EFF8' },
  { keywords: ['agribank', 'nông nghiệp'], short: 'AGR', color: '#B12025', background: '#FAECEC' },
  { keywords: ['sacombank', 'stb'], short: 'STB', color: '#0F2E8C', background: '#E8EBF6' },
  { keywords: ['vpbank'], short: 'VPB', color: '#2E6B4F', background: '#E8F2EE' },
  { keywords: ['shb'], short: 'SHB', color: '#D4121E', background: '#FBEAEA' },
  { keywords: ['hdbank'], short: 'HDB', color: '#0077B6', background: '#E4F1F9' },
]

const stripDiacritics = (text: string) =>
  text.normalize('NFD').replace(/[\u0300-\u036f]/g, '')

export function findBankBrand(walletName: string): BankBrand | null {
  const normalized = stripDiacritics(walletName).toLowerCase()
  return (
    BANK_BRANDS.find((brand) =>
      brand.keywords.some((keyword) => normalized.includes(keyword)),
    ) ?? null
  )
}
