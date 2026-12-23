export interface SystemInfo {
  name: string
  status: string
  serverTimeUtc: string
}

export async function getSystemInfo(signal?: AbortSignal): Promise<SystemInfo> {
  const response = await fetch('/api/v1/system/info', { signal })

  if (!response.ok) {
    throw new Error(`API returned ${response.status}`)
  }

  return (await response.json()) as SystemInfo
}