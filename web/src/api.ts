export async function getOrSignedOut<T>(path: string): Promise<T | null> {
  const response = await fetch(path)
  if (response.status === 401) {
    return null
  }
  if (!response.ok) {
    throw new Error(`${path} failed with ${response.status}`)
  }
  return response.json()
}
