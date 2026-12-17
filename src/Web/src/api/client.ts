export async function apiGet<T>(path: string): Promise<T> {
  const response = await fetch(path)
  if (!response.ok) {
    throw new Error(`HTTP ${response.status} sur ${path}`)
  }
  return response.json() as Promise<T>
}

export async function apiPut<TBody, TResponse>(path: string, body: TBody): Promise<TResponse> {
  const response = await fetch(path, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  })
  if (!response.ok) {
    throw new Error(`HTTP ${response.status} sur ${path}`)
  }
  return response.json() as Promise<TResponse>
}