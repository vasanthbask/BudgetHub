const money = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' })

export const formatMoney = (value: number) => money.format(value)

export const formatDate = (value: string) => new Date(value).toLocaleDateString()

export const formatDateTime = (value: string) => new Date(value).toLocaleString()