export class HttpError extends Error {
  readonly status: number

  constructor(path: string, status: number) {
    super(`${path} failed with ${status}`)
    this.status = status
  }
}

async function send(path: string, init?: RequestInit): Promise<Response | null> {
  const response = await fetch(path, init)
  if (response.status === 401) {
    return null
  }
  if (!response.ok) {
    throw new HttpError(path, response.status)
  }
  return response
}

export async function getOrSignedOut<T>(path: string): Promise<T | null> {
  const response = await send(path)
  return response ? response.json() : null
}

export async function putOrSignedOut(path: string, body: unknown): Promise<boolean> {
  const response = await send(path, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  })
  return response !== null
}
