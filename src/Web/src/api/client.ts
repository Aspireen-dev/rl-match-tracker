export async function apiGet<T>(path: string): Promise<T> {
  const response = await fetch(path)
  if (!response.ok) {
    throw new Error(`HTTP ${response.status} sur ${path}`)
  }
  return response.json() as Promise<T>
}